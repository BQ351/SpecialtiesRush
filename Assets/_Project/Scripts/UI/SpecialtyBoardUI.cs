using System.Collections.Generic;
using System.Text;
using SpecialtiesRush.Player;
using SpecialtiesRush.Specialties;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>
    /// Pantalla del Tablero del Campamento: cada especialidad con su categoría, estado (disponible, bloqueada,
    /// en curso, completada con su rango), sus requisitos y el botón para aceptarla o retomarla.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class SpecialtyBoardUI : MonoBehaviour
    {
        public static SpecialtyBoardUI Instance { get; private set; }

        [SerializeField] float maxDistance = 4.5f;

        static readonly Color PanelColor = new(0.16f, 0.13f, 0.09f, 0.96f);
        static readonly Color CardColor = new(1f, 1f, 1f, 0.05f);
        static readonly Color Accent = new(1f, 0.76f, 0.32f);
        static readonly Color Soft = new(1f, 0.95f, 0.85f);
        static readonly Color Muted = new(1f, 1f, 1f, 0.45f);

        RectTransform root, list;
        Text footer;
        PlayerController player;
        Transform anchor;
        int openedFrame;
        readonly List<(SpecialtyData s, Text status, Text reqs, Button button, Text label)> cards = new();

        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public int ClosedFrame { get; private set; } = -1;

        void Awake()
        {
            Instance = this;
            player = FindAnyObjectByType<PlayerController>();
            Build();
            root.gameObject.SetActive(false);
        }

        void Build()
        {
            root = UiFactory.Stretch(UiFactory.Rect(transform, "BoardScreen"));
            UiFactory.Stretch(UiFactory.Image(root, "Dim", new Color(0.05f, 0.08f, 0.06f, 0.6f), raycast: true).rectTransform);

            var panel = UiFactory.Image(root, "Panel", PanelColor, raycast: true).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(1180f, 680f);

            var title = UiFactory.Text(panel, "Title", 32, TextAnchor.MiddleLeft, Accent);
            title.fontStyle = FontStyle.Bold;
            title.text = "Tablero del Campamento";
            var trt = title.rectTransform;
            UiFactory.TopLeft(trt);
            trt.anchoredPosition = new Vector2(28f, -14f);
            trt.sizeDelta = new Vector2(700f, 44f);

            var subtitle = UiFactory.Text(panel, "Subtitle", 18, TextAnchor.MiddleLeft, Muted);
            subtitle.text = "Completa todas las especialidades antes de que termine el campamento para investirte de clase.";
            var srt = subtitle.rectTransform;
            UiFactory.TopLeft(srt);
            srt.anchoredPosition = new Vector2(28f, -56f);
            srt.sizeDelta = new Vector2(1100f, 26f);

            list = UiFactory.Rect(panel, "Cards");
            UiFactory.TopLeft(list);
            list.anchoredPosition = new Vector2(20f, -96f);
            list.sizeDelta = new Vector2(1140f, 500f);
            var layout = list.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            footer = UiFactory.Text(panel, "Footer", 17, TextAnchor.MiddleLeft, Muted);
            var frt = footer.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.offsetMin = new Vector2(28f, 16f);
            frt.offsetMax = new Vector2(-28f, 48f);
        }

        public void Open(Transform boardAnchor)
        {
            anchor = boardAnchor;
            BuildCards();
            Refresh();
            footer.text = "Una especialidad activa a la vez: puedes cambiar y lo ya completado se conserva · Esc / Tab / E para cerrar";
            footer.color = Muted;
            root.gameObject.SetActive(true);
            openedFrame = Time.frameCount;
            if (player != null) player.InputLocked = true;
            Hud.Instance?.SetCrosshairVisible(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            ClosedFrame = Time.frameCount;
            if (player != null) player.InputLocked = false;
            Hud.Instance?.SetCrosshairVisible(true);
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && Time.frameCount != openedFrame &&
                (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                Close();
                return;
            }
            if (anchor != null && player != null && Vector3.Distance(player.transform.position, anchor.position) > maxDistance) Close();
        }

        void BuildCards()
        {
            for (int i = list.childCount - 1; i >= 0; i--) DestroyImmediate(list.GetChild(i).gameObject);
            cards.Clear();
            var manager = SpecialtyManager.Instance;
            if (manager == null) return;

            foreach (var s in manager.Specialties)
            {
                if (s == null) continue;
                var card = UiFactory.Image(list, s.id, CardColor).rectTransform;
                card.sizeDelta = new Vector2(370f, 500f);

                var stripe = UiFactory.Image(card, "Categoria", s.categoryColor).rectTransform;
                stripe.anchorMin = new Vector2(0f, 1f);
                stripe.anchorMax = new Vector2(1f, 1f);
                stripe.pivot = new Vector2(0.5f, 1f);
                stripe.sizeDelta = new Vector2(0f, 6f);

                var category = Label(card, "Categoria", s.category.ToUpperInvariant(), 15, s.categoryColor, -18f, 22f);
                category.fontStyle = FontStyle.Bold;
                var name = Label(card, "Nombre", s.displayName, 28, Soft, -40f, 38f);
                name.fontStyle = FontStyle.Bold;
                var status = Label(card, "Estado", "", 17, Accent, -82f, 24f);
                var reqs = Label(card, "Requisitos", "", 17, Soft, -116f, 300f);
                reqs.supportRichText = true;
                reqs.lineSpacing = 1.1f;

                var buttonImage = UiFactory.Image(card, "Aceptar", Accent, raycast: true);
                var brt = buttonImage.rectTransform;
                brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0f);
                brt.sizeDelta = new Vector2(320f, 50f);
                brt.anchoredPosition = new Vector2(0f, 18f);
                var button = buttonImage.gameObject.AddComponent<Button>();
                var colors = button.colors;
                colors.disabledColor = new Color(0.35f, 0.33f, 0.3f, 1f);
                colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
                button.colors = colors;
                var label = UiFactory.Text(brt, "Texto", 21, TextAnchor.MiddleCenter, new Color(0.15f, 0.1f, 0.05f));
                label.fontStyle = FontStyle.Bold;
                UiFactory.Stretch(label.rectTransform);
                var sp = s;
                button.onClick.AddListener(() => OnAccept(sp));

                cards.Add((s, status, reqs, button, label));
            }
        }

        static Text Label(RectTransform parent, string name, string text, int size, Color color, float y, float height)
        {
            var t = UiFactory.Text(parent, name, size, TextAnchor.UpperLeft, color);
            t.text = text;
            var rt = t.rectTransform;
            UiFactory.TopLeft(rt);
            rt.anchoredPosition = new Vector2(18f, y);
            rt.sizeDelta = new Vector2(334f, height);
            return t;
        }

        void Refresh()
        {
            var manager = SpecialtyManager.Instance;
            if (manager == null) return;
            foreach (var (s, status, reqs, button, label) in cards)
            {
                var p = manager.Get(s);
                bool unlocked = manager.IsUnlocked(s);
                bool active = manager.Active == s;

                status.text = p.completed ? $"Completada · insignia {p.rank}"
                    : active ? "En curso"
                    : !unlocked ? $"Bloqueada: primero {s.prerequisite.displayName}"
                    : p.accepted ? $"En pausa ({p.current}/{s.requirements.Length})"
                    : "Disponible";
                status.color = p.completed ? new Color(0.6f, 0.92f, 0.5f) : !unlocked ? Muted : Accent;

                var sb = new StringBuilder();
                for (int i = 0; i < s.requirements.Length; i++)
                {
                    var r = s.requirements[i];
                    bool done = p.completed || i < p.current;
                    string mark = done ? "■" : "□";
                    string medal = done && p.medals[i] != Medal.None ? $" · {p.medals[i]}" : "";
                    sb.Append(done ? $"<color=#9BE27F>{mark} {r.title}{medal}</color>" : $"{mark} {r.title}");
                    string type = r.type switch { RequirementType.Fisico => "Físico", RequirementType.Recoleccion => "Recolección", _ => r.type.ToString() };
                    sb.Append($"\n   <size=14><color=#FFFFFF80>{type} · oro {r.gold:0}s / plata {r.silver:0}s / bronce {r.bronze:0}s</color></size>\n");
                }
                if (!string.IsNullOrEmpty(s.rewardText)) sb.Append($"\n<color=#FFC25080>Recompensa: {s.rewardText}</color>");
                reqs.text = sb.ToString();
                reqs.color = unlocked ? Soft : Muted;

                button.interactable = unlocked && !p.completed && !active;
                label.text = p.completed ? "Completada" : active ? "En curso" : !unlocked ? "Bloqueada" : p.accepted ? "Retomar" : "Aceptar";
            }
        }

        void OnAccept(SpecialtyData s)
        {
            var manager = SpecialtyManager.Instance;
            if (manager == null) return;
            bool ok = manager.Accept(s, out string message);
            footer.text = message;
            footer.color = ok ? new Color(0.6f, 0.92f, 0.5f) : new Color(1f, 0.55f, 0.45f);
            Hud.Instance?.Toast(message, 2.5f);
            Refresh();
        }
    }
}
