using System.Collections.Generic;
using SpecialtiesRush.Crafting;
using SpecialtiesRush.Items;
using SpecialtiesRush.UI;
using SpecialtiesRush.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Crafteo (semana 2): objetos y recetas del GDD §6.3, estaciones en la mesa de trabajo y la fogata,
    /// retazos de tela junto al baúl y la pantalla de recetas.
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string RecipesDir = Root + "/Data/Recipes";

        static ItemData astillas, cuerdaReforzada, tela, bolsaMuestras, antorcha, mochilaCampana;
        static RecipeData[] workbenchRecipes, campfireRecipes;

        static void CreateRecipes()
        {
            EnsureFolder(RecipesDir);
            astillas = Item("astillas", "Astillas", "Madera fina para que prenda la fogata.", new Color(0.78f, 0.6f, 0.38f), 1, 1, 10);
            cuerdaReforzada = Item("cuerda_reforzada", "Cuerda reforzada", "Dos cuerdas trenzadas: aguanta mucho más.", new Color(0.7f, 0.55f, 0.3f), 1, 2, 2);
            tela = Item("tela", "Tela", "Retazos de lona y tela de algodón.", new Color(0.55f, 0.65f, 0.75f), 1, 1, 5);
            bolsaMuestras = Item("bolsa_muestras", "Bolsa de muestras", "Para guardar hojas sin estropearlas.", new Color(0.6f, 0.7f, 0.45f), 1, 1, 1, tool: true);
            antorcha = Item("antorcha", "Antorcha", "Luz portátil hecha en la fogata.", new Color(0.95f, 0.55f, 0.2f), 1, 2, 3);
            mochilaCampana = Item("mochila_campana", "Mochila de campaña", "Amplía la mochila a 8×5 casillas.", new Color(0.45f, 0.5f, 0.3f), 2, 2, 1);

            var cuerdaR = Recipe("cuerda", cuerda, 1, CraftingStationType.MesaDeTrabajo, true, null, (fibra, 3));
            var astillasR = Recipe("astillas", astillas, 2, CraftingStationType.MesaDeTrabajo, true, null, (ramas, 1));
            var hachaR = Recipe("hacha", hacha, 1, CraftingStationType.MesaDeTrabajo, true, null, (piedra, 1), (ramas, 1), (cuerda, 1));
            var reforzadaR = Recipe("cuerda_reforzada", cuerdaReforzada, 1, CraftingStationType.MesaDeTrabajo, false, "Recompensa de la especialidad Nudos", (cuerda, 2));
            var bolsaR = Recipe("bolsa_muestras", bolsaMuestras, 1, CraftingStationType.MesaDeTrabajo, false, "Se desbloquea con la especialidad Árboles", (fibra, 2), (tela, 1));
            var mochilaR = Recipe("mochila_campana", mochilaCampana, 1, CraftingStationType.MesaDeTrabajo, false, "Recompensa de Acampada y Fogatas", (tela, 2), (cuerdaReforzada, 2));
            mochilaR.backpackUpgrade = new Vector2Int(8, 5);
            mochilaR.craftSeconds = 2f;
            EditorUtility.SetDirty(mochilaR);
            var antorchaR = Recipe("antorcha", antorcha, 1, CraftingStationType.Fogata, true, null, (ramas, 1), (yesca, 1));

            workbenchRecipes = new[] { cuerdaR, astillasR, hachaR, reforzadaR, bolsaR, mochilaR };
            campfireRecipes = new[] { antorchaR };
            AssetDatabase.SaveAssets();
        }

        static RecipeData Recipe(string id, ItemData result, int count, CraftingStationType station, bool unlocked, string hint, params (ItemData item, int count)[] ingredients)
        {
            string path = $"{RecipesDir}/Receta_{id}.asset";
            var r = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
            if (r == null)
            {
                r = ScriptableObject.CreateInstance<RecipeData>();
                AssetDatabase.CreateAsset(r, path);
            }
            r.id = id;
            r.result = result;
            r.resultCount = count;
            r.station = station;
            r.unlockedByDefault = unlocked;
            r.unlockHint = hint;
            r.craftSeconds = 1.2f;
            r.backpackUpgrade = Vector2Int.zero;
            var list = new List<RecipeData.Ingredient>();
            foreach (var (item, n) in ingredients) list.Add(new RecipeData.Ingredient { item = item, count = n });
            r.ingredients = list.ToArray();
            EditorUtility.SetDirty(r);
            return r;
        }

        /// <summary>Añade estaciones, tela y pantalla de crafteo a la escena abierta. No duplica lo que ya exista.</summary>
        static void AttachCrafting()
        {
            int added = 0;
            var workbench = GameObject.Find("Mesa de trabajo");
            if (workbench != null && workbench.GetComponent<CraftingStation>() == null)
            {
                Undo.AddComponent<CraftingStation>(workbench).Configure("Mesa de trabajo", CraftingStationType.MesaDeTrabajo, workbenchRecipes);
                added++;
            }
            var campfire = GameObject.Find("Fogata central");
            if (campfire != null && campfire.GetComponent<CraftingStation>() == null)
            {
                Undo.AddComponent<CraftingStation>(campfire).Configure("Fogata", CraftingStationType.Fogata, campfireRecipes);
                added++;
            }

            // Retazos de tela junto al baúl (reaparecen: la tela hace falta para la bolsa y la mochila de campaña).
            var chest = GameObject.Find("Baúl");
            if (chest != null && GameObject.Find("Retazos de tela") == null)
            {
                var model = Load(Pandazole + "Leather.prefab");
                var at = chest.transform.position - Vector3.right * 1.3f;
                at = new Vector3(at.x, GroundYAny(at), at.z);
                if (model != null)
                {
                    var node = Pickup(chest.transform.parent, "Retazos de tela", model, at, 30f, Vector3.zero, 0.45f, tela, 1, 2, 60f);
                    Undo.RegisterCreatedObjectUndo(node, "Retazos de tela");
                    added++;
                }
            }

            if (Object.FindAnyObjectByType<CraftingUI>() == null)
            {
                var canvas = Canvas("Crafteo", 11);
                canvas.AddComponent<CraftingUI>();
                Undo.RegisterCreatedObjectUndo(canvas, "Pantalla de crafteo");
                added++;
            }
            Debug.Log($"[SpecialtiesRush] Crafteo: {added} elementos añadidos a la escena.");
        }

        /// <summary>Altura del suelo usando la física de la escena (sirve aunque el terreno no se haya generado en esta sesión).</summary>
        static float GroundYAny(Vector3 p)
        {
            foreach (var hit in Physics.RaycastAll(new Vector3(p.x, p.y + 5f, p.z), Vector3.down, 20f))
                if (hit.collider.name.StartsWith("Terreno")) return hit.point.y;
            return p.y;
        }

        [MenuItem("Specialties Rush/Añadir crafteo a la escena abierta")]
        public static void AddCraftingToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SpecialtiesRush] Sal de Play primero."); return; }
            rng = new System.Random(5);
            EnsureFolder(ItemsDir);
            EnsureFolder(MatDir);
            CreateItems();
            CreateRecipes();
            LoadLibrary();
            Physics.SyncTransforms();
            AttachCrafting();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
