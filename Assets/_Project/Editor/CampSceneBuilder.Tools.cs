using System.Collections.Generic;
using SpecialtiesRush.Items;
using SpecialtiesRush.World;
using UnityEditor;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Herramientas clavadas en su material (hacha → tocón, pico → roca, pala y azada → tierra del huerto)
    /// y mesas dentro de las cabañas con el equipo del campamento (brújula, mapa, linterna...).
    /// Cada objeto que se recoge es un nodo aparte: al tomarlo desaparece solo la herramienta, no el tocón ni la roca.
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string Pandazole = "Assets/Pandazole_Ultimate_Pack/Pandazole Survival Crafting Pack/Prefabs/";
        const string NasTools = "Assets/WeaponsAndPropsAssetPack_NAS/Prefabs/Tools/";

        static void BuildTools()
        {
            var parent = new GameObject("Herramientas").transform;
            Physics.SyncTransforms();

            // --- Hacha clavada en un tocón, en el borde del bosque de la colina izquierda (zona de leña). ---
            var stumpAt = Scatter(-50f, -42f, 6f, 26f, 3.5f, p => LeftHill(p) && Clear(p), 0.92f) ?? G(-46f, 16f);
            var stump = Model(stumpModel != null ? stumpModel : logModel, parent, stumpAt, Range(0f, 360f), Col.Mesh, fitHeight: 0.6f);
            stump.name = "Tocón de leñador";
            var woodPile = Load(Woods + "Models/Logs_Wood/FireWood_01.fbx");
            if (woodPile != null)
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.1f + Range(-0.3f, 0.3f);
                    Model(woodPile, parent, G(stumpAt.x + Mathf.Cos(a) * 1.1f, stumpAt.z + Mathf.Sin(a) * 1.1f), Range(0f, 360f), Col.None, fitHeight: 0.22f).name = "Leña partida";
                }
            StuckTool(parent, "Hacha de mano", NasTools + "SingleHeadedMetalAxe.prefab", SurfaceOf(stump, stumpAt), PlazaCenter, -125f, 0.62f, 0.07f, hacha);

            // --- Pico clavado en una roca grande junto a la poza de la cascada (zona de piedras). ---
            var rockAt = G(PoolC.x + 13f, PoolC.y - 1.5f); // fuera del anillo de rocas de la poza, a la vista desde el camino
            var rockAsset = bigRocks.Count > 0 ? bigRocks[0] : null;
            foreach (var r in bigRocks) if (r.name.StartsWith("Rock_01")) { rockAsset = r; break; }
            if (rockAsset != null)
            {
                var rock = Model(rockAsset, parent, rockAt - Vector3.up * 0.2f, Range(0f, 360f), Col.Mesh, fitHeight: 1f);
                rock.name = "Roca del pico";
                StuckTool(parent, "Pico", NasTools + "MetalPickaxe.prefab", SurfaceOf(rock, rockAt), ValleyEntrance, -120f, 1.05f, 0.1f, pico);
            }
            Reserve(rockAt, 3.5f);

            // --- Huerto en la pradera: la azada clavada en un surco y la pala en un montículo de tierra. ---
            BuildGarden(parent, G(9f, 31f), new Vector3(24f, MesaH, 25.5f)); // terraza, entrada hacia la rampa

            // --- Mesas dentro de las cabañas con el equipo del campamento. ---
            var kit = new (ItemData item, string model, float size, Vector3 euler)[][]
            {
                new[] { (mapa, "Map_01", 0.55f, Vector3.zero), (brujula, "Compass", 0.22f, Vector3.zero), (cantimplora, "WaterBottle_01", 0.3f, Vector3.zero) },
                new[] { (linterna, "Flashlight_01", 0.32f, Vector3.zero), (cerillos, "Matches", 0.16f, Vector3.zero) },
                new[] { (botiquin, "MidKit_01", 0.36f, Vector3.zero), (binoculares, "Binoculars", 0.22f, Vector3.zero) },
            };
            for (int i = 0; i < cabins.Count && i < kit.Length; i++) CabinTable(cabins[i], kit[i]);
        }

        /// <summary>Punto de la superficie superior de un modelo (rayo hacia abajo sobre sus colliders), cerca de su centro.</summary>
        static Vector3 SurfaceOf(GameObject go, Vector3 near)
        {
            Physics.SyncTransforms();
            var b = Bounds(go);
            var origin = new Vector3(b.center.x, b.max.y + 1f, b.center.z);
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, b.size.y + 2f))
                if (hit.collider.transform.IsChildOf(go.transform)) return hit.point;
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }

        static readonly Vector3 PlazaCenter = Vector3.zero;
        static readonly Vector3 ValleyEntrance = new(20f, 0f, -62f); // pie del camino que baja de la meseta al valle

        /// <summary>
        /// Clava una herramienta: la inclina tilt grados, la escala a length metros y mete su punta más baja
        /// (la hoja o la punta del pico) embed metros dentro de la superficie. El mango se inclina hacia
        /// handleToward, el lado por el que llega el jugador, para que se vea y se alcance fácil.
        /// Convención de tilt (giro sobre el eje z del modelo, con la cabeza arriba en y):
        ///  · hacha / pico (cabeza arriba): entre −90° y −180° → la hoja apunta abajo y el mango sube hacia −x.
        ///  · pala / azada (hoja abajo): positivo pequeño → el mango se inclina hacia −x.
        /// Luego se gira en y para que ese −x mire hacia handleToward. Se recoge con [E] y no reaparece.
        /// </summary>
        static GameObject StuckTool(Transform parent, string name, string assetPath, Vector3 surface, Vector3 handleToward, float tilt, float length, float embed, ItemData item)
        {
            var toward = handleToward - surface;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = Vector3.forward;
            toward.Normalize();
            float yaw = Mathf.Atan2(toward.z, -toward.x) * Mathf.Rad2Deg; // lleva el −x local hacia "toward"
            var asset = Load(assetPath);
            if (asset == null || item == null) return null;
            var node = new GameObject(name);
            node.transform.SetParent(parent);
            node.transform.position = surface;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, node.transform);
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            inst.transform.localScale = Vector3.one;
            float size = Mathf.Max(Bounds(inst).size.x, Bounds(inst).size.y, Bounds(inst).size.z);
            inst.transform.localScale = Vector3.one * (length / Mathf.Max(size, 0.01f));
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, tilt);

            // Llevar el vértice más bajo (la hoja / la punta) al punto de la superficie, hundido embed metros.
            var lowest = LowestPoint(inst);
            inst.transform.position += surface - Vector3.up * embed - lowest;

            var b = Bounds(inst);
            var box = node.AddComponent<BoxCollider>();
            box.center = node.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(Mathf.Max(b.size.x, 0.3f), Mathf.Max(b.size.y, 0.3f), Mathf.Max(b.size.z, 0.3f));
            node.AddComponent<ResourceNode>().Configure(item, 1, 1, 0f, null, "Tomar");
            return node;
        }

        static Vector3 LowestPoint(GameObject go)
        {
            var best = new Vector3(0f, float.MaxValue, 0f);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = mf.transform.TransformPoint(v);
                    if (w.y < best.y) best = w;
                }
            }
            return best.y < float.MaxValue ? best : go.transform.position;
        }

        /// <summary>Objeto para recoger con modelo propio, apoyado en pos (suelo o tablero de una mesa).</summary>
        static GameObject Pickup(Transform parent, string name, GameObject asset, Vector3 pos, float yaw, Vector3 euler, float size, ItemData item,
            int perGather = 1, int total = 1, float respawn = 0f)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent);
            node.transform.position = pos;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, node.transform);
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            inst.transform.localScale = Vector3.one;
            var b0 = Bounds(inst);
            float max = Mathf.Max(b0.size.x, b0.size.y, b0.size.z);
            inst.transform.localScale = Vector3.one * (size / Mathf.Max(max, 0.001f));
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(euler);
            var b = Bounds(inst);
            inst.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y + 0.005f, pos.z - b.center.z);
            b = Bounds(inst);
            var box = node.AddComponent<BoxCollider>();
            box.center = node.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(Mathf.Max(b.size.x, 0.25f), Mathf.Max(b.size.y, 0.15f), Mathf.Max(b.size.z, 0.25f));
            node.AddComponent<ResourceNode>().Configure(item, perGather, total, respawn, null, "Tomar");
            return node;
        }

        /// <summary>Mesa contra la pared del fondo de la cabaña, con el equipo repartido encima.</summary>
        static void CabinTable(GameObject cabin, (ItemData item, string model, float size, Vector3 euler)[] items)
        {
            // Límites en el espacio propio de la cabaña (la caja en el mundo crece al girarla y metía la mesa en la pared).
            var wrap = cabin.transform;
            var lb = new Bounds();
            bool first = true;
            foreach (var mf in cabin.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    var local = wrap.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (first) { lb = new Bounds(local, Vector3.zero); first = false; }
                    else lb.Encapsulate(local);
                }
            }
            var back = -wrap.forward; // la puerta mira hacia forward
            var right = wrap.right;
            var spot = wrap.TransformPoint(new Vector3(lb.center.x, 0f, lb.min.z + 1.5f)); // contra la pared del fondo

            // Altura del piso de la cabaña (rayo desde dentro, por debajo del techo).
            Physics.SyncTransforms();
            float floorY = GroundY(spot.x, spot.z);
            foreach (var hit in Physics.RaycastAll(new Vector3(spot.x, floorY + 2f, spot.z), Vector3.down, 3f))
                if (hit.collider.transform.IsChildOf(cabin.transform)) { floorY = Mathf.Max(floorY, hit.point.y); }
            spot.y = floorY;

            var tableAsset = Load(Woods + "Models/Props/Furniture/Table_01_a.fbx") ?? tableModel;
            if (tableAsset == null) return;
            float yaw = wrap.eulerAngles.y; // el largo de la mesa (su eje x) paralelo a la pared del fondo
            var table = Model(tableAsset, cabin.transform, spot, yaw, Col.Box, fitHeight: 0.85f);
            var tb = Bounds(table);
            if (tb.size.x > 2.2f || tb.size.z > 2.2f) // mesa larga del pack: reducir a ~1,9 m de largo
            {
                float k = 1.9f / Mathf.Max(tb.size.x, tb.size.z);
                table.transform.localScale = new Vector3(k, 1f, k);
                tb = Bounds(table);
            }
            table.name = "Mesa de equipo";
            float top = tb.max.y;

            for (int i = 0; i < items.Length; i++)
            {
                var (item, model, size, euler) = items[i];
                var asset = Load(Pandazole + model + ".prefab");
                if (asset == null || item == null) continue;
                float t = items.Length == 1 ? 0f : (i / (float)(items.Length - 1) - 0.5f) * 1.1f;
                var p = spot + right * t + back * Range(-0.08f, 0.08f);
                Pickup(cabin.transform, item.displayName, asset, new Vector3(p.x, top, p.z), Range(0f, 360f), euler, size, item);
            }
        }

        /// <summary>
        /// Área de agricultura en la terraza: dos bancales con surcos y brotes, la azada clavada en un surco,
        /// la pala en un montículo de tierra, una cerca baja con la entrada hacia la rampa y el cartel de la estación.
        /// </summary>
        static void BuildGarden(Transform parent, Vector3 at, Vector3 entrance)
        {
            var area = new GameObject("Área de agricultura").transform;
            area.SetParent(parent);
            area.position = at;
            area.rotation = Quaternion.identity;
            var soil = new Color(0.45f, 0.31f, 0.2f);
            var soilDark = new Color(0.38f, 0.26f, 0.17f);
            var wood = new Color(0.55f, 0.38f, 0.24f);
            Vector3 W(float x, float y, float z) => area.TransformPoint(new Vector3(x, y, z));
            GameObject Local(string name, Vector3 local, Vector3 scale, string mat, Color color, bool collider = true)
            {
                var go = Prim(PrimitiveType.Cube, name, area, Vector3.zero, Vector3.one, mat, color, keepCollider: collider);
                go.transform.localPosition = local;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = scale;
                return go;
            }

            // Dos bancales de tierra removida con 4 surcos cada uno.
            const float halfX = 6f, halfZ = 4.5f;
            foreach (float bx in new[] { -2.7f, 2.7f })
            {
                Local("Tierra removida", new Vector3(bx, 0.02f, 0.4f), new Vector3(4.2f, 0.16f, 3.4f), "TierraHuerto", soilDark);
                for (int i = 0; i < 4; i++)
                    Local("Surco", new Vector3(bx, 0.13f, -0.8f + i * 0.8f), new Vector3(3.8f, 0.2f, 0.42f), "TierraSurco", soil);
                // Brotes en los dos surcos de delante.
                if (grass.Count > 0)
                    foreach (float rz in new[] { -0.8f, 0f })
                        for (float x = -1.6f; x <= 1.6f; x += 0.55f)
                            Model(Pick(grass), area, W(bx + x, 0.23f, rz), Range(0f, 360f), Col.None, fitHeight: 0.22f);
            }

            // Cerca baja de postes y travesaños, con la entrada en el lado que mira a la rampa.
            var toEntrance = entrance - at;
            bool eastWest = Mathf.Abs(toEntrance.x) > Mathf.Abs(toEntrance.z);
            float gateSign = eastWest ? Mathf.Sign(toEntrance.x) : Mathf.Sign(toEntrance.z);
            void FenceSide(Vector3 a, Vector3 b)
            {
                float len = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f));
                for (int i = 0; i <= posts; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)posts);
                    Local("Poste de cerca", p + Vector3.up * 0.45f, new Vector3(0.12f, 0.9f, 0.12f), "Madera", wood, collider: false);
                }
                foreach (float h in new[] { 0.4f, 0.75f })
                {
                    var rail = Local("Travesaño", (a + b) * 0.5f + Vector3.up * h, new Vector3(0.07f, 0.09f, len), "Madera", wood);
                    rail.transform.localRotation = Quaternion.LookRotation((b - a).normalized);
                }
            }
            var corners = new[] { new Vector3(-halfX, 0, -halfZ), new Vector3(halfX, 0, -halfZ), new Vector3(halfX, 0, halfZ), new Vector3(-halfX, 0, halfZ) };
            for (int s = 0; s < 4; s++)
            {
                Vector3 a = corners[s], b = corners[(s + 1) % 4];
                bool isGateSide = eastWest ? Mathf.Approximately(a.x, b.x) && Mathf.Sign(a.x) == gateSign
                                           : Mathf.Approximately(a.z, b.z) && Mathf.Sign(a.z) == gateSign;
                if (!isGateSide) { FenceSide(a, b); continue; }
                // Hueco de 2,2 m en el centro del lado de la entrada.
                var mid = (a + b) * 0.5f;
                var dir = (b - a).normalized;
                FenceSide(a, mid - dir * 1.1f);
                FenceSide(mid + dir * 1.1f, b);
            }

            // Azada clavada en el surco del fondo del bancal derecho; pala en un montículo junto a la cerca.
            Physics.SyncTransforms();
            StuckTool(parent, "Azada", NasTools + "MetalHoe.prefab", W(3.9f, 0.23f, 1.6f), entrance, 18f, 1.35f, 0.05f, azada);
            var moundAt = G(W(-4.3f, 0f, -3.2f).x, W(-4.3f, 0f, -3.2f).z);
            Mound(parent, "Montículo de tierra", moundAt, 0.85f, 0.45f, soil);
            StuckTool(parent, "Pala", NasTools + "MetalShovel.prefab", moundAt + Vector3.up * 0.42f, entrance, 12f, 1.3f, 0.16f, pala);

            // Cartel de la estación, junto a la entrada y legible desde la rampa.
            var gateOut = eastWest ? new Vector3(gateSign * (halfX + 0.9f), 0f, -1.6f) : new Vector3(-1.6f, 0f, gateSign * (halfZ + 0.9f));
            var signAt = W(gateOut.x, 0f, gateOut.z);
            Sign(area, "Estación: Actividades agrícolas", G(signAt.x, signAt.z), new Color(0.75f, 0.85f, 0.35f), entrance);

            Reserve(at, Mathf.Max(halfX, halfZ) + 1f);
        }

        /// <summary>Montículo de tierra low poly (cúpula de caras planas) con collider.</summary>
        static GameObject Mound(Transform parent, string name, Vector3 at, float radius, float height, Color color)
        {
            const int sides = 9, rings = 3;
            var pts = new Vector3[rings + 1, sides];
            for (int k = 0; k <= rings; k++)
            {
                float t = k / (float)rings;
                float r = radius * Mathf.Cos(t * Mathf.PI * 0.5f) * (k == rings ? 0.15f : 1f);
                for (int s = 0; s < sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f + k * 0.35f;
                    float jr = r * (1f + (Hash(s, k * 5) - 0.5f) * 0.25f);
                    pts[k, s] = at + new Vector3(Mathf.Cos(a) * jr, (k == 0 ? -0.15f : Mathf.Sin(t * Mathf.PI * 0.5f) * height), Mathf.Sin(a) * jr);
                }
            }
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int v = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); }
            for (int k = 0; k < rings; k++)
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                Tri(pts[k, s], pts[k + 1, s], pts[k + 1, s2]);
                Tri(pts[k, s], pts[k + 1, s2], pts[k, s2]);
            }
            var top = at + Vector3.up * height;
            for (int s = 0; s < sides; s++) Tri(pts[rings, s], top, pts[rings, (s + 1) % sides]);
            var m = new Mesh { name = name.Replace(' ', '_') };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return MeshObject(name, parent, m, Mat("TierraSurco", color), true);
        }
    }
}
