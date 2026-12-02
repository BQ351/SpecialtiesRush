using System.Collections.Generic;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Items;
using SpecialtiesRush.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>
    /// HUD del juego (GDD 8.2):
    ///  · Arriba a la izquierda: especialidad activa y checklist de requisitos.
    ///  · Arriba a la derecha: cronómetro del requisito con el siguiente umbral (oro → plata → bronce).
    ///  · Centro: punto de mira y texto de interacción. Arriba al centro: avisos.
    ///  · Abajo: 5 casillas de acceso rápido con las herramientas de la mochila (teclas 1–5) y la stamina.
    /// El SpecialtyManager (semana 2) llamará a ShowSpecialty / SetTimer; mientras tanto se ve el estado vacío.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        public const int QuickSlots = 5;

        [SerializeField] PlayerController player;
        [SerializeField] GridInventory backpack;
        [SerializeField] string playerClass = "Amigo";

        // Paleta: tonos cálidos de campamento.
        static readonly Color PanelColor = new(0.09f, 0.07f, 0.05f, 0.62f);
        static readonly Color Accent = new(1f, 0.76f, 0.32f);
        static readonly Color TextSoft = new(1f, 0.96f, 0.88f, 0.92f);
        static readonly Color Muted = new(1f, 1f, 1f, 0.55f);
        static readonly Color Done = new(0.6f, 0.92f, 0.5f);
        static readonly Color Gold = new(1f, 0.8f, 0.25f), Silver = new(0.82f, 0.85f, 0.9f), Bronze = new(0.85f, 0.52f, 0.27f);
        static readonly Color CrossIdle = new(1f, 1f, 1f, 0.7f);
        static readonly Color CrossActive = new(1f, 0.85f, 0.2f, 1f);

        Image crosshair;
        Text prompt, toast, controls;
        Image staminaBack, staminaFill;
        float toastTime, toastDuration;

        // Especialidad
        Text specialtyTitle, specialtyCategory, requirementList;

        // Cronómetro
        RectTransform timerPanel;
        Text timerLabel, timerTime, timerNext;
        Image timerMedal, timerBar;

        // Acceso rápido
        readonly Image[] slotFrames = new Image[QuickSlots];
        readonly Image[] slotIcons = new Image[QuickSlots];
        readonly Text[] slotLetters = new Text[QuickSlots];
        readonly ItemData[] slotItems = new ItemData[QuickSlots];
        Text selectedName;
        int selected;

        /// <summary>Herramienta elegida en el acceso rápido (null si la casilla está vacía).</summary>
        public ItemData SelectedTool => slotItems[selected];

        void Awake()
        {
            Instance = this;
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (backpack == null && player != null) backpack = player.GetComponent<GridInventory>();
            Build();
        }

        void OnEnable()
        {
            if (backpack != null) backpack.Changed += RefreshQuickSlots;
        }

        void OnDisable()
        {
            if (backpack != null) backpack.Changed -= RefreshQuickSlots;
        }

        void Start()
        {
            RefreshQuickSlots();
            ClearSpecialty();
            HideTimer();
        }

        // ---------- Construcción ----------

        void Build()
        {
            var root = transform;

            crosshair = UiFactory.Image(root, "Crosshair", CrossIdle);
            crosshair.rectTransform.sizeDelta = new Vector2(6f, 6f);

            prompt = UiFactory.Text(root, "Prompt", 26, TextAnchor.UpperCenter);
            prompt.rectTransform.sizeDelta = new Vector2(900f, 40f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, -40f);

            toast = UiFactory.Text(root, "Toast", 28, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.75f));
            var trt = toast.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(1000f, 40f);
            trt.anchoredPosition = new Vector2(0f, -96f);
            toast.text = "";

            BuildSpecialtyPanel(root);
            BuildTimerPanel(root);
            BuildQuickBar(root);
            BuildClock(root);

            controls = UiFactory.Text(root, "Controls", 16, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.6f));
            var crt = controls.rectTransform;
            crt.anchorMin = crt.anchorMax = crt.pivot = Vector2.zero;
            crt.sizeDelta = new Vector2(620f, 60f);
            crt.anchoredPosition = new Vector2(24f, 20f);
            controls.text = "WASD moverse · Shift correr · Ctrl agacharse · Espacio saltar\nE usar · Tab mochila · 1–5 herramienta · R rotar · Shift+clic pasar al otro inventario";

            BuildPuzzlePanel(root);
            BuildOverlays(root); // al final: quedan por encima de todo lo demás
            SetPrompt(null);
        }

        // ---------- Panel de puzle ----------

        RectTransform puzzlePanel;
        Text puzzleTitle, puzzleText;

        void BuildPuzzlePanel(Transform root)
        {
            puzzlePanel = UiFactory.Image(root, "Puzle", PanelColor).rectTransform;
            puzzlePanel.anchorMin = puzzlePanel.anchorMax = puzzlePanel.pivot = new Vector2(0.5f, 0f);
            puzzlePanel.sizeDelta = new Vector2(760f, 110f);
            puzzlePanel.anchoredPosition = new Vector2(0f, 130f);
            puzzleTitle = UiFactory.Text(puzzlePanel, "Titulo", 22, TextAnchor.UpperLeft, Accent);
            puzzleTitle.fontStyle = FontStyle.Bold;
            var t = puzzleTitle.rectTransform;
            UiFactory.TopLeft(t);
            t.anchoredPosition = new Vector2(18f, -10f);
            t.sizeDelta = new Vector2(724f, 28f);
            puzzleText = UiFactory.Text(puzzlePanel, "Instruccion", 19, TextAnchor.UpperLeft, TextSoft);
            puzzleText.supportRichText = true;
            var b = puzzleText.rectTransform;
            UiFactory.TopLeft(b);
            b.anchoredPosition = new Vector2(18f, -42f);
            b.sizeDelta = new Vector2(724f, 64f);
            puzzlePanel.gameObject.SetActive(false);
        }

        /// <summary>Muestra (o con title null oculta) el panel de instrucciones de un puzle.</summary>
        public void SetPuzzle(string title, string instruction)
        {
            if (puzzlePanel == null) return;
            puzzlePanel.gameObject.SetActive(!string.IsNullOrEmpty(title));
            puzzleTitle.text = title ?? "";
            puzzleText.text = instruction ?? "";
        }

        // ---------- Reloj del campamento ----------

        Text clockText, clockHint;

        void BuildClock(Transform root)
        {
            var panel = UiFactory.Image(root, "Reloj", PanelColor).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
            panel.sizeDelta = new Vector2(250f, 44f);
            panel.anchoredPosition = new Vector2(0f, -14f);
            clockText = UiFactory.Text(panel, "Hora", 24, TextAnchor.MiddleCenter, TextSoft);
            clockText.fontStyle = FontStyle.Bold;
            UiFactory.Stretch(clockText.rectTransform);
            clockHint = UiFactory.Text(root, "AvisoNoche", 17, TextAnchor.UpperCenter, Accent);
            var hrt = clockHint.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(600f, 24f);
            hrt.anchoredPosition = new Vector2(0f, -62f);
            clockHint.text = "";
        }

        void UpdateClock()
        {
            var clock = Camp.CampClock.Instance;
            if (clock == null || clockText == null) { if (clockText != null) clockText.transform.parent.gameObject.SetActive(false); return; }
            clockText.transform.parent.gameObject.SetActive(true);
            bool night = clock.Hour >= clock.ReportFromHour;
            clockText.text = $"Día {clock.Day}/{clock.TotalDays} · {clock.ClockText}";
            clockText.color = clock.Hour >= 23f ? new Color(1f, 0.5f, 0.4f) : night ? Accent : TextSoft;
            clockHint.text = night && !clock.Sleeping && !clock.CampOver ? "Repórtate en la fogata para dormir antes de medianoche" : "";
        }

        // ---------- Fundido, mensaje central y fin del campamento ----------

        Image fade;
        Text centerMessage;
        float centerTimer;
        RectTransform endPanel;
        Text endBody;

        /// <summary>Opacidad del fundido a negro (0 = nada, 1 = negro total).</summary>
        public float FadeAlpha
        {
            get => fade != null ? fade.color.a : 0f;
            set { if (fade != null) { fade.color = new Color(0f, 0f, 0f, value); fade.enabled = value > 0.001f; } }
        }

        void BuildOverlays(Transform root)
        {
            fade = UiFactory.Image(root, "Fundido", Color.black);
            UiFactory.Stretch(fade.rectTransform);
            FadeAlpha = 0f;

            centerMessage = UiFactory.Text(root, "MensajeCentral", 40, TextAnchor.MiddleCenter, TextSoft);
            centerMessage.fontStyle = FontStyle.Bold;
            centerMessage.rectTransform.sizeDelta = new Vector2(1200f, 200f);
            centerMessage.text = "";

            endPanel = UiFactory.Image(root, "FinDelCampamento", new Color(0.09f, 0.07f, 0.05f, 0.97f), raycast: true).rectTransform;
            endPanel.sizeDelta = new Vector2(760f, 460f);
            var title = UiFactory.Text(endPanel, "Titulo", 40, TextAnchor.UpperCenter, Accent);
            title.fontStyle = FontStyle.Bold;
            title.text = "¡Fin del campamento!";
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(0f, 60f);
            trt.anchoredPosition = new Vector2(0f, -30f);
            endBody = UiFactory.Text(endPanel, "Resumen", 22, TextAnchor.UpperCenter, TextSoft);
            var brt = endBody.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(40f, 100f);
            brt.offsetMax = new Vector2(-40f, -100f);

            var buttonImage = UiFactory.Image(endPanel, "VolverAEmpezar", Accent, raycast: true);
            var bt = buttonImage.rectTransform;
            bt.anchorMin = bt.anchorMax = bt.pivot = new Vector2(0.5f, 0f);
            bt.sizeDelta = new Vector2(280f, 54f);
            bt.anchoredPosition = new Vector2(0f, 30f);
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.onClick.AddListener(Camp.CampClock.RestartCamp);
            var label = UiFactory.Text(bt, "Texto", 22, TextAnchor.MiddleCenter, new Color(0.15f, 0.1f, 0.05f));
            label.fontStyle = FontStyle.Bold;
            label.text = "Volver a empezar";
            UiFactory.Stretch(label.rectTransform);
            endPanel.gameObject.SetActive(false);
        }

        /// <summary>Mensaje grande en el centro de la pantalla (por encima del fundido).</summary>
        public void ShowCenterMessage(string text, float seconds)
        {
            centerMessage.text = text;
            centerMessage.color = TextSoft;
            centerTimer = seconds;
        }

        /// <summary>Pantalla final del campamento con el resumen y el botón para volver a empezar.</summary>
        public void ShowCampEnd(string summary)
        {
            endBody.text = summary;
            endPanel.gameObject.SetActive(true);
            SetCrosshairVisible(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            var img = UiFactory.Image(parent, name, PanelColor);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var stripe = UiFactory.Image(rt, "Franja", Accent);
            var srt = stripe.rectTransform;
            srt.anchorMin = new Vector2(anchor.x < 0.5f ? 0f : 1f, 0f);
            srt.anchorMax = new Vector2(anchor.x < 0.5f ? 0f : 1f, 1f);
            srt.pivot = new Vector2(anchor.x < 0.5f ? 0f : 1f, 0.5f);
            srt.sizeDelta = new Vector2(4f, 0f);
            return img;
        }

        static Text Label(Transform parent, string name, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var t = UiFactory.Text(parent, name, size, anchor, color);
            t.fontStyle = style;
            var rt = t.rectTransform;
            UiFactory.TopLeft(rt);
            rt.sizeDelta = box;
            rt.anchoredPosition = pos;
            return t;
        }

        void BuildSpecialtyPanel(Transform root)
        {
            var panel = Panel(root, "Especialidad", new Vector2(0f, 1f), new Vector2(400f, 190f), new Vector2(24f, -24f)).transform;
            specialtyCategory = Label(panel, "Categoria", 15, Accent, new Vector2(18f, -12f), new Vector2(370f, 22f), style: FontStyle.Bold);
            specialtyTitle = Label(panel, "Titulo", 26, TextSoft, new Vector2(18f, -34f), new Vector2(370f, 34f), style: FontStyle.Bold);
            requirementList = Label(panel, "Requisitos", 18, TextSoft, new Vector2(18f, -74f), new Vector2(370f, 110f));
            requirementList.lineSpacing = 1.15f;
        }

        void BuildTimerPanel(Transform root)
        {
            var panel = Panel(root, "Cronometro", new Vector2(1f, 1f), new Vector2(260f, 118f), new Vector2(-24f, -24f));
            timerPanel = panel.rectTransform;
            timerLabel = Label(panel.transform, "Requisito", 15, Accent, new Vector2(18f, -12f), new Vector2(230f, 22f), style: FontStyle.Bold);
            timerTime = Label(panel.transform, "Tiempo", 38, TextSoft, new Vector2(18f, -32f), new Vector2(160f, 46f), style: FontStyle.Bold);
            timerMedal = UiFactory.Image(panel.transform, "Medalla", Gold);
            var mrt = timerMedal.rectTransform;
            UiFactory.TopLeft(mrt);
            mrt.sizeDelta = new Vector2(30f, 30f);
            mrt.anchoredPosition = new Vector2(208f, -42f);
            timerMedal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f); // rombo
            timerNext = Label(panel.transform, "Siguiente", 15, Muted, new Vector2(18f, -80f), new Vector2(230f, 20f));
            var barBack = UiFactory.Image(panel.transform, "BarraFondo", new Color(1f, 1f, 1f, 0.12f));
            var brt = barBack.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.offsetMin = new Vector2(18f, 10f);
            brt.offsetMax = new Vector2(-18f, 14f);
            timerBar = UiFactory.Image(barBack.transform, "Barra", Gold);
            var frt = UiFactory.Stretch(timerBar.rectTransform);
            frt.pivot = new Vector2(0f, 0.5f);
        }

        void BuildQuickBar(Transform root)
        {
            const float size = 64f, gap = 10f;
            var bar = UiFactory.Rect(root, "AccesoRapido");
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(QuickSlots * size + (QuickSlots - 1) * gap, size);
            bar.anchoredPosition = new Vector2(0f, 28f);

            for (int i = 0; i < QuickSlots; i++)
            {
                var frame = UiFactory.Image(bar, $"Casilla{i + 1}", PanelColor);
                var rt = frame.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(i * (size + gap), 0f);
                slotFrames[i] = frame;

                var icon = UiFactory.Image(rt, "Icono", Color.white);
                var irt = icon.rectTransform;
                irt.sizeDelta = new Vector2(size - 18f, size - 18f);
                icon.preserveAspect = true;
                slotIcons[i] = icon;

                slotLetters[i] = UiFactory.Text(rt, "Inicial", 26, TextAnchor.MiddleCenter, new Color(0.1f, 0.08f, 0.06f));
                slotLetters[i].fontStyle = FontStyle.Bold;
                slotLetters[i].rectTransform.sizeDelta = new Vector2(size, size);

                var key = UiFactory.Text(rt, "Tecla", 14, TextAnchor.UpperLeft, Muted);
                var krt = key.rectTransform;
                UiFactory.TopLeft(krt);
                krt.sizeDelta = new Vector2(20f, 20f);
                krt.anchoredPosition = new Vector2(5f, -3f);
                key.text = (i + 1).ToString();
            }

            selectedName = UiFactory.Text(bar, "Seleccion", 17, TextAnchor.LowerCenter, TextSoft);
            var nrt = selectedName.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.pivot = new Vector2(0.5f, 0f);
            nrt.sizeDelta = new Vector2(400f, 24f);
            nrt.anchoredPosition = new Vector2(0f, 22f);

            staminaBack = UiFactory.Image(bar, "StaminaBack", new Color(0f, 0f, 0f, 0.45f));
            var srt = staminaBack.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(240f, 6f);
            srt.anchoredPosition = new Vector2(0f, 10f);
            staminaFill = UiFactory.Image(staminaBack.transform, "Fill", new Color(0.55f, 0.9f, 0.45f));
            var frt = UiFactory.Stretch(staminaFill.rectTransform);
            frt.pivot = new Vector2(0f, 0.5f);
        }

        // ---------- API: interacción y avisos ----------

        public void SetPrompt(string text)
        {
            bool has = !string.IsNullOrEmpty(text);
            prompt.text = has ? text : "";
            crosshair.color = has ? CrossActive : CrossIdle;
        }

        public void Toast(string text, float duration = 2f)
        {
            toast.text = text;
            toastTime = 0f;
            toastDuration = duration;
        }

        public void SetCrosshairVisible(bool visible)
        {
            crosshair.enabled = visible;
            prompt.enabled = visible;
        }

        // ---------- API: especialidad ----------

        /// <summary>Muestra la especialidad activa con su checklist de requisitos.</summary>
        public void ShowSpecialty(string title, string category, IReadOnlyList<(string text, bool done)> requirements)
        {
            specialtyCategory.text = category.ToUpperInvariant();
            specialtyTitle.text = title;
            var sb = new System.Text.StringBuilder();
            string done = ColorUtility.ToHtmlStringRGB(Done);
            for (int i = 0; i < requirements.Count; i++)
            {
                var (text, ok) = requirements[i];
                // ■ / □ existen en la fuente por defecto (Arial); ✓ no siempre.
                sb.Append(ok ? $"<color=#{done}>■ {text}</color>" : $"□ {text}");
                if (i < requirements.Count - 1) sb.Append('\n');
            }
            requirementList.supportRichText = true;
            requirementList.color = TextSoft;
            requirementList.text = sb.ToString();
        }

        /// <summary>Estado sin especialidad: invita a ir al Tablero del Campamento.</summary>
        public void ClearSpecialty()
        {
            specialtyCategory.text = $"CLASE: {playerClass.ToUpperInvariant()}";
            specialtyTitle.text = "Sin especialidad activa";
            requirementList.text = "Acepta una especialidad en el\nTablero del Campamento para ver\nsus requisitos aquí.";
            requirementList.color = Muted;
        }

        // ---------- API: cronómetro ----------

        /// <summary>
        /// Actualiza el cronómetro del requisito en curso. Los umbrales son los tiempos de oro, plata y bronce (s).
        /// Muestra la medalla que se conseguiría ahora y cuánto falta para perderla.
        /// </summary>
        public void SetTimer(string requirement, float elapsed, float gold, float silver, float bronze)
        {
            timerPanel.gameObject.SetActive(true);
            timerLabel.text = requirement.ToUpperInvariant();
            timerTime.text = Clock(elapsed);

            (Color color, string name, float limit, float from) = elapsed <= gold ? (Gold, "oro", gold, 0f)
                : elapsed <= silver ? (Silver, "plata", silver, gold)
                : elapsed <= bronze ? (Bronze, "bronce", bronze, silver)
                : (Bronze, "bronce", bronze, bronze);
            timerMedal.color = color;
            timerBar.color = color;
            if (elapsed <= bronze)
            {
                timerNext.text = $"Para {name}: {Clock(limit - elapsed)}";
                timerBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(1f - (elapsed - from) / Mathf.Max(limit - from, 0.01f)), 1f);
            }
            else
            {
                timerNext.text = "Sigue: la insignia nunca se pierde";
                timerBar.rectTransform.anchorMax = new Vector2(0f, 1f);
            }
        }

        public void HideTimer() => timerPanel.gameObject.SetActive(false);

        static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        // ---------- Acceso rápido ----------

        /// <summary>Llena las 5 casillas con las herramientas que hay en la mochila (en orden de aparición).</summary>
        public void RefreshQuickSlots()
        {
            for (int i = 0; i < QuickSlots; i++) slotItems[i] = null;
            if (backpack != null)
            {
                int n = 0;
                foreach (var stack in backpack.Stacks)
                {
                    if (n >= QuickSlots) break;
                    if (stack.item == null || !stack.item.isTool || System.Array.IndexOf(slotItems, stack.item) >= 0) continue;
                    slotItems[n++] = stack.item;
                }
            }

            for (int i = 0; i < QuickSlots; i++)
            {
                var item = slotItems[i];
                slotIcons[i].enabled = item != null;
                slotLetters[i].text = "";
                if (item != null)
                {
                    slotIcons[i].sprite = item.icon;
                    slotIcons[i].color = item.icon != null ? Color.white : item.color;
                    if (item.icon == null) slotLetters[i].text = item.displayName.Substring(0, 1).ToUpperInvariant();
                }
            }
            Select(selected);
        }

        void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, QuickSlots - 1);
            for (int i = 0; i < QuickSlots; i++)
                slotFrames[i].color = i == selected ? new Color(Accent.r, Accent.g, Accent.b, 0.85f) : PanelColor;
            selectedName.text = slotItems[selected] != null ? slotItems[selected].displayName : "";
        }

        // ---------- Bucle ----------

        void Update()
        {
            UpdateClock();
            if (centerTimer > 0f)
            {
                centerTimer -= Time.unscaledDeltaTime;
                var c = centerMessage.color;
                centerMessage.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(centerTimer / 0.5f));
                if (centerTimer <= 0f) centerMessage.text = "";
            }

            if (!string.IsNullOrEmpty(toast.text))
            {
                toastTime += Time.deltaTime;
                float a = Mathf.Clamp01((toastDuration - toastTime) / 0.4f);
                var c = toast.color;
                toast.color = new Color(c.r, c.g, c.b, a);
                if (toastTime >= toastDuration) toast.text = "";
            }

            var kb = Keyboard.current;
            if (kb != null && (player == null || !player.InputLocked))
            {
                if (kb.digit1Key.wasPressedThisFrame) Select(0);
                else if (kb.digit2Key.wasPressedThisFrame) Select(1);
                else if (kb.digit3Key.wasPressedThisFrame) Select(2);
                else if (kb.digit4Key.wasPressedThisFrame) Select(3);
                else if (kb.digit5Key.wasPressedThisFrame) Select(4);
            }
            var mouse = Mouse.current;
            if (mouse != null && (player == null || !player.InputLocked))
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll > 0.1f) Select((selected + QuickSlots - 1) % QuickSlots);
                else if (scroll < -0.1f) Select((selected + 1) % QuickSlots);
            }

            if (player != null)
            {
                float s = player.Stamina01;
                staminaFill.rectTransform.anchorMax = new Vector2(s, 1f);
                bool show = s < 0.999f;
                staminaBack.enabled = show;
                staminaFill.enabled = show;
            }
        }
    }
}
