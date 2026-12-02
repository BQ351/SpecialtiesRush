using System.Collections.Generic;
using SpecialtiesRush.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace SpecialtiesRush.UI
{
    /// <summary>Dibuja un GridInventory: casillas de fondo y una vista por pila de objetos.</summary>
    public class GridPanel : MonoBehaviour
    {
        public const float Cell = 64f;
        const float Pad = 16f;
        const float TitleH = 36f;

        GridInventory inventory;
        RectTransform panelRect;
        RectTransform grid;
        RectTransform cellsRoot;
        RectTransform itemsRoot;
        Text title;
        int builtW = -1, builtH = -1;
        readonly List<ItemView> views = new();

        public GridInventory Inventory => inventory;
        public RectTransform Grid => grid;

        public static GridPanel Create(Transform parent, string name)
        {
            var rt = UiFactory.Rect(parent, name);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.13f, 0.09f, 0.95f);
            var panel = rt.gameObject.AddComponent<GridPanel>();
            panel.panelRect = rt;

            panel.title = UiFactory.Text(rt, "Title", 24, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.7f));
            var trt = panel.title.rectTransform;
            UiFactory.TopLeft(trt);
            trt.anchoredPosition = new Vector2(Pad, -6f);
            trt.sizeDelta = new Vector2(400f, TitleH - 6f);

            panel.grid = UiFactory.Rect(rt, "Grid");
            UiFactory.TopLeft(panel.grid);
            panel.grid.anchoredPosition = new Vector2(Pad, -TitleH);
            panel.cellsRoot = UiFactory.Rect(panel.grid, "Cells");
            UiFactory.TopLeft(panel.cellsRoot);
            panel.itemsRoot = UiFactory.Rect(panel.grid, "Items");
            UiFactory.TopLeft(panel.itemsRoot);
            return panel;
        }

        public void Bind(GridInventory inv)
        {
            if (inventory != null) inventory.Changed -= Refresh;
            inventory = inv;
            if (inventory != null)
            {
                inventory.Changed += Refresh;
                Refresh();
            }
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= Refresh;
        }

        public void Refresh()
        {
            if (inventory == null) return;
            int w = inventory.Width, h = inventory.Height;
            title.text = $"{inventory.DisplayName}  ({w}×{h})";

            if (w != builtW || h != builtH) BuildCells(w, h);

            foreach (var v in views)
                if (v != null) Destroy(v.gameObject);
            views.Clear();

            foreach (var s in inventory.Stacks)
                views.Add(ItemView.Create(this, itemsRoot, s));
        }

        void BuildCells(int w, int h)
        {
            builtW = w;
            builtH = h;
            for (int i = cellsRoot.childCount - 1; i >= 0; i--) Destroy(cellsRoot.GetChild(i).gameObject);

            var size = new Vector2(w * Cell, h * Cell);
            grid.sizeDelta = cellsRoot.sizeDelta = itemsRoot.sizeDelta = size;
            panelRect.sizeDelta = new Vector2(size.x + Pad * 2f, size.y + TitleH + Pad);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var cell = UiFactory.Image(cellsRoot, $"Cell_{x}_{y}", new Color(1f, 1f, 1f, 0.07f));
                var crt = cell.rectTransform;
                UiFactory.TopLeft(crt);
                crt.anchoredPosition = CellToLocal(x, y) + new Vector2(2f, -2f);
                crt.sizeDelta = new Vector2(Cell - 4f, Cell - 4f);
            }
        }

        public static Vector2 CellToLocal(int x, int y) => new(x * Cell, -y * Cell);

        public bool ContainsScreenPoint(Vector2 screen) =>
            gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(panelRect, screen, null);

        /// <summary>Casilla bajo un punto de pantalla. Puede quedar fuera de rango (negativa o mayor que la cuadrícula).</summary>
        public Vector2Int ScreenToCell(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(grid, screen, null, out var local);
            // El pivote de la cuadrícula está arriba a la izquierda: x crece a la derecha, y hacia abajo.
            return new Vector2Int(Mathf.FloorToInt(local.x / Cell), Mathf.FloorToInt(-local.y / Cell));
        }
    }
}
