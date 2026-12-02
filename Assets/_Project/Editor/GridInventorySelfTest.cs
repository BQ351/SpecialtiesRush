using System;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Items;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Comprobaciones rápidas de la lógica de la mochila. Menú: Specialties Rush → Probar mochila.
    /// En línea de comandos: -executeMethod SpecialtiesRush.EditorTools.GridInventorySelfTest.RunBatch
    /// </summary>
    public static class GridInventorySelfTest
    {
        static int failures;

        [MenuItem("Specialties Rush/Probar mochila (self-test)")]
        public static void Run()
        {
            failures = 0;
            var sticks = Make("Ramas", 1, 1, 10);
            var axe = Make("Hacha", 1, 2, 1);

            var go = new GameObject("SelfTest");
            var go2 = new GameObject("SelfTest2");
            try
            {
                var bag = go.AddComponent<GridInventory>();
                var chest = go2.AddComponent<GridInventory>();

                bag.Configure("Mochila", 6, 4);
                Check("Agregar 25 ramas no deja sobrante", bag.Add(sticks, 25) == 0);
                Check("25 ramas = 3 pilas", bag.Stacks.Count == 3 && bag.Count(sticks) == 25);

                Check("Quitar 15 ramas", bag.Remove(sticks, 15) && bag.Count(sticks) == 10);
                Check("No quitar más de lo que hay", !bag.Remove(sticks, 11) && bag.Count(sticks) == 10);

                bag.Clear();
                int left = bag.Add(axe, 13);
                Check("6×4 admite 12 hachas de 1×2; sobra 1", left == 1 && bag.Count(axe) == 12);

                bag.Clear();
                bag.Configure("Mochila", 2, 1);
                Check("Un objeto 1×2 se rota para caber en 2×1", bag.Add(axe, 1) == 0 && bag.Stacks[0].rotated);

                bag.Configure("Mochila", 6, 4);
                bag.Clear();
                bag.Add(axe, 1); // en (0,0) ocupando (0,0)-(0,1)
                bag.Add(sticks, 5); // en (1,0)
                var axeStack = bag.Stacks[0];
                Check("No se puede soltar encima de otro objeto", !bag.TryDrop(bag, axeStack, 1, 0, false));
                Check("Mover dentro de la mochila", bag.TryDrop(bag, axeStack, 4, 2, false) && axeStack.x == 4 && axeStack.y == 2);
                Check("No se puede soltar fuera de la cuadrícula", !bag.TryDrop(bag, axeStack, 5, 3, false));

                chest.Configure("Baúl", 10, 6);
                chest.Add(sticks, 8);
                var bagSticks = bag.GetAt(1, 0);
                // Baúl: 8 ramas (máx. 10 por pila). Soltar 5 encima → llena hasta 10 y quedan 3 en la mochila.
                Check("Soltar ramas sobre ramas del baúl las fusiona hasta el máximo", chest.TryDrop(bag, bagSticks, 0, 0, false)
                                                                     && chest.Count(sticks) == 10 && bag.Count(sticks) == 3);
                Check("Pasar hacha al baúl en casilla libre", chest.TryDrop(bag, axeStack, 5, 0, true) && chest.Count(axe) == 1 && bag.Count(axe) == 0);

                var chestAxe = chest.GetAt(5, 0);
                chest.QuickTransfer(chestAxe, bag);
                Check("Shift+clic devuelve el hacha a la mochila", bag.Count(axe) == 1 && chest.Count(axe) == 0);

                bag.Clear();
                bag.Add(sticks, 1);
                bag.TryDrop(bag, bag.Stacks[0], 5, 3, false);
                Check("No se encoge la mochila si algo quedaría fuera", !bag.TryResize(4, 4));
                Check("La mochila crece a 8×5", bag.TryResize(8, 5) && bag.Width == 8 && bag.Height == 5);
            }
            catch (Exception e)
            {
                failures++;
                Debug.LogError($"[SelfTest] EXCEPCIÓN: {e}");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(go2);
                Object.DestroyImmediate(sticks);
                Object.DestroyImmediate(axe);
            }

            Debug.Log(failures == 0 ? "[SelfTest] TODO OK" : $"[SelfTest] {failures} FALLO(S)");
        }

        public static void RunBatch()
        {
            Run();
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static ItemData Make(string name, int w, int h, int stack)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.displayName = name;
            item.width = w;
            item.height = h;
            item.maxStack = stack;
            return item;
        }

        static void Check(string label, bool ok)
        {
            if (ok) Debug.Log($"[SelfTest] OK    {label}");
            else
            {
                failures++;
                Debug.LogError($"[SelfTest] FALLO {label}");
            }
        }
    }
}
