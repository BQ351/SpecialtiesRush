using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SpecialtiesRush.Camp;
using SpecialtiesRush.Crafting;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Items;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Specialties
{
    /// <summary>
    /// Estado de las especialidades (GDD §4.2–4.4): aceptar en el Tablero, requisitos en orden con su cronómetro
    /// (empieza al interactuar con el requisito, no al aceptar), medalla por requisito, rango de la insignia
    /// (promedio), recompensas, Puntos de Campamento e investidura al final del campamento.
    /// Una especialidad activa a la vez; se puede cambiar y se conserva lo ya completado.
    /// </summary>
    public class SpecialtyManager : MonoBehaviour
    {
        public static SpecialtyManager Instance { get; private set; }

        [SerializeField] SpecialtyData[] specialties;
        [SerializeField] GridInventory backpack;
        [Tooltip("Clase que se obtiene al completar todas las especialidades del campamento.")]
        [SerializeField] string classToInvest = "Amigo";

        public class Progress
        {
            public bool accepted, completed;
            public int current;
            public float[] times;
            public Medal[] medals;
            public Medal rank;
            public bool timing;
            public float elapsed;
            public int craftedForCurrent;
            public Dictionary<ItemData, int> startSnapshot = new();
        }

        readonly Dictionary<SpecialtyData, Progress> progress = new();

        public IReadOnlyList<SpecialtyData> Specialties => specialties;
        public SpecialtyData Active { get; private set; }
        public int CampPoints { get; private set; }

        public static event Action<SpecialtyData> Accepted;
        public static event Action<SpecialtyData, int, Medal> RequirementCompleted;
        public static event Action<SpecialtyData, Medal> SpecialtyCompleted;

        void Awake()
        {
            Instance = this;
            if (backpack == null)
            {
                var player = FindAnyObjectByType<Player.PlayerController>();
                if (player != null) backpack = player.GetComponent<GridInventory>();
            }
            foreach (var s in specialties)
                if (s != null) progress[s] = new Progress { times = new float[s.requirements.Length], medals = new Medal[s.requirements.Length] };
        }

        public void Configure(SpecialtyData[] list, GridInventory inv)
        {
            specialties = list;
            backpack = inv;
        }

        void OnEnable()
        {
            Crafter.Crafted += OnCrafted;
            CraftingUI.Opened += OnStationOpened;
            if (backpack != null) backpack.Changed += OnBackpackChanged;
        }

        void OnDisable()
        {
            Crafter.Crafted -= OnCrafted;
            CraftingUI.Opened -= OnStationOpened;
            if (backpack != null) backpack.Changed -= OnBackpackChanged;
        }

        // ---------- Consultas ----------

        public Progress Get(SpecialtyData s) => s != null && progress.TryGetValue(s, out var p) ? p : null;
        public bool IsCompleted(SpecialtyData s) => Get(s)?.completed ?? false;
        public bool IsUnlocked(SpecialtyData s) => s != null && (s.prerequisite == null || IsCompleted(s.prerequisite));
        public Requirement CurrentRequirement => Active != null && Get(Active) is { } p && p.current < Active.requirements.Length ? Active.requirements[p.current] : null;

        // ---------- Aceptar ----------

        /// <summary>Acepta (o retoma) una especialidad desde el Tablero. Devuelve un mensaje para el jugador.</summary>
        public bool Accept(SpecialtyData s, out string message)
        {
            var p = Get(s);
            if (p == null) { message = "Especialidad desconocida"; return false; }
            if (p.completed) { message = $"Ya completaste {s.displayName}"; return false; }
            if (!IsUnlocked(s)) { message = $"Primero completa {s.prerequisite.displayName}"; return false; }
            if (CampClock.Instance != null && CampClock.Instance.CampOver) { message = "El campamento ya terminó"; return false; }

            if (Active != null && Active != s) PauseActive();
            bool first = !p.accepted;
            p.accepted = true;
            Active = s;
            if (first) foreach (var r in s.recipesOnAccept) RecipeBook.Unlock(r);
            BeginRequirement(s, p, keepTime: !first);
            Accepted?.Invoke(s);
            RefreshHud();
            message = first ? $"Especialidad aceptada: {s.displayName}" : $"Retomas: {s.displayName}";
            return true;
        }

        void PauseActive()
        {
            var p = Get(Active);
            if (p != null) p.timing = false; // el tiempo ya acumulado se conserva
        }

        void BeginRequirement(SpecialtyData s, Progress p, bool keepTime = false)
        {
            if (p.current >= s.requirements.Length) return;
            var req = s.requirements[p.current];
            if (!keepTime) { p.elapsed = 0f; p.craftedForCurrent = 0; }
            p.timing = keepTime && p.elapsed > 0f || req.startImmediately;
            p.startSnapshot.Clear();
            if (backpack != null) foreach (var it in req.startItems) if (it != null) p.startSnapshot[it] = backpack.Count(it);
            if (req.rule == CompletionRule.HaveItems) CheckHaveItems();
        }

        void StartTiming()
        {
            var p = Get(Active);
            if (p == null || p.timing) return;
            p.timing = true;
            Hud.Instance?.Toast($"¡Empieza el reto! {CurrentRequirement.title}", 2.5f);
            RefreshHud();
        }

        // ---------- Señales del mundo ----------

        void OnBackpackChanged()
        {
            var req = CurrentRequirement;
            if (req == null) return;
            var p = Get(Active);
            if (!p.timing && backpack != null)
                foreach (var it in req.startItems)
                    if (it != null && backpack.Count(it) > (p.startSnapshot.TryGetValue(it, out var c) ? c : 0)) { StartTiming(); break; }
            if (req.rule == CompletionRule.HaveItems) CheckHaveItems();
        }

        void OnStationOpened(CraftingStation _)
        {
            var req = CurrentRequirement;
            if (req != null && req.startOnCraftingStation) StartTiming();
        }

        void OnCrafted(RecipeData recipe)
        {
            var req = CurrentRequirement;
            if (req == null || req.rule != CompletionRule.CraftItem || recipe.result != req.item) return;
            var p = Get(Active);
            StartTiming();
            p.craftedForCurrent += recipe.resultCount;
            if (p.craftedForCurrent >= req.count) CompleteCurrent();
            else RefreshHud();
        }

        void CheckHaveItems()
        {
            var req = CurrentRequirement;
            if (req == null || req.rule != CompletionRule.HaveItems || backpack == null) return;
            if (req.items.All(ic => ic.item != null && backpack.Has(ic.item, ic.count))) CompleteCurrent();
        }

        /// <summary>Un puzle o un objeto del mundo avisa de que empezó (arranca el cronómetro del requisito actual).</summary>
        public void ReportStart(string key)
        {
            var req = CurrentRequirement;
            if (req != null && !string.IsNullOrEmpty(key) && key == req.startEventKey) StartTiming();
        }

        /// <summary>Un puzle o un objeto del mundo avisa de que se cumplió algo (completa el requisito actual si coincide).</summary>
        public void ReportEvent(string key)
        {
            var req = CurrentRequirement;
            if (req != null && req.rule == CompletionRule.Event && key == req.eventKey) CompleteCurrent();
        }

        // ---------- Completar ----------

        void CompleteCurrent()
        {
            var s = Active;
            var p = Get(s);
            var req = s.requirements[p.current];
            var medal = req.MedalFor(p.elapsed);
            p.times[p.current] = p.elapsed;
            p.medals[p.current] = medal;
            RequirementCompleted?.Invoke(s, p.current, medal);
            Hud.Instance?.Toast($"Requisito cumplido: {req.title} · {medal} ({Clock(p.elapsed)})", 3f);
            p.current++;
            p.timing = false;

            if (p.current >= s.requirements.Length) CompleteSpecialty(s, p);
            else BeginRequirement(s, p);
            RefreshHud();
        }

        void CompleteSpecialty(SpecialtyData s, Progress p)
        {
            p.completed = true;
            float avg = (float)p.medals.Average(m => (int)m);
            p.rank = (Medal)Mathf.Clamp(Mathf.RoundToInt(avg), 1, 3);
            int points = p.rank == Medal.Oro ? 30 : p.rank == Medal.Plata ? 20 : 10;
            CampPoints += points;
            foreach (var r in s.recipesOnComplete) RecipeBook.Unlock(r);
            Active = null;
            SpecialtyCompleted?.Invoke(s, p.rank);
            string reward = string.IsNullOrEmpty(s.rewardText) ? "" : $"\n{s.rewardText}";
            Hud.Instance?.ShowCenterMessage($"¡Insignia de {s.displayName}!\nRango {p.rank} · +{points} puntos{reward}", 4.5f);
            Hud.Instance?.HideTimer();
        }

        // ---------- Bucle y HUD ----------

        void Update()
        {
            var p = Get(Active);
            var req = CurrentRequirement;
            bool sleeping = CampClock.Instance != null && (CampClock.Instance.Sleeping || CampClock.Instance.CampOver);
            if (p != null && p.timing && !sleeping) p.elapsed += Time.deltaTime;

            if (req != null && p.timing) Hud.Instance?.SetTimer(req.title, p.elapsed, req.gold, req.silver, req.bronze);
            else Hud.Instance?.HideTimer();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Atajo de prueba: F9 completa el requisito actual (los puzles todavía no existen).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame && req != null) { StartTiming(); CompleteCurrent(); }
#endif
        }

        void RefreshHud()
        {
            var hud = Hud.Instance;
            if (hud == null) return;
            if (Active == null) { hud.ClearSpecialty(); return; }
            var p = Get(Active);
            var lines = new List<(string, bool)>();
            for (int i = 0; i < Active.requirements.Length; i++)
            {
                var r = Active.requirements[i];
                string text = r.title;
                if (i < p.current) text += $" · {p.medals[i]}";
                else if (i == p.current)
                {
                    text = "» " + text;
                    if (r.rule == CompletionRule.CraftItem && r.count > 1) text += $" ({p.craftedForCurrent}/{r.count})";
                    if (!p.timing) text += " (el reto empieza al ponerte manos a la obra)";
                }
                lines.Add((text, i < p.current));
            }
            hud.ShowSpecialty(Active.displayName, Active.category, lines);
        }

        // ---------- Resumen final ----------

        /// <summary>Resumen para la pantalla de fin del campamento: insignias, puntos e investidura.</summary>
        public string BuildSummary()
        {
            var sb = new StringBuilder();
            int done = 0;
            foreach (var s in specialties)
            {
                var p = Get(s);
                if (p == null) continue;
                if (p.completed) { done++; sb.AppendLine($"{s.displayName}: insignia {p.rank}"); }
                else if (p.accepted) sb.AppendLine($"{s.displayName}: sin terminar ({p.current}/{s.requirements.Length} requisitos)");
                else sb.AppendLine($"{s.displayName}: no empezada");
            }
            sb.AppendLine();
            sb.AppendLine($"Puntos de Campamento: {CampPoints}");
            int missing = specialties.Length - done;
            sb.Append(missing == 0
                ? $"¡Completaste todas las especialidades! Has sido investido como {classToInvest}."
                : missing == 1 ? $"Te faltó 1 especialidad para la investidura de {classToInvest}."
                : $"Te faltaron {missing} especialidades para la investidura de {classToInvest}.");
            return sb.ToString();
        }

        static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
