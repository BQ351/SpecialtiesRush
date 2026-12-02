using System;
using System.Collections;
using SpecialtiesRush.Player;
using SpecialtiesRush.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpecialtiesRush.Camp
{
    /// <summary>
    /// Reloj del campamento (GDD §4.5): 3 días; cada día va de las 05:00 a las 24:00 y dura 5 minutos reales.
    /// Desde las 21:00 el jugador puede reportarse en la fogata para dormir en su carpa; si a medianoche no lo ha
    /// hecho, un líder lo lleva a la carpa y queda anotado como "llegó tarde". Al dormir se salta la noche y a las
    /// 05:00 empieza el día siguiente. Al terminar el día 3 el campamento se acaba.
    /// </summary>
    public class CampClock : MonoBehaviour
    {
        public static CampClock Instance { get; private set; }

        [Header("Calendario")]
        [SerializeField, Min(1)] int totalDays = 3;
        [SerializeField] float wakeHour = 5f;
        [SerializeField] float bedtimeHour = 24f;
        [Tooltip("Segundos reales que dura el día despierto (de wakeHour a bedtimeHour).")]
        [SerializeField, Min(10f)] float realSecondsPerDay = 300f;

        [Header("Reglas de la noche")]
        [SerializeField] float reportFromHour = 21f;
        [SerializeField] float lastCallHour = 23f;

        [Header("Referencias")]
        [SerializeField] Transform tentSpawn;
        [SerializeField] PlayerController player;

        public int Day { get; private set; } = 1;
        public int TotalDays => totalDays;
        public float Hour { get; private set; }
        public int LateNights { get; private set; }
        public bool Sleeping { get; private set; }
        public bool CampOver { get; private set; }
        public float ReportFromHour => reportFromHour;
        public bool CanReport => !Sleeping && !CampOver && Hour >= reportFromHour;
        /// <summary>Fracción del día despierto transcurrida (0 a las 05:00, 1 a medianoche).</summary>
        public float DayProgress => Mathf.InverseLerp(wakeHour, bedtimeHour, Hour);

        public static event Action<int> DayStarted;
        public static event Action<int, bool> WentToSleep; // día, llegó tarde
        public static event Action CampEnded;

        bool warnedReport, warnedLastCall;

        void Awake()
        {
            Instance = this;
            Hour = wakeHour;
            if (player == null) player = FindAnyObjectByType<PlayerController>();
        }

        public void Configure(Transform spawn, PlayerController controller)
        {
            tentSpawn = spawn;
            player = controller;
        }

        void Start()
        {
            DayStarted?.Invoke(Day);
            Hud.Instance?.Toast($"Día {Day} de {totalDays} · ¡Buenos días, conquistador!", 4f);
        }

        /// <summary>Salta a una hora del día actual (pruebas). No permite volver atrás.</summary>
        public void SkipTo(float hour)
        {
            if (Sleeping || CampOver) return;
            Hour = Mathf.Clamp(Mathf.Max(Hour, hour), wakeHour, bedtimeHour);
        }

        void Update()
        {
            if (Sleeping || CampOver) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Atajos de prueba (solo editor / build de desarrollo): F7 = +1 hora, F8 = ir a las 20:55.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f7Key.wasPressedThisFrame) SkipTo(Hour + 1f);
            if (kb != null && kb.f8Key.wasPressedThisFrame) SkipTo(reportFromHour - 5f / 60f);
#endif
            Hour += (bedtimeHour - wakeHour) / realSecondsPerDay * Time.deltaTime;

            if (!warnedReport && Hour >= reportFromHour)
            {
                warnedReport = true;
                Hud.Instance?.Toast("Son las 21:00: ya puedes reportarte en la fogata para dormir", 4f);
            }
            if (!warnedLastCall && Hour >= lastCallHour)
            {
                warnedLastCall = true;
                Hud.Instance?.Toast("¡Última hora! Repórtate en la fogata antes de medianoche", 4f);
            }
            if (Hour >= bedtimeHour)
            {
                Hour = bedtimeHour;
                StartCoroutine(SleepRoutine(late: true));
            }
        }

        /// <summary>El jugador se reporta en la fogata (solo desde reportFromHour).</summary>
        public bool TryReport()
        {
            if (!CanReport) return false;
            StartCoroutine(SleepRoutine(late: false));
            return true;
        }

        IEnumerator SleepRoutine(bool late)
        {
            Sleeping = true;
            if (late) LateNights++;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen) InventoryUI.Instance.Close();
            if (CraftingUI.Instance != null && CraftingUI.Instance.IsOpen) CraftingUI.Instance.Close();
            if (SpecialtyBoardUI.Instance != null && SpecialtyBoardUI.Instance.IsOpen) SpecialtyBoardUI.Instance.Close();
            Puzzles.PuzzleBase.Active?.Exit();
            if (player != null) player.InputLocked = true;
            Hud.Instance?.SetCrosshairVisible(false);
            Hud.Instance?.Toast(late ? "Medianoche: un líder te acompaña a tu carpa (llegaste tarde)" : "Te reportaste en la fogata. ¡A dormir!", 3f);
            WentToSleep?.Invoke(Day, late);

            yield return Fade(1f, 1.2f);

            if (Day >= totalDays)
            {
                CampOver = true;
                CampEnded?.Invoke();
                Hud.Instance?.ShowCampEnd(BuildSummary());
                yield break;
            }

            Day++;
            Hour = wakeHour;
            warnedReport = warnedLastCall = false;
            if (player != null && tentSpawn != null) player.Teleport(tentSpawn.position, tentSpawn.rotation);
            Hud.Instance?.ShowCenterMessage($"Día {Day} de {totalDays}\n05:00 · Arriba, el campamento despierta", 2.2f);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Fade(0f, 1.2f);

            if (player != null) player.InputLocked = false;
            Hud.Instance?.SetCrosshairVisible(true);
            Sleeping = false;
            DayStarted?.Invoke(Day);
        }

        static IEnumerator Fade(float target, float seconds)
        {
            if (Hud.Instance == null) yield break;
            float start = Hud.Instance.FadeAlpha, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Hud.Instance.FadeAlpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            Hud.Instance.FadeAlpha = target;
        }

        string BuildSummary()
        {
            var late = LateNights == 0 ? "Te reportaste a tiempo todas las noches." :
                LateNights == 1 ? "Llegaste tarde a reportarte 1 noche." : $"Llegaste tarde a reportarte {LateNights} noches.";
            var specialties = Specialties.SpecialtyManager.Instance;
            string body = specialties != null ? specialties.BuildSummary() : "";
            return $"{body}\n\n{late}";
        }

        /// <summary>Reinicia el campamento desde el día 1.</summary>
        public static void RestartCamp() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        /// <summary>Texto "HH:MM" de la hora actual (24:00 se muestra como 00:00).</summary>
        public string ClockText
        {
            get
            {
                int minutes = Mathf.FloorToInt(Hour * 60f) % (24 * 60);
                return $"{minutes / 60:00}:{minutes % 60:00}";
            }
        }
    }
}
