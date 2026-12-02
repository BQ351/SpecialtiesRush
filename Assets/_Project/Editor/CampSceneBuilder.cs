using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpecialtiesRush.Interaction;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.Items;
using SpecialtiesRush.Player;
using SpecialtiesRush.UI;
using SpecialtiesRush.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Construye la escena "Campamento Los Pinos" de la beta con los packs low poly de la Asset Store
    /// (WoodsLifestyle, SimpleNaturePack, LowPoly_Foliage, Nicrom, BOXOPHOBIC).
    /// Si falta algún asset, usa primitivas en su lugar. Menú: Specialties Rush → Construir escena.
    /// Se puede volver a ejecutar; sobrescribe la escena (no la edites a mano mientras uses este constructor).
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string Root = "Assets/_Project";
        const string ItemsDir = Root + "/Data/Items";
        const string MatDir = Root + "/Materials";
        const string ScenePath = Root + "/Scenes/Campamento_S1.unity";

        const string Woods = "Assets/WoodsLifestyle/";
        const string Simple = "Assets/SimpleNaturePack/Prefabs/";
        const string Foliage = "Assets/LowPoly_Foliage/Models/";
        const string Nicrom = "Assets/Nicrom/Shaders/Wind/Prefabs/";
        const string Skybox = "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Materials/Skybox Cubemap Extended Day.mat";

        enum Col { None, Keep, Box, Trunk, Mesh }

        /// <summary>Las cabañas del pack son pequeñas para el jugador (1,8 m); x1,55 deja puertas de ~2,7 m.</summary>
        const float CabinScale = 1.55f;

        static System.Random rng;
        static readonly List<(Vector3 pos, float radius)> occupied = new();

        // Items
        static ItemData ramas, lena, yesca, piedra, fibra, cuerda, hacha;
        static ItemData pico, pala, azada, brujula, mapa, linterna, cerillos, cantimplora, botiquin, binoculares;
        static readonly List<GameObject> cabins = new();

        // Bibliotecas de modelos
        static List<GameObject> treesWoods, treesNicrom, treesSimple, sticks, rocks, bigRocks, bushes, grass, flowers, mushrooms;
        static GameObject logModel, stumpModel, tableModel, crateModel, signModel, cabinMain, cabinA, cabinB;
        static Material dryGrass;

        [MenuItem("Specialties Rush/Construir escena Campamento (S1)")]
        public static void Build()
        {
            rng = new System.Random(7);
            occupied.Clear();
            cabins.Clear();
            EnsureFolder(ItemsDir);
            EnsureFolder(MatDir);
            EnsureFolder(Root + "/Scenes");

            CreateItems();
            CreateRecipes();
            CreateSpecialties();
            LoadLibrary();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildTerrain();
            BuildEnvironment();
            BuildWater();
            BuildPillars();
            BuildClimb();
            BuildBridges();
            BuildCabins();
            BuildTools();
            BuildResources();
            BuildForest();
            BuildDecor();
            BuildGrass();
            var player = BuildPlayer(G(4f, -14f) + Vector3.up * 0.05f, -15f);
            BuildUI(player);
            AttachCrafting();
            AttachCamp();
            AttachSpecialties();
            AttachKnotTable();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[SpecialtiesRush] Escena creada: {ScenePath}");
        }

        // ---------- Items ----------

        static void CreateItems()
        {
            ramas = Item("ramas", "Ramas secas", "Ramas caídas del bosque. Nunca se cortan de árboles vivos.", new Color(0.55f, 0.38f, 0.22f), 1, 1, 10);
            lena = Item("lena", "Leña gruesa", "Trozos de tronco caído. Se necesita un hacha de mano.", new Color(0.42f, 0.27f, 0.15f), 1, 2, 3);
            yesca = Item("yesca", "Yesca", "Hierba seca y corteza fina para encender el fuego.", new Color(0.86f, 0.74f, 0.35f), 1, 1, 10);
            piedra = Item("piedra", "Piedra", "Piedras de río para el círculo de la fogata.", new Color(0.55f, 0.57f, 0.6f), 1, 1, 5);
            fibra = Item("fibra", "Fibra vegetal", "Fibra de arbusto. Tres fibras hacen una cuerda.", new Color(0.45f, 0.62f, 0.3f), 1, 1, 10);
            cuerda = Item("cuerda", "Cuerda", "Cuerda para nudos, tiendas y cruces.", new Color(0.8f, 0.68f, 0.45f), 1, 2, 3);
            hacha = Item("hacha", "Hacha de mano", "Herramienta para partir leña de troncos caídos.", new Color(0.7f, 0.25f, 0.2f), 1, 2, 1, tool: true);
            pico = Item("pico", "Pico", "Para romper roca y sacar piedras grandes.", new Color(0.5f, 0.52f, 0.58f), 1, 2, 1, tool: true);
            pala = Item("pala", "Pala", "Para cavar: hoyos de fogata, zanjas y plantar.", new Color(0.45f, 0.48f, 0.5f), 1, 2, 1, tool: true);
            azada = Item("azada", "Azada", "Para remover y preparar la tierra del huerto.", new Color(0.62f, 0.45f, 0.25f), 1, 2, 1, tool: true);
            brujula = Item("brujula", "Brújula", "Indica el norte. Imprescindible para orientarse.", new Color(0.85f, 0.7f, 0.3f), 1, 1, 1);
            mapa = Item("mapa", "Mapa del campamento", "Mapa de la meseta, el río y los senderos.", new Color(0.9f, 0.85f, 0.65f), 1, 1, 1);
            linterna = Item("linterna", "Linterna", "Luz para la noche y lugares oscuros.", new Color(0.3f, 0.35f, 0.4f), 1, 2, 1);
            cerillos = Item("cerillos", "Caja de cerillos", "Para encender la fogata (con cuidado).", new Color(0.8f, 0.3f, 0.25f), 1, 1, 3);
            cantimplora = Item("cantimplora", "Cantimplora", "Para llevar agua del río.", new Color(0.3f, 0.55f, 0.7f), 1, 2, 1);
            botiquin = Item("botiquin", "Botiquín", "Primeros auxilios: vendas, gasas y antiséptico.", new Color(0.85f, 0.25f, 0.25f), 2, 1, 1);
            binoculares = Item("binoculares", "Binoculares", "Para observar aves y el paisaje desde lejos.", new Color(0.25f, 0.28f, 0.3f), 1, 1, 1);
        }

        static ItemData Item(string id, string name, string desc, Color color, int w, int h, int stack, bool tool = false)
        {
            string path = $"{ItemsDir}/Item_{id}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, path);
            }
            item.id = id;
            item.displayName = name;
            item.description = desc;
            item.color = color;
            item.width = w;
            item.height = h;
            item.maxStack = stack;
            item.isTool = tool;
            EditorUtility.SetDirty(item);
            return item;
        }

        // ---------- Biblioteca de assets ----------

        static void LoadLibrary()
        {
            treesWoods = Folder(Woods + "Models/Vegetation/Trees");
            treesNicrom = Folder(Nicrom.TrimEnd('/'), "LPW_Tree");
            treesSimple = Folder(Simple.TrimEnd('/'), "Tree_");
            sticks = Folder(Woods + "Models/Vegetation/Sticks");
            sticks.AddRange(Folder(Simple.TrimEnd('/'), "Branch_"));
            rocks = Folder(Woods + "Models/Rocks", "Rock_0");
            rocks.AddRange(Folder(Simple.TrimEnd('/'), "Rock_"));
            bigRocks = new List<GameObject>(rocks); // (los RockBarrier tienen forma de anillo; no sirven como rocas sueltas)
            bushes = Folder(Simple.TrimEnd('/'), "Bush_");
            bushes.AddRange(Folder(Woods + "Models/Vegetation/Bushes"));
            // Un solo tipo de pasto: LPW_Grass_B1_40cm_01 de Low Poly Wind (se mece con el viento).
            grass = Folder(Nicrom.TrimEnd('/'), "LPW_Grass_B1_40cm_01");
            if (grass.Count == 0) grass = Folder(Foliage + "Grass", "Grass_");
            flowers = Folder(Foliage + "Flowers");
            flowers.AddRange(Folder(Woods + "Models/Vegetation/Flowers"));
            mushrooms = Folder(Foliage + "Mushrooms");

            logModel = Load(Woods + "Models/Logs_Wood/LogHeap_01_a.fbx");
            stumpModel = Load(Simple + "Stump_01.prefab");
            tableModel = Load(Woods + "Models/Props/Furniture/Table_02_a.fbx");
            crateModel = Load(Woods + "Models/Props/General/Box_01_a.fbx");
            signModel = Load(Woods + "Prefabs/Miscellaneous/SignPost_Custom_01.prefab");
            cabinMain = Load(Woods + "Prefabs/Cabins/Cabin_03.prefab");
            cabinA = Load(Woods + "Prefabs/Cabins/Cabin_01.prefab");
            cabinB = Load(Woods + "Prefabs/Cabins/Cabin_02.prefab");
            dryGrass = AssetDatabase.LoadAssetAtPath<Material>(Foliage + "Grass/Materials/Grass_Brown_01.mat");
        }

        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        static List<GameObject> Folder(string folder, string prefix = null)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new List<GameObject>();
            return AssetDatabase.FindAssets("t:GameObject", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetDirectoryName(p)!.Replace('\\', '/') == folder)
                .Where(p => prefix == null || Path.GetFileName(p).StartsWith(prefix))
                .Select(Load)
                .Where(g => g != null)
                .ToList();
        }

        static T Pick<T>(List<T> list) => list[rng.Next(list.Count)];

        // ---------- Entorno ----------

        static void BuildEnvironment()
        {
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            RenderSettings.sun = sun;

            var sky = AssetDatabase.LoadAssetAtPath<Material>(Skybox);
            RenderSettings.skybox = sky != null && sky.shader.isSupported
                ? sky
                : AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.6f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.7f, 0.79f, 0.84f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 160f;

            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 220f;

            // Mástil con bandera junto a la fogata, en la plaza.
            var flag = G(-3f, 4f);
            Prim(PrimitiveType.Cylinder, "Mástil", null, flag + new Vector3(0f, 3f, 0f), new Vector3(0.12f, 3f, 0.12f), "Metal", new Color(0.8f, 0.8f, 0.82f));
            Prim(PrimitiveType.Cube, "Bandera", null, flag + new Vector3(0.56f, 5.6f, 0f), new Vector3(1f, 0.6f, 0.02f), "Bandera", new Color(0.85f, 0.2f, 0.2f), keepCollider: false);
            Reserve(flag, 2f);

            // Fogata central (decorativa por ahora).
            var fire = Load(Woods + "Prefabs/Miscellaneous/CampFire_01.prefab");
            if (fire != null) Model(fire, null, G(1f, -1f), 0f, Col.Box, fitHeight: 0.7f).name = "Fogata central";
            Reserve(G(1f, -1f), 3f);

            // Carteles en el borde de la plaza, cada uno mirando hacia su zona.
            var signs = new GameObject("Estaciones").transform;
            Sign(signs, "Estación: Actividades recreativas", G(14f, -15f), new Color(0.95f, 0.6f, 0.2f));
            Sign(signs, "Estación: Estudio de la naturaleza", G(-19f, -8f), new Color(0.4f, 0.8f, 0.4f));
            Sign(signs, "Ciencia y salud\n(próximamente)", G(19.5f, -5f), new Color(0.8f, 0.8f, 0.8f));
            Sign(signs, "Artes y habilidades manuales\n(próximamente)", G(-10f, -18f), new Color(0.8f, 0.8f, 0.8f));
        }

        static void Sign(Transform parent, string label, Vector3 pos, Color textColor, Vector3? readFrom = null)
        {
            Reserve(pos, 1.5f);
            GameObject sign;
            float textY;
            if (signModel != null)
            {
                sign = Model(signModel, parent, pos, 0f, Col.Box, fitHeight: 2f);
                textY = 2.35f;
            }
            else
            {
                sign = new GameObject("Cartel");
                sign.transform.SetParent(parent);
                sign.transform.position = pos;
                Prim(PrimitiveType.Cube, "Poste", sign.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.12f, 1.6f, 0.12f), "Madera", new Color(0.5f, 0.35f, 0.2f), worldPos: false);
                textY = 1.9f;
            }
            sign.name = "Cartel " + label.Split('\n')[0];

            var text = new GameObject("Texto").AddComponent<TextMesh>();
            text.transform.SetParent(sign.transform, false);
            text.transform.localPosition = new Vector3(0f, textY, 0f);
            text.text = label.Replace(": ", ":\n");
            text.characterSize = 0.06f;
            text.fontSize = 48;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = textColor;
            text.font = UiFactory.DefaultFont;
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;

            // Legible desde readFrom (por defecto, la plaza central).
            var from = readFrom ?? Vector3.zero;
            var look = new Vector3(from.x - pos.x, 0f, from.z - pos.z);
            sign.transform.rotation = Quaternion.LookRotation(-look.normalized, Vector3.up);
        }

        // ---------- Cabañas, baúl y mesa ----------

        static void BuildCabins()
        {
            var camp = new GameObject("Campamento").transform;

            // Cabaña principal al fondo de la plaza: la puerta mira hacia -Z (la fogata).
            Vector3 cabinPos = G(0f, 13.5f);
            float frontZ;
            if (cabinMain != null)
            {
                var cabin = Model(cabinMain, camp, cabinPos, 180f, Col.Mesh, scale: CabinScale);
                cabin.name = "Cabaña principal";
                cabins.Add(cabin);
                frontZ = Bounds(cabin).min.z;
            }
            else
            {
                Prim(PrimitiveType.Cube, "Cabaña principal", camp, cabinPos + new Vector3(0f, 1.5f, 0f), new Vector3(8f, 3f, 5f), "Madera", new Color(0.55f, 0.38f, 0.24f));
                frontZ = cabinPos.z - 2.5f;
            }
            Reserve(cabinPos, 8f);

            // Cabañas de líderes a los lados, mirando a la fogata.
            var posA = G(-12.5f, 5f);
            var posB = G(12.5f, 5f);
            foreach (var (asset, pos, label) in new[] { (cabinA, posA, "Cabaña de líderes A"), (cabinB, posB, "Cabaña de líderes B") })
            {
                if (asset == null) continue;
                var c = Model(asset, camp, pos, Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg, Col.Mesh, scale: CabinScale);
                c.name = label;
                cabins.Add(c);
            }
            Reserve(posA, 7f);
            Reserve(posB, 7f);

            // Baúl junto a la puerta.
            var chestPos = G(-2.8f, frontZ - 0.9f);
            GameObject chest = crateModel != null
                ? Model(crateModel, camp, chestPos, 0f, Col.Box, fitHeight: 0.8f)
                : Prim(PrimitiveType.Cube, "Baúl", camp, chestPos + new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.8f), "Baúl", new Color(0.45f, 0.3f, 0.15f));
            chest.name = "Baúl";
            chest.AddComponent<GridInventory>().Configure("Baúl de la cabaña", 10, 6);
            chest.AddComponent<StorageChest>();
            Reserve(chestPos, 1.5f);

            // Mesa de trabajo (estación de crafteo). El hacha ya no está aquí: está clavada en el tocón del bosque.
            var tablePos = G(6f, -5f);
            if (tableModel != null) Model(tableModel, camp, tablePos, 15f, Col.Box).name = "Mesa de trabajo";
            else Prim(PrimitiveType.Cube, "Mesa de trabajo", camp, tablePos + new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.9f), "Madera", new Color(0.55f, 0.38f, 0.24f));
            Reserve(tablePos, 2f);

            // Rollo de cuerda al otro lado de la puerta (modelo de Pandazole).
            var ropeAt = G(2.8f, frontZ - 0.9f);
            var ropeModel = Load(Pandazole + "Rope.prefab");
            if (ropeModel != null) Pickup(camp, "Rollo de cuerda", ropeModel, ropeAt, 20f, Vector3.zero, 0.75f, cuerda, 1, 2, 60f);
            else
            {
                var rope = Node(camp, "Rollo de cuerda", ropeAt, new Vector3(0.7f, 0.4f, 0.7f));
                Prim(PrimitiveType.Cylinder, "Rollo", rope.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.6f, 0.1f, 0.6f), "Cuerda", new Color(0.8f, 0.68f, 0.45f), worldPos: false, keepCollider: false);
                rope.AddComponent<ResourceNode>().Configure(cuerda, 1, 2, 60f, null, "Tomar");
            }
            Reserve(ropeAt, 1.2f);
        }

        // ---------- Recursos ----------

        /// <summary>Plaza, rampas, terraza y cascada: sin árboles ni recursos encima.</summary>
        static bool Clear(Vector3 p)
        {
            if (new Vector2(p.x, p.z).magnitude < 27f) return false;
            if (p.x > 10f && p.x < 30f && p.z < -28f && p.z > -68f) return false; // camino al valle
            if (p.x > -9f && p.x < 33f && p.z > 21f && p.z < 45f && p.y < MesaH + 4f) return false; // terraza
            if (Mathf.Abs(p.x - WaterfallX) < 9f && p.z < -30f && p.z > -56f) return false; // cascada y poza
            return true;
        }

        static bool LeftHill(Vector3 p) => p.x < -40f && p.y > 11f;
        static bool Lowland(Vector3 p) => p.z < -38f && p.y < 3f;
        static bool Meadow(Vector3 p) => p.y > 9f && p.y < 12f && !LeftHill(p) && p.x > -24f;

        static Vector3? ForestSpot(float radius)
        {
            return rng.Next(2) == 0
                ? Scatter(-64f, -40f, -26f, 42f, radius, p => LeftHill(p) && Clear(p))
                : Scatter(-75f, 5f, -78f, -40f, radius, p => Lowland(p) && Clear(p));
        }

        static Vector3? MeadowSpot(float radius)
        {
            return rng.Next(3) > 0
                ? Scatter(-24f, 41f, -34f, 22f, radius, p => Meadow(p) && Clear(p))
                : Scatter(0f, 64f, -78f, -40f, radius, p => Lowland(p) && Clear(p));
        }

        static void BuildResources()
        {
            var parent = new GameObject("Recursos").transform;

            for (int i = 0; i < 12; i++) // Ramas caídas en el bosque
            {
                if (ForestSpot(2.5f) is not Vector3 at) continue;
                var node = Node(parent, "Ramas secas", at, new Vector3(1.2f, 0.35f, 1.2f));
                for (int k = 0; k < 3; k++)
                {
                    var p = G(at.x + Range(-0.35f, 0.35f), at.z + Range(-0.35f, 0.35f));
                    if (sticks.Count > 0) Model(Pick(sticks), node.transform, p, Range(0f, 360f), Col.None, scale: Range(1.4f, 1.9f));
                    else Prim(PrimitiveType.Cylinder, "Rama", node.transform, p + Vector3.up * 0.07f, new Vector3(0.07f, 0.5f, 0.07f), "Corteza", new Color(0.4f, 0.28f, 0.18f), keepCollider: false)
                        .transform.rotation = Quaternion.Euler(90f, Range(0f, 180f), 0f);
                }
                FitCollider(node);
                node.AddComponent<ResourceNode>().Configure(ramas, 2, 4, 90f);
            }

            for (int i = 0; i < 4; i++) // Troncos caídos (requieren hacha)
            {
                if (ForestSpot(4f) is not Vector3 at) continue;
                var node = Node(parent, "Tronco caído", at, new Vector3(1.6f, 0.8f, 1.6f));
                if (logModel != null) Model(logModel, node.transform, at, 0f, Col.None, fitHeight: 0.8f);
                else Prim(PrimitiveType.Cylinder, "Tronco", node.transform, at + Vector3.up * 0.45f, new Vector3(0.9f, 1.6f, 0.9f), "Corteza", new Color(0.4f, 0.28f, 0.18f), keepCollider: false)
                    .transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                if (stumpModel != null) Model(stumpModel, node.transform, G(at.x + 0.9f, at.z + 1.9f), Range(0f, 360f), Col.None, fitHeight: 0.6f);
                FitCollider(node);
                node.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
                node.AddComponent<ResourceNode>().Configure(lena, 1, 3, 120f, hacha, "Partir");
            }

            for (int i = 0; i < 9; i++) // Arbustos de fibra en la pradera
            {
                if (MeadowSpot(3f) is not Vector3 at) continue;
                var node = Node(parent, "Arbusto de fibra", at, new Vector3(1.3f, 1f, 1.3f));
                if (bushes.Count > 0) Model(Pick(bushes), node.transform, at, Range(0f, 360f), Col.None, fitHeight: Range(0.9f, 1.15f));
                else Prim(PrimitiveType.Sphere, "Arbusto", node.transform, at + Vector3.up * 0.5f, new Vector3(1.4f, 1f, 1.4f), "Arbusto", new Color(0.35f, 0.55f, 0.25f), keepCollider: false);
                FitCollider(node);
                node.AddComponent<ResourceNode>().Configure(fibra, 2, 4, 90f);
            }

            for (int i = 0; i < 7; i++) // Yesca: hierba seca
            {
                if (MeadowSpot(2.5f) is not Vector3 at) continue;
                var node = Node(parent, "Hierba seca", at, new Vector3(0.9f, 0.5f, 0.9f));
                if (grass.Count > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var p = G(at.x + Range(-0.25f, 0.25f), at.z + Range(-0.25f, 0.25f));
                        var tuft = Model(Pick(grass), node.transform, p, Range(0f, 360f), Col.None, fitHeight: Range(0.4f, 0.55f));
                        if (dryGrass != null)
                            foreach (var r in tuft.GetComponentsInChildren<Renderer>())
                                r.sharedMaterials = Enumerable.Repeat(dryGrass, r.sharedMaterials.Length).ToArray();
                    }
                }
                else Prim(PrimitiveType.Sphere, "Hierba", node.transform, at + Vector3.up * 0.12f, new Vector3(0.9f, 0.25f, 0.9f), "Yesca", new Color(0.86f, 0.74f, 0.35f), keepCollider: false);
                FitCollider(node);
                node.AddComponent<ResourceNode>().Configure(yesca, 2, 4, 90f);
            }

            int placed = 0;
            for (int tries = 0; tries < 200 && placed < 9; tries++) // Piedras en la orilla del río, el estanque y la poza
            {
                if (BankSpot(Range(3.8f, 4.8f)) is not Vector3 at || !Free(at, 2f)) continue;
                Reserve(at, 2f);
                placed++;
                var node = Node(parent, "Piedras", at, new Vector3(1f, 0.5f, 1f));
                for (int k = 0; k < 2; k++)
                {
                    var p = G(at.x + Range(-0.3f, 0.3f), at.z + Range(-0.3f, 0.3f));
                    if (rocks.Count > 0) Model(Pick(rocks), node.transform, p, Range(0f, 360f), Col.None, fitHeight: k == 0 ? 0.4f : 0.25f);
                    else Prim(PrimitiveType.Sphere, "Piedra", node.transform, p + Vector3.up * 0.18f, new Vector3(0.7f, 0.4f, 0.55f), "Piedra", new Color(0.55f, 0.57f, 0.6f), keepCollider: false);
                }
                FitCollider(node);
                node.AddComponent<ResourceNode>().Configure(piedra, 1, 3, 90f);
            }

            // Rocas grandes: solo se pueden picar con el pico (las piedras pequeñas de la orilla se recogen a mano).
            // Dan más piedra por golpe, pero tardan más en reaparecer.
            placed = 0;
            for (int tries = 0; tries < 300 && placed < 7; tries++)
            {
                Vector3? spot;
                if (tries % 2 == 0)
                {
                    spot = BankSpot(Range(5.5f, 7f)); // orillas del río y la poza
                    if (spot is Vector3 b && Free(b, 2.5f)) Reserve(b, 2.5f); else spot = null;
                }
                else spot = Scatter(-50f, 12f, -62f, -38f, 2.5f, p => Lowland(p) && Clear(p), 0.9f); // valle (Scatter ya reserva)
                if (spot is not Vector3 at) continue;
                placed++;
                var node = Node(parent, "Roca grande", at, new Vector3(1.4f, 1.1f, 1.4f));
                if (bigRocks.Count > 0) Model(Pick(bigRocks), node.transform, at - Vector3.up * 0.1f, Range(0f, 360f), Col.None, fitHeight: Range(1f, 1.4f));
                else Prim(PrimitiveType.Sphere, "Roca", node.transform, at + Vector3.up * 0.5f, new Vector3(1.6f, 1.1f, 1.4f), "Piedra", new Color(0.55f, 0.57f, 0.6f), keepCollider: false);
                FitCollider(node);
                node.AddComponent<ResourceNode>().Configure(piedra, 2, 6, 180f, pico, "Picar");
            }
        }

        /// <summary>Punto en la orilla (río, estanque o poza) a la distancia dada del agua, sobre suelo casi plano.</summary>
        static Vector3? BankSpot(float offset)
        {
            Vector2 p;
            int kind = rng.Next(5);
            if (kind < 3)
            {
                int i = rng.Next(8, river.Count);
                if (river[i].y < WaterfallTopZ + 2f) return null;
                var d = RiverDir(i);
                p = river[i] + new Vector2(d.y, -d.x) * (rng.Next(2) == 0 ? offset : -offset);
            }
            else
            {
                var c = kind == 3 ? PondC : PoolC;
                float a = Range(0f, Mathf.PI * 2f);
                p = c + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ((kind == 3 ? 6f : 3.5f) + offset);
            }
            if (!GroundHit(p.x, p.y, out var hit) || hit.normal.y < 0.85f) return null;
            // Nunca bajo el agua (se verían a través de la superficie).
            if (hit.point.y < (kind == 4 ? PoolWater : RiverWater) + 0.15f) return null;
            if (RiverDist(p.x, p.y) < 3.5f) return null;
            return hit.point;
        }

        static GameObject Node(Transform parent, string name, Vector3 pos, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = colliderSize;
            box.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
            return go;
        }

        /// <summary>Ajusta el BoxCollider del nodo al tamaño real de sus modelos (mínimo 0.8 m para apuntar fácil).</summary>
        static void FitCollider(GameObject node)
        {
            var box = node.GetComponent<BoxCollider>();
            var b = Bounds(node);
            if (box == null || b.size == Vector3.zero) return;
            var size = new Vector3(Mathf.Max(b.size.x, 0.8f), Mathf.Max(b.size.y, 0.4f), Mathf.Max(b.size.z, 0.8f));
            box.size = size;
            box.center = node.transform.InverseTransformPoint(new Vector3(b.center.x, node.transform.position.y + size.y * 0.5f, b.center.z));
        }

        // ---------- Bosque y decoración ----------

        static void BuildForest()
        {
            var forest = new GameObject("Bosque").transform;

            // Bosque de la estación de Naturaleza: colina izquierda y valle.
            for (int i = 0; i < 70; i++)
                if (ForestSpot(3.5f) is Vector3 p) Tree(forest, p);
            // Colinas del fondo y del borde del mapa.
            for (int i = 0; i < 90; i++)
            {
                Vector3? p = rng.Next(3) switch
                {
                    0 => Scatter(-88f, -20f, 38f, 88f, 3.5f, Clear, 0.8f),
                    1 => Scatter(-88f, 88f, -88f, -60f, 3.5f, Clear, 0.8f),
                    _ => Scatter(-88f, -60f, -60f, 40f, 3.5f, Clear, 0.8f),
                };
                if (p.HasValue) Tree(forest, p.Value);
            }
            // Unos pocos árboles en lo alto del acantilado (lejos del mirador).
            for (int i = 0; i < 25; i++)
                if (Scatter(-20f, 88f, -8f, 88f, 4f, q => q.y > 25f && Clear(q) && Vector2.Distance(new Vector2(q.x, q.z), new Vector2(3f, 52f)) > 8f, 0.85f) is Vector3 p)
                    Tree(forest, p);
        }

        static void Tree(Transform parent, Vector3 pos)
        {
            // Solo árboles y pinos de Low Poly Wind (Nicrom), que además se mecen con el viento.
            if (treesNicrom.Count > 0)
                Model(Pick(treesNicrom), parent, pos, Range(0f, 360f), Col.Keep, scale: Range(0.85f, 1.2f));
            else
            {
                var t = new GameObject("Árbol");
                t.transform.SetParent(parent);
                t.transform.position = pos;
                Prim(PrimitiveType.Cylinder, "Tronco", t.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.35f, 1.5f, 0.35f), "Corteza", new Color(0.4f, 0.28f, 0.18f), worldPos: false);
                Prim(PrimitiveType.Sphere, "Copa", t.transform, new Vector3(0f, 3.8f, 0f), new Vector3(2.6f, 3f, 2.6f), "Follaje", new Color(0.22f, 0.45f, 0.22f), worldPos: false, keepCollider: false);
            }
        }

        /// <summary>Punto sobre pasto (no plaza, no roca, no agua) para decoración pequeña.</summary>
        static bool GrassSpot(Vector3 p)
        {
            if (!GroundHit(p.x, p.z, out var hit) || hit.normal.y < 0.8f || !OnIsland(p.x, p.z, 1f) || IsWet(p.x, p.z, 4f)
                || new Vector2(p.x, p.z).magnitude < 21f) return false;
            // Nada encima: ni tablones, ni escaleras, ni cabañas, ni troncos (el pasto atravesaría la madera).
            if (Physics.Raycast(hit.point + Vector3.up * 0.05f, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore)) return false;
            // Tampoco pegado a nada apoyado en el suelo (huerto, montículos, rocas, tocones...).
            foreach (var c in Physics.OverlapSphere(hit.point + Vector3.up * 0.25f, 0.22f, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is MeshCollider mc && terrainCols.Contains(mc))) return false;
            return true;
        }

        const string GrassRoot = "Pasto";

        /// <summary>
        /// Pasto en matas (3–6 briznas juntas) sobre todo el suelo verde. Va en su propio objeto "Pasto",
        /// así se puede regenerar sin tocar el resto de la escena.
        /// </summary>
        static void BuildGrass(int clumps = 2200)
        {
            if (grass.Count == 0) return;
            Physics.SyncTransforms();
            var root = new GameObject(GrassRoot).transform;
            int tufts = 0;
            for (int i = 0; i < clumps; i++)
            {
                var c = RandomIn(-86f, 86f, -86f, 86f);
                if (!GrassSpot(c)) continue;
                int n = rng.Next(4, 9);
                for (int k = 0; k < n; k++)
                {
                    var p = k == 0 ? c : G(c.x + Range(-0.8f, 0.8f), c.z + Range(-0.8f, 0.8f));
                    if (k > 0 && !GrassSpot(p)) continue;
                    var tuft = Model(Pick(grass), root, p - Vector3.up * 0.03f, Range(0f, 360f), Col.None, scale: Range(0.9f, 1.5f));
                    foreach (var t in tuft.GetComponentsInChildren<Transform>()) // sin static batching: rompería el viento del shader
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    // Se deja de dibujar cuando ocupa menos del 1,2 % de la pantalla (~30–40 m): miles de briznas lejanas
                    // costaban miles de llamadas de dibujo sin que se notaran.
                    var lod = tuft.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(0.012f, tuft.GetComponentsInChildren<Renderer>()) });
                    lod.RecalculateBounds();
                    tufts++;
                }
            }
            Debug.Log($"[SpecialtiesRush] Pasto: {tufts} briznas en {clumps} intentos de mata.");
        }

        /// <summary>
        /// Rehace solo el pasto de la escena abierta (respeta todo lo demás, incluidos los cambios hechos a mano).
        /// </summary>
        [MenuItem("Specialties Rush/Regenerar solo el pasto (escena abierta)")]
        public static void RegenerateGrass()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SpecialtiesRush] Sal de Play antes de regenerar el pasto."); return; }
            var soil = GameObject.Find("Suelo");
            if (soil == null) { Debug.LogError("[SpecialtiesRush] No encuentro el objeto 'Suelo' en la escena abierta."); return; }
            terrainCols.Clear();
            terrainCols.AddRange(soil.GetComponentsInChildren<MeshCollider>());
            BuildRiverPath();
            rng = new System.Random(System.Environment.TickCount);
            LoadLibrary();

            var old = GameObject.Find(GrassRoot);
            if (old != null) Undo.DestroyObjectImmediate(old);
            // Pasto de versiones anteriores, que estaba mezclado con la decoración.
            var decor = GameObject.Find("Decoración");
            if (decor != null)
                for (int i = decor.transform.childCount - 1; i >= 0; i--)
                {
                    var t = decor.transform.GetChild(i);
                    if (t.name.StartsWith("Grass_") || t.name.StartsWith("LPW_Grass")) Undo.DestroyObjectImmediate(t.gameObject);
                }

            BuildGrass();
            var root = GameObject.Find(GrassRoot);
            if (root != null) Undo.RegisterCreatedObjectUndo(root, "Regenerar pasto");
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        static void BuildDecor()
        {
            var decor = new GameObject("Decoración").transform;


            if (flowers.Count > 0)
                for (int i = 0; i < 160; i++)
                {
                    var p = RandomIn(-30f, 60f, -80f, 30f);
                    if (GrassSpot(p) && Clear(p)) Model(Pick(flowers), decor, p, Range(0f, 360f), Col.None, fitHeight: Range(0.12f, 0.25f));
                }

            if (mushrooms.Count > 0)
                for (int i = 0; i < 60; i++)
                {
                    var p = RandomIn(-75f, 5f, -78f, 42f);
                    if (GrassSpot(p) && (LeftHill(p) || Lowland(p))) Model(Pick(mushrooms), decor, p, Range(0f, 360f), Col.None, fitHeight: Range(0.12f, 0.3f));
                }

            // Rocas grandes a lo largo del río y al pie de los acantilados.
            if (bigRocks.Count > 0)
            {
                for (int i = 0; i < 26; i++)
                    if (BankSpot(Range(3.4f, 4.4f)) is Vector3 p && Free(p, 1.2f))
                        Model(Pick(bigRocks), decor, p - Vector3.up * 0.15f, Range(0f, 360f), Col.Box, fitHeight: Range(0.5f, 1.1f));
                for (int i = 0; i < 40; i++)
                {
                    var p = RandomIn(-86f, 86f, -86f, 86f);
                    if (!GroundHit(p.x, p.z, out var hit) || hit.normal.y > 0.75f || hit.normal.y < 0.3f || IsWet(p.x, p.z)) continue;
                    var foot = G(p.x + hit.normal.x * 2.5f, p.z + hit.normal.z * 2.5f);
                    if (Mathf.Abs(foot.y - p.y) > 6f || !Free(foot, 1.5f) || !Clear(foot) || !OnIsland(foot.x, foot.z)) continue;
                    Model(Pick(bigRocks), decor, foot - Vector3.up * 0.3f, Range(0f, 360f), Col.Box, fitHeight: Range(1.2f, 2.4f));
                }
            }
        }

        // ---------- Jugador y UI ----------

        static GameObject BuildPlayer(Vector3 pos, float yaw)
        {
            var player = new GameObject("Jugador");
            player.tag = "Player";
            player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;

            var camGo = new GameObject("Cámara");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 250f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            player.AddComponent<GridInventory>().Configure("Mochila", 6, 4);
            var controller = player.AddComponent<PlayerController>();
            var so = new SerializedObject(controller);
            so.FindProperty("cameraPivot").objectReferenceValue = camGo.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            player.AddComponent<Interactor>();
            player.AddComponent<FallRespawn>();
            return player;
        }

        static void BuildUI(GameObject player)
        {
            var hud = Canvas("HUD", 0);
            hud.AddComponent<Hud>();
            var inv = Canvas("Inventario", 10);
            inv.AddComponent<InventoryUI>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        static GameObject Canvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        // ---------- Colocación de modelos ----------

        /// <summary>
        /// Instancia un modelo dentro de un contenedor cuyo origen es el punto del suelo: el modelo queda
        /// centrado en XZ y apoyado en el suelo aunque su pivote esté desplazado. Los colliders se crean
        /// en el contenedor (en metros reales). fitHeight &gt; 0 escala el modelo a esa altura.
        /// </summary>
        static GameObject Model(GameObject asset, Transform parent, Vector3 groundPos, float yaw, Col col,
            float scale = 1f, float fitHeight = 0f, Vector3? scaleV = null)
        {
            var wrap = new GameObject(asset.name);
            wrap.transform.SetParent(parent, false);
            wrap.transform.SetPositionAndRotation(groundPos, Quaternion.identity);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrap.transform);
            inst.transform.localPosition = Vector3.zero;
            // Conservar la rotación propia del modelo (muchos FBX vienen exportados con Z hacia arriba).
            inst.transform.localRotation = asset.transform.localRotation;
            var baseScale = asset.transform.localScale;

            if (fitHeight > 0f)
            {
                inst.transform.localScale = baseScale;
                float h = Bounds(inst).size.y;
                scale = h > 0.001f ? fitHeight / h : 1f;
            }
            inst.transform.localScale = scaleV.HasValue ? Vector3.Scale(baseScale, scaleV.Value) : baseScale * scale;

            var b = Bounds(inst);
            inst.transform.position += new Vector3(groundPos.x - b.center.x, groundPos.y - b.min.y, groundPos.z - b.center.z);
            b = Bounds(inst);

            if (col != Col.Keep)
                foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            switch (col)
            {
                case Col.Keep when inst.GetComponentInChildren<Collider>() == null:
                case Col.Box:
                    var box = wrap.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, b.size.y * 0.5f, 0f);
                    box.size = b.size;
                    break;
                case Col.Trunk:
                    var cap = wrap.AddComponent<CapsuleCollider>();
                    cap.radius = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.1f, 0.2f, 0.6f);
                    cap.height = Mathf.Min(b.size.y, 5f);
                    cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
                    break;
                case Col.Mesh:
                    foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                        if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    break;
            }

            wrap.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return wrap;
        }

        static Bounds Bounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        static void Reserve(Vector3 pos, float radius)
        {
            if (radius > 0f) occupied.Add((pos, radius));
        }

        static bool Free(Vector3 p, float radius)
        {
            foreach (var (pos, r) in occupied)
            {
                float dx = p.x - pos.x, dz = p.z - pos.z;
                if (dx * dx + dz * dz < (r + radius) * (r + radius)) return false;
            }
            return true;
        }

        /// <summary>
        /// Punto aleatorio del rectángulo sobre suelo caminable (sin agua ni pendiente fuerte), libre de lo ya
        /// reservado y que cumpla el filtro opcional. Devuelve null si no encuentra sitio.
        /// </summary>
        static Vector3? Scatter(float x0, float x1, float z0, float z1, float radius, System.Func<Vector3, bool> ok = null, float minNormalY = 0.9f)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                var p = RandomIn(x0, x1, z0, z1);
                if (!Walkable(p, minNormalY) || !Free(p, radius) || (ok != null && !ok(p))) continue;
                Reserve(p, radius);
                return p;
            }
            return null;
        }

        // ---------- Primitivas (respaldo) ----------

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string matName, Color color,
            bool worldPos = true, bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, true);
            if (worldPos) go.transform.position = pos;
            else go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            Paint(go, matName, color);
            return go;
        }

        static void Paint(GameObject go, string matName, Color color) => go.GetComponent<Renderer>().sharedMaterial = Mat(matName, color);

        static Material Mat(string matName, Color color, float smoothness = 0.1f)
        {
            string safe = string.Concat(matName.Split(Path.GetInvalidFileNameChars()));
            string path = $"{MatDir}/M_{safe}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Vector3 RandomIn(float x0, float x1, float z0, float z1) => G(Range(x0, x1), Range(z0, z1));

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
