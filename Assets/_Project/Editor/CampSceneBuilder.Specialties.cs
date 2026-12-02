using SpecialtiesRush.Crafting;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Items;
using SpecialtiesRush.Player;
using SpecialtiesRush.Specialties;
using SpecialtiesRush.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Especialidades de la beta (GDD §6.2) como datos, el SpecialtyManager y el Tablero del Campamento en la plaza.
    /// Los requisitos de puzle usan reglas "Event" con claves (p. ej. "nudos.partes") que los puzles llamarán al completarse.
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string SpecialtiesDir = Root + "/Data/Specialties";
        static SpecialtyData[] specialtyAssets;

        static readonly Color Recreativas = new(0.95f, 0.6f, 0.2f);
        static readonly Color Naturaleza = new(0.45f, 0.8f, 0.4f);

        static void CreateSpecialties()
        {
            EnsureFolder(SpecialtiesDir);
            RecipeData reforzadaR = null, bolsaR = null, mochilaR = null;
            foreach (var r in workbenchRecipes)
            {
                if (r.id == "cuerda_reforzada") reforzadaR = r;
                if (r.id == "bolsa_muestras") bolsaR = r;
                if (r.id == "mochila_campana") mochilaR = r;
            }

            var nudos = Specialty("nudos", "Nudos", "Actividades recreativas", Recreativas, null,
                "Receta de cuerda reforzada y acceso al otro lado del arroyo",
                new[]
                {
                    // Cuenta cualquier cuerda en la mochila: fabricada (3 fibras) o tomada del rollo junto a la cabaña.
                    new Requirement
                    {
                        title = "Conseguir cuerda", type = RequirementType.Crafteo,
                        detail = "Fabrica una cuerda (3 fibras en la mesa de trabajo) o toma una del rollo junto a la cabaña",
                        gold = 40, silver = 70, bronze = 120, rule = CompletionRule.HaveItems,
                        items = new[] { new ItemCount { item = cuerda, count = 1 } },
                        startItems = new[] { fibra, cuerda }, startOnCraftingStation = true,
                    },
                    EventReq("Partes de la cuerda", RequirementType.Conocimiento, "Señalar chicote, firme y seno en una cuerda 3D", "nudos.partes", 20, 40, 60),
                    EventReq("Atar 4 nudos básicos", RequirementType.Fisico, "Llano, ballestrinque, as de guía y ocho", "nudos.cuatro", 60, 100, 160),
                    EventReq("Nudo en uso", RequirementType.Entorno, "Usar el ballestrinque para fijar la cuerda y cruzar el arroyo", "nudos.uso", 30, 60, 90),
                });
            nudos.recipesOnComplete = reforzadaR != null ? new[] { reforzadaR } : new RecipeData[0];

            var acampada = Specialty("acampada", "Acampada y Fogatas", "Actividades recreativas", Recreativas, nudos,
                "Mochila de campaña (8×5) y la fogata como punto de guardado",
                new[]
                {
                    EventReq("Elegir el sitio", RequirementType.Conocimiento, "Zona plana, lejos del agua y de ramas secas", "acampada.sitio", 15, 30, 45),
                    EventReq("Armar la tienda", RequirementType.Fisico, "Suelo, varillas, lona, estacas y vientos", "acampada.tienda", 60, 100, 150),
                    EventReq("Preparar la fogata", RequirementType.Fisico, "Círculo de piedras → yesca → astillas → leña", "acampada.fogata", 50, 80, 120),
                    EventReq("Encender y apagar con seguridad", RequirementType.Fisico, "Encender; apagar con agua y remover hasta que no haya brasas", "acampada.apagar", 30, 50, 80),
                    Have("Equipo personal", "Llevar en la mochila: cantimplora, linterna, botiquín, brújula y mapa", 30, 60, 90,
                        (cantimplora, 1), (linterna, 1), (botiquin, 1), (brujula, 1), (mapa, 1)),
                });
            acampada.recipesOnComplete = mochilaR != null ? new[] { mochilaR } : new RecipeData[0];

            var arboles = Specialty("arboles", "Árboles", "Estudio de la naturaleza", Naturaleza, null,
                "Herbario consultable en el cuaderno de campo",
                new[]
                {
                    Craft("Bolsa de muestras", "2 fibras + 1 tela → bolsa en la mesa de trabajo", bolsaMuestras, 1, 30, 60, 90, fibra, tela),
                    EventReq("Recoger hojas", RequirementType.Recoleccion, "5 hojas de 5 árboles distintos", "arboles.hojas", 90, 150, 240),
                    EventReq("Identificar", RequirementType.Conocimiento, "Emparejar hoja, árbol y nombre en la mesa de estudio", "arboles.identificar", 40, 70, 110),
                    EventReq("Edad de un tronco", RequirementType.Conocimiento, "Contar los anillos de un tocón", "arboles.edad", 20, 40, 60),
                });
            arboles.recipesOnAccept = bolsaR != null ? new[] { bolsaR } : new RecipeData[0];

            foreach (var s in new[] { nudos, acampada, arboles }) EditorUtility.SetDirty(s);
            specialtyAssets = new[] { nudos, acampada, arboles };
            AssetDatabase.SaveAssets();
        }

        static SpecialtyData Specialty(string id, string name, string category, Color color, SpecialtyData prerequisite, string reward, Requirement[] requirements)
        {
            string path = $"{SpecialtiesDir}/Especialidad_{id}.asset";
            var s = AssetDatabase.LoadAssetAtPath<SpecialtyData>(path);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<SpecialtyData>();
                AssetDatabase.CreateAsset(s, path);
            }
            s.id = id;
            s.displayName = name;
            s.category = category;
            s.categoryColor = color;
            s.playerClass = "Amigo";
            s.prerequisite = prerequisite;
            s.rewardText = reward;
            s.requirements = requirements;
            s.recipesOnAccept = new RecipeData[0];
            s.recipesOnComplete = new RecipeData[0];
            return s;
        }

        static Requirement Craft(string title, string detail, ItemData item, int count, float g, float sv, float b, params ItemData[] startItems) => new()
        {
            title = title, type = RequirementType.Crafteo, detail = detail, gold = g, silver = sv, bronze = b,
            rule = CompletionRule.CraftItem, item = item, count = count, startItems = startItems, startOnCraftingStation = true,
        };

        static Requirement EventReq(string title, RequirementType type, string detail, string key, float g, float sv, float b) => new()
        {
            title = title, type = type, detail = detail, gold = g, silver = sv, bronze = b,
            rule = CompletionRule.Event, eventKey = key, startEventKey = key,
        };

        static Requirement Have(string title, string detail, float g, float sv, float b, params (ItemData item, int count)[] items)
        {
            var list = new ItemCount[items.Length];
            var starts = new ItemData[items.Length];
            for (int i = 0; i < items.Length; i++) { list[i] = new ItemCount { item = items[i].item, count = items[i].count }; starts[i] = items[i].item; }
            return new Requirement
            {
                title = title, type = RequirementType.Almacenamiento, detail = detail, gold = g, silver = sv, bronze = b,
                rule = CompletionRule.HaveItems, items = list, startItems = starts,
            };
        }

        /// <summary>SpecialtyManager, Tablero del Campamento en la plaza y su pantalla. No duplica lo que ya exista.</summary>
        static void AttachSpecialties()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (Object.FindAnyObjectByType<SpecialtyManager>() == null)
            {
                var go = new GameObject("Especialidades");
                Undo.RegisterCreatedObjectUndo(go, "Especialidades");
                go.AddComponent<SpecialtyManager>().Configure(specialtyAssets, player != null ? player.GetComponent<GridInventory>() : null);
            }

            if (Object.FindAnyObjectByType<SpecialtyBoard>() == null)
            {
                var at = GroundAt(3.5f, 6.8f);
                var board = new GameObject("Tablero del Campamento");
                Undo.RegisterCreatedObjectUndo(board, "Tablero del Campamento");
                board.transform.position = at;
                var toCenter = -at; toCenter.y = 0f;
                board.transform.rotation = Quaternion.LookRotation(-toCenter.normalized); // el frente (−z) mira a la plaza
                var wood = new Color(0.5f, 0.34f, 0.2f);
                var dark = new Color(0.38f, 0.25f, 0.15f);
                GameObject Part(string n, Vector3 local, Vector3 scale, string mat, Color c, PrimitiveType type = PrimitiveType.Cube)
                {
                    var p = Prim(type, n, board.transform, Vector3.zero, Vector3.one, mat, c, keepCollider: false);
                    p.transform.localPosition = local;
                    p.transform.localRotation = Quaternion.identity;
                    p.transform.localScale = scale;
                    return p;
                }
                Part("Poste", new Vector3(-1.05f, 1.15f, 0f), new Vector3(0.14f, 2.3f, 0.14f), "Madera", dark);
                Part("Poste", new Vector3(1.05f, 1.15f, 0f), new Vector3(0.14f, 2.3f, 0.14f), "Madera", dark);
                Part("Tablero", new Vector3(0f, 1.45f, 0f), new Vector3(2.1f, 1.3f, 0.08f), "MaderaPiso", wood);
                var roof = Part("Tejadillo", new Vector3(0f, 2.28f, -0.12f), new Vector3(2.5f, 0.07f, 0.55f), "Techo", new Color(0.62f, 0.3f, 0.22f));
                roof.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
                // Una hoja por especialidad, del color de su categoría.
                for (int i = 0; i < specialtyAssets.Length; i++)
                {
                    var c = Color.Lerp(specialtyAssets[i].categoryColor, Color.white, 0.55f);
                    Part("Hoja", new Vector3(-0.62f + i * 0.62f, 1.38f + (i % 2) * 0.06f, -0.05f), new Vector3(0.48f, 0.66f, 0.01f), "Hoja" + specialtyAssets[i].id, c);
                }
                var title = new GameObject("Titulo").AddComponent<TextMesh>();
                title.transform.SetParent(board.transform, false);
                title.transform.localPosition = new Vector3(0f, 1.98f, -0.06f);
                title.text = "Tablero del Campamento";
                title.characterSize = 0.045f;
                title.fontSize = 48;
                title.anchor = TextAnchor.MiddleCenter;
                title.alignment = TextAlignment.Center;
                title.color = new Color(1f, 0.92f, 0.7f);
                title.font = UiFactory.DefaultFont;
                title.GetComponent<MeshRenderer>().sharedMaterial = title.font.material;

                var box = board.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.2f, 0f);
                box.size = new Vector3(2.4f, 2.4f, 0.4f);
                board.AddComponent<SpecialtyBoard>();
                Reserve(at, 2f);
            }

            if (Object.FindAnyObjectByType<SpecialtyBoardUI>() == null)
            {
                var canvas = Canvas("Tablero", 12);
                canvas.AddComponent<SpecialtyBoardUI>();
                Undo.RegisterCreatedObjectUndo(canvas, "Pantalla del tablero");
            }
            Debug.Log("[SpecialtiesRush] Especialidades listas: Nudos, Acampada y Fogatas, Árboles + Tablero del Campamento.");
        }

        [MenuItem("Specialties Rush/Añadir especialidades a la escena abierta")]
        public static void AddSpecialtiesToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SpecialtiesRush] Sal de Play primero."); return; }
            rng = new System.Random(13);
            EnsureFolder(ItemsDir);
            EnsureFolder(MatDir);
            CreateItems();
            CreateRecipes();
            CreateSpecialties();
            Physics.SyncTransforms();
            AttachSpecialties();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
