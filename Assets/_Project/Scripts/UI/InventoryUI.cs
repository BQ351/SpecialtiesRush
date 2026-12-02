using SpecialtiesRush.Inventory;
using SpecialtiesRush.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>
    /// Pantalla de inventario. Tab abre/cierra la mochila; al usar un baúl se muestra al lado.
    /// Arrastrar mueve objetos, R los rota mientras se arrastran, Shift+clic los pasa al otro inventario.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class InventoryUI : MonoBehaviour
    {
        public static InventoryUI Instance { get; private set; }

        [SerializeField] GridInventory backpack;
        [SerializeField] PlayerController player;
        [SerializeField] float maxContainerDistance = 4f;

        RectTransform root;
        GridPanel backpackPanel, containerPanel;
        GridInventory container;
        Transform containerAnchor;

        public RectTransform DragLayer { get; private set; }
        public ItemView ActiveDrag { get; set; }
        public bool IsOpen => root != null && root.gameObject.activeSelf;

        void Awake()
        {
            Instance = this;
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (backpack == null && player != null) backpack = player.GetComponent<GridInventory>();
            Build();
            root.gameObject.SetActive(false);
        }

        void Build()
        {
            root = UiFactory.Stretch(UiFactory.Rect(transform, "InventoryScreen"));
            var dim = UiFactory.Image(root, "Dim", new Color(0.05f, 0.08f, 0.06f, 0.6f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);

            var row = UiFactory.Rect(root, "Panels");
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 48f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = row.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            backpackPanel = GridPanel.Create(row, "BackpackPanel");
            containerPanel = GridPanel.Create(row, "ContainerPanel");

            DragLayer = UiFactory.Stretch(UiFactory.Rect(root, "DragLayer"));
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            // Tab cierra el crafteo, no abre la mochila (también en el mismo frame en que se cerró).
            if (CraftingUI.Instance != null && (CraftingUI.Instance.IsOpen || CraftingUI.Instance.ClosedFrame == Time.frameCount)) return;
            if (SpecialtyBoardUI.Instance != null && (SpecialtyBoardUI.Instance.IsOpen || SpecialtyBoardUI.Instance.ClosedFrame == Time.frameCount)) return;
            if (Puzzles.PuzzleBase.AnyActive) return; // no abrir la mochila en medio de un puzle

            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else Open(null);
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            if (IsOpen && containerAnchor != null && player != null &&
                Vector3.Distance(player.transform.position, containerAnchor.position) > maxContainerDistance)
                Close();
        }

        /// <summary>Abre la mochila y, opcionalmente, un contenedor (baúl) al lado.</summary>
        public void Open(GridInventory other, Transform anchor = null)
        {
            container = other;
            containerAnchor = anchor;
            backpackPanel.Bind(backpack);
            containerPanel.gameObject.SetActive(other != null);
            if (other != null) containerPanel.Bind(other);

            root.gameObject.SetActive(true);
            if (player != null) player.InputLocked = true;
            Hud.Instance?.SetCrosshairVisible(false);
        }

        public void Close()
        {
            if (ActiveDrag != null) ActiveDrag.CancelDrag();
            backpackPanel.Bind(null);
            containerPanel.Bind(null);
            container = null;
            containerAnchor = null;

            root.gameObject.SetActive(false);
            if (player != null) player.InputLocked = false;
            Hud.Instance?.SetCrosshairVisible(true);
        }

        public GridPanel PanelUnder(Vector2 screenPos)
        {
            if (backpackPanel.ContainsScreenPoint(screenPos)) return backpackPanel;
            if (container != null && containerPanel.ContainsScreenPoint(screenPos)) return containerPanel;
            return null;
        }

        /// <summary>El inventario "del otro lado" para Shift+clic, o null si no hay baúl abierto.</summary>
        public GridInventory OtherInventory(GridInventory from)
        {
            if (container == null) return null;
            return from == backpack ? container : backpack;
        }
    }
}
