using System.Collections;
using System.Collections.Generic;
using System.Text;
using SpecialtiesRush.Crafting;
using SpecialtiesRush.Interaction;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>
    /// Pantalla de una estación de crafteo: lista de recetas con lo que tienes / necesitas y un botón Fabricar.
    /// Fabricar dura un momento (barra de progreso) y no se puede perder nada: si el resultado no cabe, se devuelven
    /// los ingredientes. Esc, Tab o E cierran; también se cierra al alejarse de la estación.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class CraftingUI : MonoBehaviour
    {
        public static CraftingUI Instance { get; private set; }

        [SerializeField] float maxDistance = 4.5f;

        static readonly Color PanelColor = new(0.16f, 0.13f, 0.09f, 0.96f);
        static readonly Color RowColor = new(1f, 1f, 1f, 0.05f);
        static readonly Color Accent = new(1f, 0.76f, 0.32f);
        static readonly Color Soft = new(1f, 0.95f, 0.85f);
        static readonly Color Muted = new(1f, 1f, 1f, 0.45f);
        const string Have = "9BE27F", Missing = "FF8A73";

        RectTransform root, list;
        Text title, footer;
        Image progressBack, progressFill;
        PlayerController player;
        GridInventory backpack;
        CraftingStation station;
        int openedFrame;
        bool busy;
        readonly List<(RecipeData recipe, Text ingredients, Button button, Text buttonText, Image swatch, Text name)> rows = new();

        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public int ClosedFrame { get; private set; } = -1;

        /// <summary>Se lanza al abrir una estación (los requisitos de crafteo arrancan su cronómetro aquí).</summary>
        public static event System.Action<CraftingStation> Opened;

        void Awake()
        {
            Instance = this;
            player = FindAnyObjectByType<PlayerController>();
            if (player != null) backpack = player.GetComponent<GridInventory>();
            Build();
            root.gameObject.SetActive(false);
        }

        void OnEnable() => RecipeBook.Unlocked += OnUnlocked;
        void OnDisable() => RecipeBook.Unlocked -= OnUnlocked;
        void OnUnlocked(RecipeData _) { if (IsOpen) Refresh(); }

        void Build()
        {
            root = UiFactory.Stretch(UiFactory.Rect(transform, "CraftingScreen"));
            var dim = UiFactory.Image(root, "Dim", new Color(0.05f, 0.08f, 0.06f, 0.6f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);

            var panel = UiFactory.Image(root, "Panel", PanelColor, raycast: true).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(860f, 640f);

            title = UiFactory.Text(panel, "Title", 30, TextAnchor.MiddleLeft, Accent);
            title.fontStyle = FontStyle.Bold;
            var trt = title.rectTransform;
            UiFactory.TopLeft(trt);
            trt.anchoredPosition = new Vector2(28f, -14f);
            trt.sizeDelta = new Vector2(800f, 44f);

            list = UiFactory.Rect(panel, "Recipes");
            UiFactory.TopLeft(list);
            list.anchoredPosition = new Vector2(20f, -70f);
            list.sizeDelta = new Vector2(820f, 480f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            progressBack = UiFactory.Image(panel, "Progress", new Color(0f, 0f, 0f, 0.4f));
            var prt = progressBack.rectTransform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(1f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.offsetMin = new Vector2(28f, 58f);
            prt.offsetMax = new Vector2(-28f, 68f);
            progressFill = UiFactory.Image(progressBack.transform, "Fill", Accent);
            UiFactory.Stretch(progressFill.rectTransform).pivot = new Vector2(0f, 0.5f);
            progressBack.gameObject.SetActive(false);

            footer = UiFactory.Text(panel, "Footer", 17, TextAnchor.MiddleLeft, Muted);
            var frt = footer.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.offsetMin = new Vector2(28f, 16f);
            frt.offsetMax = new Vector2(-28f, 48f);
            footer.text = "Los ingredientes se toman de la mochila · Esc / Tab / E para cerrar";
        }

        public void Open(CraftingStation target, Interactor who)
        {
            station = target;
            if (who != null && who.Backpack != null) backpack = who.Backpack;
            if (player == null && who != null) player = who.Player;
            title.text = target.DisplayName;
            footer.text = "Los ingredientes se toman de la mochila · Esc / Tab / E para cerrar";
            footer.color = Muted;
            BuildRows();
            Refresh();
            if (backpack != null) backpack.Changed += Refresh;
            root.gameObject.SetActive(true);
            openedFrame = Time.frameCount;
            if (player != null) player.InputLocked = true;
            Hud.Instance?.SetCrosshairVisible(false);
            Opened?.Invoke(target);
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopAllCoroutines();
            busy = false;
            progressBack.gameObject.SetActive(false);
            if (backpack != null) backpack.Changed -= Refresh;
            root.gameObject.SetActive(false);
            ClosedFrame = Time.frameCount;
            station = null;
            if (player != null) player.InputLocked = false;
            Hud.Instance?.SetCrosshairVisible(true);
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && Time.frameCount != openedFrame && !busy &&
                (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                Close();
                return;
            }
            if (station != null && player != null && Vector3.Distance(player.transform.position, station.transform.position) > maxDistance)
                Close();
        }

        void BuildRows()
        {
            for (int i = list.childCount - 1; i >= 0; i--) DestroyImmediate(list.GetChild(i).gameObject);
            rows.Clear();
            if (station == null || station.Recipes == null) return;

            foreach (var recipe in station.Recipes)
            {
                if (recipe == null) continue;
                var row = UiFactory.Image(list, recipe.id, RowColor).rectTransform;
                row.sizeDelta = new Vector2(820f, 76f);

                var swatch = UiFactory.Image(row, "Swatch", recipe.result != null ? recipe.result.color : Color.white);
                var srt = swatch.rectTransform;
                srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0f, 0.5f);
                srt.sizeDelta = new Vector2(52f, 52f);
                srt.anchoredPosition = new Vector2(12f, 0f);
                if (recipe.result != null && recipe.result.icon != null) { swatch.sprite = recipe.result.icon; swatch.color = Color.white; swatch.preserveAspect = true; }

                var name = UiFactory.Text(row, "Name", 22, TextAnchor.UpperLeft, Soft);
                name.fontStyle = FontStyle.Bold;
                var nrt = name.rectTransform;
                UiFactory.TopLeft(nrt);
                nrt.anchoredPosition = new Vector2(78f, -8f);
                nrt.sizeDelta = new Vector2(520f, 28f);
                name.text = recipe.resultCount > 1 ? $"{recipe.DisplayName} ×{recipe.resultCount}" : recipe.DisplayName;

                var ingredients = UiFactory.Text(row, "Ingredients", 18, TextAnchor.UpperLeft, Soft);
                ingredients.supportRichText = true;
                var irt = ingredients.rectTransform;
                UiFactory.TopLeft(irt);
                irt.anchoredPosition = new Vector2(78f, -40f);
                irt.sizeDelta = new Vector2(560f, 30f);

                var buttonImage = UiFactory.Image(row, "Craft", Accent, raycast: true);
                var brt = buttonImage.rectTransform;
                brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 0.5f);
                brt.sizeDelta = new Vector2(150f, 46f);
                brt.anchoredPosition = new Vector2(-14f, 0f);
                var button = buttonImage.gameObject.AddComponent<Button>();
                var colors = button.colors;
                colors.disabledColor = new Color(0.35f, 0.33f, 0.3f, 1f);
                colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
                button.colors = colors;
                var buttonText = UiFactory.Text(brt, "Label", 20, TextAnchor.MiddleCenter, new Color(0.15f, 0.1f, 0.05f));
                buttonText.fontStyle = FontStyle.Bold;
                UiFactory.Stretch(buttonText.rectTransform);
                var r = recipe;
                button.onClick.AddListener(() => OnCraftClicked(r));

                rows.Add((recipe, ingredients, button, buttonText, swatch, name));
            }
        }

        void Refresh()
        {
            if (backpack == null) return;
            foreach (var (recipe, ingredients, button, buttonText, swatch, name) in rows)
            {
                var status = Crafter.Check(recipe, backpack);
                bool locked = status == Crafter.Status.Locked;
                if (locked)
                {
                    ingredients.text = string.IsNullOrEmpty(recipe.unlockHint) ? "Bloqueada" : $"Bloqueada · {recipe.unlockHint}";
                    ingredients.color = Muted;
                }
                else
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < recipe.ingredients.Length; i++)
                    {
                        var ing = recipe.ingredients[i];
                        if (ing.item == null) continue;
                        int have = backpack.Count(ing.item);
                        string color = have >= ing.count ? Have : Missing;
                        if (i > 0) sb.Append("   ");
                        sb.Append($"{ing.item.displayName} <color=#{color}>{Mathf.Min(have, 99)}/{ing.count}</color>");
                    }
                    ingredients.text = sb.ToString();
                    ingredients.color = Soft;
                }
                name.color = locked ? Muted : Soft;
                swatch.color = locked ? new Color(1f, 1f, 1f, 0.15f) : (recipe.result != null && recipe.result.icon == null ? recipe.result.color : Color.white);
                button.interactable = !busy && status == Crafter.Status.Ready;
                buttonText.text = status switch
                {
                    Crafter.Status.Locked => "Bloqueada",
                    Crafter.Status.AlreadyUpgraded => "Hecho",
                    _ => "Fabricar",
                };
            }
        }

        void OnCraftClicked(RecipeData recipe)
        {
            if (busy || backpack == null) return;
            StartCoroutine(CraftRoutine(recipe));
        }

        IEnumerator CraftRoutine(RecipeData recipe)
        {
            busy = true;
            Refresh();
            progressBack.gameObject.SetActive(true);
            float t = 0f, dur = Mathf.Max(0.05f, recipe.craftSeconds);
            while (t < dur)
            {
                t += Time.deltaTime;
                progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t / dur), 1f);
                yield return null;
            }
            progressBack.gameObject.SetActive(false);
            busy = false;
            bool ok = Crafter.TryCraft(recipe, backpack, out string message);
            Hud.Instance?.Toast(message, 2.5f);
            footer.text = message;
            footer.color = ok ? new Color(0.6f, 0.92f, 0.5f) : new Color(1f, 0.55f, 0.45f);
            Refresh();
        }
    }
}
