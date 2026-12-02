using System;
using System.Collections.Generic;
using SpecialtiesRush.Items;
using UnityEngine;

namespace SpecialtiesRush.Inventory
{
    /// <summary>Una pila de objetos colocada en la cuadrícula. (x, y) es la casilla superior izquierda.</summary>
    [Serializable]
    public class ItemStack
    {
        public ItemData item;
        public int count;
        public int x, y;
        public bool rotated;

        public int W => rotated ? item.height : item.width;
        public int H => rotated ? item.width : item.height;
        public int Room => item.maxStack - count;

        public bool Covers(int cx, int cy) => cx >= x && cx < x + W && cy >= y && cy < y + H;
    }

    /// <summary>
    /// Inventario en cuadrícula (mochila o baúl). Cada objeto ocupa una forma de W×H casillas
    /// y puede rotarse. Los objetos iguales se apilan hasta maxStack.
    /// </summary>
    public class GridInventory : MonoBehaviour
    {
        [SerializeField] string displayName = "Mochila";
        [SerializeField, Min(1)] int width = 6;
        [SerializeField, Min(1)] int height = 4;

        readonly List<ItemStack> stacks = new();

        public event Action Changed;

        public string DisplayName => displayName;
        public int Width => width;
        public int Height => height;
        public IReadOnlyList<ItemStack> Stacks => stacks;

        public void Configure(string name, int w, int h)
        {
            displayName = name;
            width = w;
            height = h;
            Changed?.Invoke();
        }

        /// <summary>Agranda la cuadrícula (p. ej. mochila de campaña). Falla si algo quedaría fuera.</summary>
        public bool TryResize(int w, int h)
        {
            foreach (var s in stacks)
                if (s.x + s.W > w || s.y + s.H > h) return false;
            width = w;
            height = h;
            Changed?.Invoke();
            return true;
        }

        // ---------- Consultas ----------

        public ItemStack GetAt(int cx, int cy)
        {
            foreach (var s in stacks)
                if (s.Covers(cx, cy)) return s;
            return null;
        }

        public int Count(ItemData item)
        {
            int n = 0;
            foreach (var s in stacks)
                if (s.item == item) n += s.count;
            return n;
        }

        public bool Has(ItemData item, int amount = 1) => Count(item) >= amount;

        public bool Fits(int x, int y, int w, int h, ItemStack ignore = null)
        {
            if (x < 0 || y < 0 || x + w > width || y + h > height) return false;
            foreach (var s in stacks)
            {
                if (s == ignore) continue;
                bool overlap = x < s.x + s.W && x + w > s.x && y < s.y + s.H && y + h > s.y;
                if (overlap) return false;
            }
            return true;
        }

        public bool TryFindSpace(ItemData item, out int fx, out int fy, out bool rotated)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                rotated = pass == 1;
                if (rotated && item.width == item.height) break;
                int w = rotated ? item.height : item.width;
                int h = rotated ? item.width : item.height;
                for (int y = 0; y <= height - h; y++)
                for (int x = 0; x <= width - w; x++)
                {
                    if (Fits(x, y, w, h))
                    {
                        fx = x;
                        fy = y;
                        return true;
                    }
                }
            }
            fx = fy = 0;
            rotated = false;
            return false;
        }

        // ---------- Modificaciones ----------

        /// <summary>Agrega objetos llenando primero pilas existentes. Devuelve cuántos NO cupieron.</summary>
        public int Add(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return amount;
            int left = amount;

            foreach (var s in stacks)
            {
                if (left == 0) break;
                if (s.item != item || s.Room <= 0) continue;
                int moved = Mathf.Min(s.Room, left);
                s.count += moved;
                left -= moved;
            }

            while (left > 0 && TryFindSpace(item, out int x, out int y, out bool rot))
            {
                int moved = Mathf.Min(item.maxStack, left);
                stacks.Add(new ItemStack { item = item, count = moved, x = x, y = y, rotated = rot });
                left -= moved;
            }

            if (left != amount) Changed?.Invoke();
            return left;
        }

        /// <summary>Quita una cantidad de un objeto si la hay completa. Vacía primero las pilas pequeñas.</summary>
        public bool Remove(ItemData item, int amount)
        {
            if (Count(item) < amount) return false;
            stacks.Sort((a, b) => a.count.CompareTo(b.count));
            for (int i = 0; i < stacks.Count && amount > 0; i++)
            {
                var s = stacks[i];
                if (s.item != item) continue;
                int taken = Mathf.Min(s.count, amount);
                s.count -= taken;
                amount -= taken;
            }
            stacks.RemoveAll(s => s.count <= 0);
            Changed?.Invoke();
            return true;
        }

        public void RemoveStack(ItemStack s)
        {
            if (stacks.Remove(s)) Changed?.Invoke();
        }

        public void Clear()
        {
            stacks.Clear();
            Changed?.Invoke();
        }

        /// <summary>
        /// Suelta la pila <paramref name="s"/> (que vive en <paramref name="from"/>) en (x, y) de este inventario.
        /// Si cae sobre una pila del mismo objeto, las fusiona. Sirve para mover dentro del mismo
        /// inventario o para pasar objetos entre mochila y baúl.
        /// </summary>
        public bool TryDrop(GridInventory from, ItemStack s, int x, int y, bool rotated)
        {
            int w = rotated ? s.item.height : s.item.width;
            int h = rotated ? s.item.width : s.item.height;

            // Fusionar con una pila igual que esté bajo la casilla superior izquierda.
            var target = GetAt(x, y);
            if (target != null && target != s && target.item == s.item && target.Room > 0)
            {
                int moved = Mathf.Min(target.Room, s.count);
                target.count += moved;
                s.count -= moved;
                if (s.count <= 0) from.stacks.Remove(s);
                from.Changed?.Invoke();
                if (from != this) Changed?.Invoke();
                return true;
            }

            if (from == this)
            {
                if (!Fits(x, y, w, h, s)) return false;
                s.x = x;
                s.y = y;
                s.rotated = rotated;
                Changed?.Invoke();
                return true;
            }

            if (!Fits(x, y, w, h)) return false;
            from.stacks.Remove(s);
            stacks.Add(new ItemStack { item = s.item, count = s.count, x = x, y = y, rotated = rotated });
            from.Changed?.Invoke();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Pasa una pila completa a otro inventario con colocación automática.</summary>
        public void QuickTransfer(ItemStack s, GridInventory to)
        {
            int left = to.Add(s.item, s.count);
            s.count = left;
            if (s.count <= 0) stacks.Remove(s);
            Changed?.Invoke();
        }
    }
}
