using SpecialtiesRush.Inventory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>Vista de una pila en la cuadrícula. Se arrastra para mover; R rota; Shift+clic transfiere.</summary>
    public class ItemView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        GridPanel owner;
        ItemStack stack;
        RectTransform rt;
        CanvasGroup group;
        Image body;

        bool dragging;
        bool dragRotated;
        Vector2Int grabCell;    // casilla del objeto que se agarró, relativa a su esquina superior izquierda
        Vector2 lastPointer;

        public static ItemView Create(GridPanel owner, RectTransform parent, ItemStack stack)
        {
            var rt = UiFactory.Rect(parent, stack.item.displayName);
            UiFactory.TopLeft(rt);
            var view = rt.gameObject.AddComponent<ItemView>();
            view.owner = owner;
            view.stack = stack;
            view.rt = rt;
            view.group = rt.gameObject.AddComponent<CanvasGroup>();

            view.body = rt.gameObject.AddComponent<Image>();
            view.body.raycastTarget = true;
            if (stack.item.icon != null)
            {
                view.body.sprite = stack.item.icon;
                view.body.preserveAspect = true;
            }
            else
            {
                view.body.color = stack.item.color;
            }

            var label = UiFactory.Text(rt, "Name", 13, TextAnchor.UpperLeft, Color.white);
            var lrt = UiFactory.Stretch(label.rectTransform);
            lrt.offsetMin = new Vector2(5f, 4f);
            lrt.offsetMax = new Vector2(-4f, -3f);
            label.text = stack.item.displayName;

            if (stack.item.maxStack > 1)
            {
                var count = UiFactory.Text(rt, "Count", 18, TextAnchor.LowerRight, Color.white);
                var cr = UiFactory.Stretch(count.rectTransform);
                cr.offsetMin = new Vector2(4f, 2f);
                cr.offsetMax = new Vector2(-5f, -2f);
                count.text = $"x{stack.count}";
            }

            view.Layout(stack.x, stack.y, stack.W, stack.H);
            return view;
        }

        void Layout(int x, int y, int w, int h)
        {
            rt.anchoredPosition = GridPanel.CellToLocal(x, y) + new Vector2(3f, -3f);
            rt.sizeDelta = new Vector2(w * GridPanel.Cell - 6f, h * GridPanel.Cell - 6f);
        }

        int DragW => dragRotated ? stack.item.height : stack.item.width;
        int DragH => dragRotated ? stack.item.width : stack.item.height;

        // ---------- Arrastrar ----------

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var ui = InventoryUI.Instance;
            if (ui == null) return;

            dragging = true;
            dragRotated = stack.rotated;
            var cell = owner.ScreenToCell(e.position);
            grabCell = new Vector2Int(Mathf.Clamp(cell.x - stack.x, 0, stack.W - 1), Mathf.Clamp(cell.y - stack.y, 0, stack.H - 1));

            rt.SetParent(ui.DragLayer, true);
            rt.SetAsLastSibling();
            group.blocksRaycasts = false;
            group.alpha = 0.85f;
            ui.ActiveDrag = this;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;
            lastPointer = e.position;
            Follow();
        }

        void Follow()
        {
            var layer = InventoryUI.Instance.DragLayer;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, lastPointer, null, out var local);
            // Convertir a coordenadas con origen arriba a la izquierda de la capa.
            var topLeft = local + new Vector2(layer.rect.width * layer.pivot.x, -layer.rect.height * (1f - layer.pivot.y));
            var offset = new Vector2((grabCell.x + 0.5f) * GridPanel.Cell, -(grabCell.y + 0.5f) * GridPanel.Cell);
            rt.anchoredPosition = topLeft - offset;
            rt.sizeDelta = new Vector2(DragW * GridPanel.Cell - 6f, DragH * GridPanel.Cell - 6f);
        }

        void Update()
        {
            if (!dragging) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool rotate = (kb != null && kb.rKey.wasPressedThisFrame) ||
                          (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f);
            if (rotate && stack.item.width != stack.item.height)
            {
                dragRotated = !dragRotated;
                grabCell = new Vector2Int(Mathf.Min(grabCell.y, DragW - 1), Mathf.Min(grabCell.x, DragH - 1));
                Follow();
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            var ui = InventoryUI.Instance;
            ui.ActiveDrag = null;

            bool placed = false;
            var target = ui.PanelUnder(e.position);
            if (target != null && target.Inventory != null)
            {
                var cell = target.ScreenToCell(e.position) - grabCell;
                placed = target.Inventory.TryDrop(owner.Inventory, stack, cell.x, cell.y, dragRotated);
            }

            if (!placed)
            {
                Hud.Instance?.Toast("No cabe ahí", 1f);
                owner.Refresh();
            }
            // Si se colocó, el evento Changed ya redibujó los paneles.
            if (this != null) Destroy(gameObject);
        }

        public void CancelDrag()
        {
            if (!dragging) return;
            dragging = false;
            owner.Refresh();
            Destroy(gameObject);
        }

        // ---------- Clic ----------

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging || e.button != PointerEventData.InputButton.Left) return;
            var kb = Keyboard.current;
            bool shift = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            if (!shift) return;

            var other = InventoryUI.Instance.OtherInventory(owner.Inventory);
            if (other == null) return;
            int before = stack.count;
            owner.Inventory.QuickTransfer(stack, other);
            if (stack.count == before) Hud.Instance?.Toast($"No cabe en {other.DisplayName}", 1f);
        }
    }
}
