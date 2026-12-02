using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Terreno "Meseta del Campamento" interpretado del boceto:
    ///  · Valle bajo (y=0) delante y a la izquierda, cerrado por colinas en el borde del mapa.
    ///  · Meseta principal (y=10) con la plaza circular del campamento (y=11) en el centro.
    ///  · Colina boscosa a la izquierda (y=14) y otra más alta al fondo-izquierda (y=20).
    ///  · Río que nace al fondo-izquierda, pasa bajo un puente techado, rodea la plaza, cruza bajo un
    ///    puente de tablas, llena un estanque y cae en cascada a una poza del valle.
    ///  · Detrás de la plaza, una terraza (y=15) con rampa de madera, y un acantilado alto (y=28)
    ///    al fondo y a la derecha, al que se sube por una escalera con postes. Arriba hay un mirador.
    ///  · Dos pilares de roca: uno cuadrado (fondo-izquierda) y uno redondeado (derecha).
    ///  · Un camino en rampa (delante-derecha) baja de la meseta al valle.
    /// Todo es una malla low poly de caras planas generada por código (se puede volver a generar).
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string MeshDir = Root + "/Meshes";
        const float MapHalf = 90f, Cell = 1.5f;
        const int N = 120; // celdas por lado
        const float Plat = 10f, PlazaH = 11f, HillH = 14f, MesaH = 18f, TopH = 36f;
        const float Abyss = -60f; // fondo del precipicio que rodea el mapa
        const float RiverWater = 9.6f, RiverBed = 8.2f, PoolWater = -0.3f;
        const float WaterfallX = -26f, WaterfallTopZ = -34f;

        static readonly Vector2 PondC = new(-24f, -23f), PoolC = new(-26f, -45f);
        const float CliffFaceZ = 41.2f; // pie de la pared del acantilado detrás de la escalera (arriba en z = 42,7)
        // Escalera: tramo 1 hacia +z desde la terraza, descanso, tramo 2 hacia -x pegado a la pared.
        const float StairRun = 0.475f, StairRise = 0.3f;   // huella y contrahuella (~32°)
        const float FlightX = 26.4f, Flight1Z = 29f, StairZ = 39.5f;
        const int Flight1Steps = 19;                        // descanso a 18 + 19·0,3 = 23,7 m
        // El tramo 2 (41 peldaños) termina en x = 25,3 − 41·0,475 ≈ 5,8: ahí empieza el rellano superior.
        const float TopLandingX0 = 1.2f, TopLandingX1 = 5.9f;
        static readonly Vector2 StairLandingC = new((TopLandingX0 + TopLandingX1) * 0.5f, 45f);
        static readonly Vector2[] RiverCtrl =
        {
            new(-36f, 52f), new(-28f, 34f), new(-30f, 17f), new(-34f, 3f), new(-31f, -11f),
            new(-25f, -22f), new(-26f, -30f), new(-26f, -34.6f) // el cauce termina en el labio de la cascada
        };

        static List<Vector2> river;
        static readonly List<MeshCollider> terrainCols = new();
        static float[] riverAlong; // distancia acumulada aguas abajo en cada punto del río

        // ---------- Altura analítica ----------

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Noise(float x, float z, float s) => Mathf.PerlinNoise(x * s + 137.1f, z * s + 71.3f);

        static float Hash(int i, int j)
        {
            float v = Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        static float PlateauMask(float x, float z)
        {
            float n2 = Noise(x, z, 0.21f);
            // Junto a la cascada el borde es recto y está justo en el labio (z = WaterfallTopZ),
            // para que la lámina de agua caiga por delante de la roca y no la atraviese.
            float calmEdge = Smooth(6f, 11f, Mathf.Abs(x - WaterfallX));
            float e = Mathf.Min(x + 62f, z - WaterfallTopZ) + (n2 - 0.5f) * 3f * calmEdge;
            return Smooth(-3f, 0f, e);
        }

        static float RawHeight(float x, float z)
        {
            float n1 = Noise(x, z, 0.08f), n2 = Noise(x, z, 0.21f);
            float h = n1 * 0.8f; // valle


            // Meseta principal.
            float plat = PlateauMask(x, z);
            h = Mathf.Max(h, plat * (Plat + (n1 - 0.5f) * 0.5f));

            // Rampa natural de la meseta al valle (delante-derecha).
            float band = Smooth(13f, 14.5f, x) * (1f - Smooth(25.5f, 27f, x));
            h = Mathf.Max(h, band * Plat * Mathf.Clamp01((z + 64f) / 30f));

            // Colina boscosa izquierda y colina alta del fondo-izquierda.
            float hill = Smooth(-36f, -46f, x) * Smooth(-30f, -22f, z);
            float backHill = Smooth(-14f, -26f, x) * Smooth(36f, 48f, z);
            h = Mathf.Max(h, plat * (Plat + (HillH - Plat) * hill + (n2 - 0.5f) * 1.5f * hill));
            h = Mathf.Max(h, plat * (Plat + 10f * backHill + n1 * 2f * backHill));

            // Plaza del campamento (disco plano).
            float r = new Vector2(x, z).magnitude;
            float plaza = 1f - Smooth(21f, 26f, r);
            h = Mathf.Max(h, plat * Mathf.Lerp(Plat, PlazaH, plaza));

            // Terraza detrás de la plaza.
            float mx = Smooth(-7.5f, -6f, x) * (1f - Smooth(30f, 31.5f, x));
            float mz = Smooth(22.5f, 24f, z);
            h = Mathf.Max(h, MesaH * mx * mz);

            // Acantilado alto (fondo y derecha). Plano junto al rellano de la escalera.
            float tn = (n2 - 0.5f) * 2f;
            // Detrás de la terraza la pared queda recta y pegada a la escalera (como en el boceto): así la escalera
            // llega justo al borde y el rellano de arriba se apoya sobre el suelo, no colgando en el aire.
            float nearStairs = Smooth(-14f, -8f, x) * (1f - Smooth(30f, 36f, x));
            float faceZ = Mathf.Lerp(43f + tn, CliffFaceZ, nearStairs);
            float topBack = Smooth(faceZ, faceZ + Mathf.Lerp(2f, 1.5f, nearStairs), z) * Smooth(-26f, -22f, x);
            float topRight = Smooth(41f + tn, 43f + tn, x) * Smooth(-10f, -7f, z);
            float top = Mathf.Max(topBack, topRight);
            float flat = Smooth(5f, 9f, Vector2.Distance(new Vector2(x, z), StairLandingC));
            h = Mathf.Max(h, top * (TopH + (n1 - 0.5f) * 2.5f * flat));

            // Cauce del río y estanque.
            float k = Smooth(1.8f, 4.2f, RiverDist(x, z));
            h = Mathf.Lerp(Mathf.Min(h, RiverBed), h, k);
            float dp = Mathf.Max(0f, Vector2.Distance(new Vector2(x, z), PondC) - 4.5f);
            h = Mathf.Lerp(Mathf.Min(h, RiverBed), h, Smooth(1.5f, 4f, dp));

            // Poza al pie de la cascada.
            float dq = Mathf.Max(0f, Vector2.Distance(new Vector2(x, z), PoolC) - 3.5f);
            h = Mathf.Lerp(Mathf.Min(h, PoolWater - 1.3f), h, Smooth(1.5f, 4f, dq));

            // Precipicio: el mapa es una isla elevada; fuera del borde, el suelo cae al vacío.
            return Mathf.Lerp(h, Abyss, Smooth(0f, 3f, EdgeDist(x, z)));
        }

        /// <summary>Distancia (con signo) al borde de la isla: negativa dentro, positiva fuera.</summary>
        static float EdgeDist(float x, float z)
        {
            float n = Noise(x, z, 0.05f) - 0.5f, n2 = Noise(x, z, 0.19f) - 0.5f;
            return Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 79f + n * 10f + n2 * 3f;
        }

        // ---------- Río ----------

        static void BuildRiverPath()
        {
            river = new List<Vector2>();
            var c = RiverCtrl;
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector2 p0 = c[Mathf.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(i + 2, c.Length - 1)];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2)));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    river.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t));
                }
            }
            river.Add(c[^1]);
            riverAlong = new float[river.Count];
            for (int i = 1; i < river.Count; i++) riverAlong[i] = riverAlong[i - 1] + Vector2.Distance(river[i - 1], river[i]);
        }

        static float RiverDist(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            for (int i = 0; i < river.Count - 1; i++)
            {
                Vector2 a = river[i], b = river[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        static int RiverIndexNear(Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < river.Count; i++)
                if ((river[i] - p).sqrMagnitude < (river[best] - p).sqrMagnitude) best = i;
            return best;
        }

        static Vector2 RiverDir(int i)
        {
            int a = Mathf.Max(i - 2, 0), b = Mathf.Min(i + 2, river.Count - 1);
            return (river[b] - river[a]).normalized;
        }

        /// <summary>Agua o su orilla inmediata (no se coloca nada encima).</summary>
        static bool IsWet(float x, float z, float margin = 4.6f)
        {
            var p = new Vector2(x, z);
            return RiverDist(x, z) < margin
                || Vector2.Distance(p, PondC) < 4.5f + margin - 0.6f
                || Vector2.Distance(p, PoolC) < 3.5f + margin - 0.6f;
        }

        // ---------- Consultas sobre la malla ----------

        static bool GroundHit(float x, float z, out RaycastHit hit)
        {
            hit = default;
            var ray = new Ray(new Vector3(x, 200f, z), Vector3.down);
            foreach (var col in terrainCols)
            {
                var b = col.sharedMesh.bounds; // los trozos están en el origen: límites locales = mundo
                if (b.min.x <= x && b.max.x >= x && b.min.z <= z && b.max.z >= z && col.Raycast(ray, out hit, 400f)) return true;
            }
            return false;
        }

        /// <summary>Dentro de la isla, con margen respecto al borde del precipicio.</summary>
        static bool OnIsland(float x, float z, float margin = 2.5f) => EdgeDist(x, z) < -margin;

        static float GroundY(float x, float z) => GroundHit(x, z, out var hit) ? hit.point.y : RawHeight(x, z);
        static Vector3 G(float x, float z) => new(x, GroundY(x, z), z);

        /// <summary>Suelo caminable: poca pendiente y fuera del agua.</summary>
        static bool Walkable(Vector3 p, float minNormalY = 0.9f)
        {
            if (!GroundHit(p.x, p.z, out var hit) || hit.normal.y < minNormalY || !OnIsland(p.x, p.z)) return false;
            return !IsWet(p.x, p.z);
        }

        // ---------- Construcción ----------

        static void BuildTerrain()
        {
            BuildRiverPath();
            EnsureFolder(MeshDir);
            var world = new GameObject("Terreno").transform;

            var grass = Mat("TerrenoPasto", new Color(0.47f, 0.66f, 0.29f));
            var rock = Mat("TerrenoRoca", new Color(0.56f, 0.51f, 0.46f));
            var dirt = Mat("TerrenoTierra", new Color(0.68f, 0.52f, 0.33f));
            var sand = Mat("TerrenoArena", new Color(0.84f, 0.76f, 0.54f));

            // Vértices de la cuadrícula (con un poco de desorden para que se vea low poly).
            var grid = new Vector3[N + 1, N + 1];
            for (int i = 0; i <= N; i++)
            for (int j = 0; j <= N; j++)
            {
                float x = -MapHalf + i * Cell, z = -MapHalf + j * Cell;
                if (i > 0 && i < N) x += (Hash(i, j) - 0.5f) * 0.6f * Cell;
                if (j > 0 && j < N) z += (Hash(j + 311, i) - 0.5f) * 0.6f * Cell;
                grid[i, j] = new Vector3(x, RawHeight(x, z), z);
            }

            // El terreno se divide en trozos pequeños (~2.400 vértices cada uno). Una sola malla grande
            // se rompía en Play: el static batching la recortaba y dejaba huecos invisibles en el suelo.
            var oldMesh = $"{MeshDir}/Terreno.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(oldMesh) != null) AssetDatabase.DeleteAsset(oldMesh);
            var soil = new GameObject("Suelo").transform;
            soil.SetParent(world);
            terrainCols.Clear();
            var materials = new[] { grass, rock, dirt, sand };

            var verts = new List<Vector3>();
            var subs = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() }; // pasto, roca, tierra, arena
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < Abyss + 1f) return; // fondo del vacío: no se dibuja
                var n = Vector3.Cross(b - a, c - a).normalized;
                var m = (a + b + c) / 3f;
                int s;
                if (n.y < 0.74f) s = 1;
                else if (IsWet(m.x, m.z, 4.2f) && m.y < RiverWater + 1f) s = 3;
                else if (new Vector2(m.x, m.z).magnitude < 20.5f && m.y > PlazaH - 0.3f) s = 2;
                else s = 0;
                int v = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                subs[s].Add(v); subs[s].Add(v + 1); subs[s].Add(v + 2);
            }
            const int chunk = 20;
            for (int ci = 0; ci < N; ci += chunk)
            for (int cj = 0; cj < N; cj += chunk)
            {
                verts.Clear();
                foreach (var s in subs) s.Clear();
                for (int i = ci; i < Mathf.Min(ci + chunk, N); i++)
                for (int j = cj; j < Mathf.Min(cj + chunk, N); j++)
                {
                    Vector3 a = grid[i, j], b = grid[i, j + 1], c = grid[i + 1, j + 1], d = grid[i + 1, j];
                    if (((i + j) & 1) == 0) { Tri(a, b, c); Tri(a, c, d); }
                    else { Tri(a, b, d); Tri(b, c, d); }
                }
                if (verts.Count == 0) continue; // trozo entero en el vacío

                var mesh = new Mesh { name = $"Terreno_{ci / chunk}_{cj / chunk}" };
                mesh.SetVertices(verts);
                mesh.subMeshCount = 4;
                for (int s = 0; s < 4; s++) mesh.SetTriangles(subs[s], s);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                SaveMesh(mesh);

                var go = new GameObject(mesh.name);
                go.transform.SetParent(soil);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
                terrainCols.Add(col);
            }
            Physics.SyncTransforms();
            // Sin paredes invisibles: el borde es un precipicio y FallRespawn devuelve al jugador al campamento.
        }

        static void SaveMesh(Mesh mesh)
        {
            string path = $"{MeshDir}/{mesh.name}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, bool collider)
        {
            SaveMesh(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        // ---------- Agua: río, estanque, cascada y poza ----------

        const string WaterShaderName = "SpecialtiesRush/Agua Estilizada";

        static void BuildWater()
        {
            var parent = new GameObject("Agua").transform;

            var riverMat = WaterMaterial("Agua", m => { });
            var poolMat = WaterMaterial("AguaPoza", m =>
            {
                m.SetFloat("_FlowSpeed", 0.5f);
                m.SetVector("_StreakScale", new Vector4(1.1f, 0f, 0f, 0f)); // anillos que se alejan de la cascada
                m.SetFloat("_StreakAmount", 0.35f);
                m.SetFloat("_StreakThreshold", 0.7f);
                m.SetFloat("_DepthRange", 1.2f);
            });
            var fallMat = WaterMaterial("Cascada", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.66f, 0.9f, 0.98f, 0.9f));
                m.SetColor("_DeepColor", new Color(0.26f, 0.62f, 0.88f, 0.92f));
                m.SetFloat("_DepthRange", 6f);
                m.SetFloat("_FoamDepth", 1.4f);
                m.SetFloat("_FlowSpeed", 4.5f);
                m.SetVector("_StreakScale", new Vector4(0.22f, 1.6f, 0f, 0f));
                m.SetFloat("_StreakAmount", 0.85f);
                m.SetFloat("_StreakThreshold", 0.5f);
                m.SetFloat("_WaveHeight", 0f);
                m.SetFloat("_Specular", 0.25f);
            });

            // Río + estanque: una malla en cuadrícula que solo cubre donde hay agua. Cada vértice guarda la
            // profundidad real (agua − suelo) para el color y la espuma de la orilla.
            var riverArea = Rect.MinMaxRect(-47f, WaterfallTopZ, -11f, 58f);
            var riverMesh = WaterGrid("Rio", riverArea, RiverWater, 0.6f,
                (x, z) => RiverDist(x, z) < 6f || Vector2.Distance(new Vector2(x, z), PondC) < 10f,
                (x, z) => { RiverCoords(x, z, out float along, out float across); return new Vector2(along, across); },
                // El estanque es agua quieta: las vetas se apagan al entrar y vuelven en la salida hacia la cascada.
                (x, z) => Mathf.Max(Smooth(5f, 9f, Vector2.Distance(new Vector2(x, z), PondC)), Smooth(-29f, -32f, z)));
            MeshObject("Río y estanque", parent, riverMesh, riverMat, false);

            // Poza: las vetas se convierten en anillos que se alejan del punto donde cae el agua.
            var impact = new Vector2(WaterfallX, WaterfallTopZ - 5.5f);
            var poolMesh = WaterGrid("Poza", new Rect(PoolC.x - 9f, PoolC.y - 9f, 18f, 18f), PoolWater, 0.5f,
                (x, z) => Vector2.Distance(new Vector2(x, z), PoolC) < 9f,
                (x, z) => new Vector2(Vector2.Distance(new Vector2(x, z), impact), 0f));
            MeshObject("Poza", parent, poolMesh, poolMat, false);

            MeshObject("Cascada", parent, WaterfallMesh(), fallMat, false);
            BuildSplash(parent, new Vector3(impact.x, PoolWater + 0.05f, impact.y));

            // Rocas que rodean la poza.
            if (bigRocks.Count > 0)
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f + Range(-0.15f, 0.15f);
                    if (Mathf.Cos(a) > 0.8f) continue; // hueco para la cascada (lado del acantilado: +z)
                    var p = PoolC + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Range(6.8f, 7.6f);
                    Model(Pick(bigRocks), parent, G(p.x, p.y) - Vector3.up * 0.3f, Range(0f, 360f), Col.Box, fitHeight: Range(0.9f, 1.8f));
                    Reserve(new Vector3(p.x, 0f, p.y), 1.6f); // que las piedras recolectables no queden tapadas
                }
        }

        static Material WaterMaterial(string name, System.Action<Material> setup)
        {
            var shader = Shader.Find(WaterShaderName);
            if (shader == null) return Mat(name, new Color(0.24f, 0.56f, 0.84f), 0.85f);
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            setup(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Coordenadas de flujo del río: distancia aguas abajo y desplazamiento lateral (m).</summary>
        static void RiverCoords(float x, float z, out float along, out float across)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            along = across = 0f;
            for (int i = 0; i < river.Count - 1; i++)
            {
                Vector2 a = river[i], ab = river[i + 1] - a;
                float len = ab.magnitude;
                if (len < 1e-4f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (len * len));
                var q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                along = riverAlong[i] + t * len;
                var dir = ab / len;
                across = dir.x * (p.y - q.y) - dir.y * (p.x - q.x);
            }
        }

        /// <summary>Malla de agua en cuadrícula: solo celdas con agua por encima del suelo (y un poco bajo la orilla).</summary>
        /// <param name="flow">0 = agua quieta (sin vetas), 1 = corriente. Se guarda en uv1.y.</param>
        static Mesh WaterGrid(string name, Rect area, float level, float cell, System.Func<float, float, bool> include, System.Func<float, float, Vector2> uv,
            System.Func<float, float, float> flow = null)
        {
            int nx = Mathf.CeilToInt(area.width / cell), nz = Mathf.CeilToInt(area.height / cell);
            var depth = new float[nx + 1, nz + 1];
            var index = new int[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float x = area.xMin + i * cell, z = area.yMin + j * cell;
                depth[i, j] = level - GroundY(x, z);
                index[i, j] = -1;
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var tris = new List<int>();
            int V(int i, int j)
            {
                if (index[i, j] >= 0) return index[i, j];
                float x = area.xMin + i * cell, z = area.yMin + j * cell;
                index[i, j] = verts.Count;
                verts.Add(new Vector3(x, level, z));
                uvs.Add(uv(x, z));
                uv2.Add(new Vector2(Mathf.Max(0f, depth[i, j]), flow?.Invoke(x, z) ?? 1f));
                return index[i, j];
            }

            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float dmax = Mathf.Max(Mathf.Max(depth[i, j], depth[i + 1, j]), Mathf.Max(depth[i, j + 1], depth[i + 1, j + 1]));
                if (dmax <= 0.02f || !include(area.xMin + (i + 0.5f) * cell, area.yMin + (j + 0.5f) * cell)) continue;
                int a = V(i, j), b = V(i, j + 1), c = V(i + 1, j + 1), d = V(i + 1, j);
                if (((i + j) & 1) == 0) tris.AddRange(new[] { a, b, c, a, c, d });
                else tris.AddRange(new[] { a, b, d, b, c, d });
            }

            var m = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetUVs(1, uv2);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Lámina de la cascada: caída parabólica, subdividida para que las vetas bajen con facetas.</summary>
        static Mesh WaterfallMesh()
        {
            const int rows = 26, cols = 6;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var tris = new List<int>();
            float along = 0f;
            Vector3 prev = default;
            for (int s = 0; s <= rows; s++)
            {
                float t = s / (float)rows;
                float z = WaterfallTopZ - 5.5f * t;
                float y = RiverWater - (RiverWater - PoolWater + 0.2f) * t * t;
                var center = new Vector3(WaterfallX, y, z);
                if (s > 0) along += Vector3.Distance(prev, center);
                prev = center;
                float half = 3.1f + 0.7f * t; // tan ancha como el cauce en el labio
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols * 2f - 1f;
                    // Bordes algo irregulares y una ligera curvatura hacia fuera en el centro.
                    float bulge = (1f - u * u) * 0.25f * Mathf.Sin(t * Mathf.PI);
                    verts.Add(new Vector3(WaterfallX + u * half, y, z - bulge));
                    uvs.Add(new Vector2(along, u * half));
                    uv2.Add(new Vector2(Mathf.Max(0f, y - PoolWater), 1f));
                }
                if (s == 0) continue;
                int r0 = (s - 1) * (cols + 1), r1 = s * (cols + 1);
                for (int c = 0; c < cols; c++)
                    tris.AddRange(new[] { r0 + c, r1 + c, r0 + c + 1, r0 + c + 1, r1 + c, r1 + c + 1 });
            }
            var m = new Mesh { name = "Cascada" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetUVs(1, uv2);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- Salpicadura de la cascada ----------

        static void BuildSplash(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Salpicadura de la cascada").transform;
            root.SetParent(parent);
            root.position = pos;

            // 1) Trozos de espuma low poly que saltan y caen (partículas de malla, facetadas).
            var chunk = Octahedron();
            var foamMat = ParticleMaterial("ParticulaEspuma", "Universal Render Pipeline/Particles/Simple Lit", new Color(0.93f, 0.97f, 1f), transparent: false);
            var spray = NewParticles(root, "Espuma", Quaternion.Euler(-90f, 0f, 0f));
            var main = spray.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.38f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.3f;
            main.maxParticles = 400;
            var em = spray.emission;
            em.rateOverTime = 55f;
            var sh = spray.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 28f;
            sh.radius = 1.7f;
            sh.radiusThickness = 1f;
            var size = spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            var rot = spray.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var r = spray.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = chunk;
            r.sharedMaterial = foamMat;
            r.alignment = ParticleSystemRenderSpace.World;

            // 2) Bruma suave que sube y se deshace.
            var mistMat = ParticleMaterial("ParticulaBruma", "Universal Render Pipeline/Particles/Unlit", new Color(1f, 1f, 1f, 0.32f), transparent: true);
            var mist = NewParticles(root, "Bruma", Quaternion.Euler(-90f, 0f, 0f));
            main = mist.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 60;
            em = mist.emission;
            em.rateOverTime = 9f;
            sh = mist.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 40f;
            sh.radius = 1.8f;
            var col = mist.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            size = mist.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.4f));
            mist.GetComponent<ParticleSystemRenderer>().sharedMaterial = mistMat;

            // 3) Gotas que se desprenden del borde superior de la cascada.
            var drops = NewParticles(root, "Gotas del borde", Quaternion.identity);
            drops.transform.position = new Vector3(WaterfallX, RiverWater - 0.1f, WaterfallTopZ - 0.3f);
            main = drops.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.gravityModifier = 1f;
            main.maxParticles = 120;
            em = drops.emission;
            em.rateOverTime = 20f;
            sh = drops.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(4.6f, 0.1f, 0.2f);
            size = drops.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            r = drops.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = chunk;
            r.sharedMaterial = foamMat;
        }

        static ParticleSystem NewParticles(Transform parent, string name, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = rotation;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Color.white;
            return ps;
        }

        static Material ParticleMaterial(string name, string shaderName, Color color, bool transparent)
        {
            string path = $"{MatDir}/M_{name}.mat";
            var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetTexture("_BaseMap", SoftCircle());
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Textura de círculo difuso para la bruma (se guarda como asset).</summary>
        static Texture2D SoftCircle()
        {
            string path = $"{MeshDir}/T_CirculoSuave.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            const int size = 64;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "T_CirculoSuave", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        /// <summary>Octaedro de caras planas: trocito de espuma/agua low poly para las partículas.</summary>
        static Mesh Octahedron()
        {
            Vector3[] p = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            int[,] faces = { { 0, 4, 3 }, { 0, 3, 5 }, { 0, 5, 2 }, { 0, 2, 4 }, { 1, 3, 4 }, { 1, 5, 3 }, { 1, 2, 5 }, { 1, 4, 2 } };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int f = 0; f < 8; f++)
                for (int k = 0; k < 3; k++)
                {
                    tris.Add(verts.Count);
                    verts.Add(p[faces[f, k]] * 0.5f);
                }
            var m = new Mesh { name = "Particula_Octaedro" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            SaveMesh(m);
            return m;
        }

        static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- Pilares de roca ----------

        static void BuildPillars()
        {
            var parent = new GameObject("Pilares").transform;
            var rock = Mat("TerrenoRoca", new Color(0.56f, 0.51f, 0.46f));
            Pillar(parent, "Pilar cuadrado", new Vector2(-17f, 27f), 4, 3.2f, 9f, rock, 45f);
            Pillar(parent, "Pilar redondo", new Vector2(34f, 6f), 9, 3.4f, 11f, rock, 0f);
            Reserve(new Vector3(-17f, 0f, 27f), 5f);
            Reserve(new Vector3(34f, 0f, 6f), 5f);
        }

        /// <summary>Prisma de roca de caras planas, con anillos ligeramente desordenados.</summary>
        static void Pillar(Transform parent, string name, Vector2 at, int sides, float radius, float height, Material mat, float rot)
        {
            float baseY = GroundY(at.x, at.y) - 1.5f;
            const int rings = 4;
            var ring = new Vector3[rings + 1, sides];
            for (int k = 0; k <= rings; k++)
            {
                float t = k / (float)rings;
                float r = radius * Mathf.Lerp(1.1f, 0.85f, t);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f + rot * Mathf.Deg2Rad;
                    float jr = r * (1f + (Hash(k * 17 + s, sides) - 0.5f) * 0.18f);
                    float jy = k == 0 || k == rings ? 0f : (Hash(s, k * 31) - 0.5f) * 0.8f;
                    ring[k, s] = new Vector3(at.x + Mathf.Cos(a) * jr, baseY + t * (height + 1.5f) + jy, at.y + Mathf.Sin(a) * jr);
                }
            }
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int v = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); }
            for (int k = 0; k < rings; k++)
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                Tri(ring[k, s], ring[k + 1, s], ring[k + 1, s2]);
                Tri(ring[k, s], ring[k + 1, s2], ring[k, s2]);
            }
            var top = Vector3.zero;
            for (int s = 0; s < sides; s++) top += ring[rings, s];
            top = top / sides + Vector3.up * 0.4f;
            for (int s = 0; s < sides; s++) Tri(ring[rings, s], top, ring[rings, (s + 1) % sides]);

            var m = new Mesh { name = name.Replace(' ', '_') };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            MeshObject(name, parent, m, mat, true);
        }

        // ---------- Rampa, escalera y mirador ----------

        static void BuildClimb()
        {
            var parent = new GameObject("Rampa y escalera").transform;
            var wood = new Color(0.55f, 0.38f, 0.24f);
            var plank = new Color(0.66f, 0.48f, 0.3f);

            // Rampa de madera de la plaza a la terraza.
            // Termina en el borde de la terraza (z = 24) y sigue un descansillo plano 12 cm sobre el suelo:
            // si la rampa se alargaba sobre la terraza, quedaba enterrada y solo asomaban los listones.
            Vector3 a = G(24f, 5f) + Vector3.up * 0.05f, b = new(24f, MesaH + 0.12f, 24.2f);
            Plank(parent, "Rampa", a, b, 2.6f, plank, wood, slats: true);
            var pad = Prim(PrimitiveType.Cube, "Descansillo", parent, new Vector3(24f, MesaH + 0.06f, 25.4f), new Vector3(2.6f, 0.12f, 2.4f), "MaderaPiso", plank);
            for (float z = 24.4f; z < 26.6f; z += 0.7f)
                Prim(PrimitiveType.Cube, "Listón", parent, new Vector3(24f, MesaH + 0.14f, z), new Vector3(2.6f, 0.05f, 0.12f), "Madera", wood, keepCollider: false);
            for (float t = 0.25f; t < 0.95f; t += 0.25f)
            {
                var p = Vector3.Lerp(a, b, t);
                foreach (float sx in new[] { -1.2f, 1.2f }) Post(parent, new Vector3(p.x + sx, 0f, p.z), p.y, wood);
            }
            Reserve(new Vector3(24f, 0f, 9f), 4f);
            Reserve(new Vector3(24f, 0f, 16f), 4f);

            // Escalera en dos tramos: el primero sube de frente hacia el acantilado (+z) hasta un descanso,
            // y el segundo gira a la izquierda (-x) y sube pegado a la pared hasta lo alto.
            const float width = 2.2f;
            var start1 = new Vector3(FlightX, MesaH, Flight1Z);
            var top1 = Flight(parent, "Tramo 1", start1, Vector3.forward, Flight1Steps, width, plank, wood, railLeft: true, railRight: true);

            // Descanso entre tramos.
            float rest0 = top1.z, rest1 = StairZ + width * 0.5f + 0.05f;
            var rest = Prim(PrimitiveType.Cube, "Descanso", parent, new Vector3(FlightX, top1.y - 0.06f, (rest0 + rest1) * 0.5f), new Vector3(width, 0.12f, rest1 - rest0), "MaderaPiso", plank);
            foreach (float dx in new[] { -width * 0.5f + 0.15f, width * 0.5f - 0.15f })
            foreach (float z in new[] { rest0 + 0.15f, rest1 - 0.15f })
                Post(parent, new Vector3(FlightX + dx, 0f, z), top1.y - 0.15f, wood);
            float east = FlightX + width * 0.5f;
            RailLine(parent, new Vector3(east, top1.y, rest0), new Vector3(east, top1.y, rest1), wood);
            RailLine(parent, new Vector3(east, top1.y, rest1), new Vector3(FlightX - width * 0.5f, top1.y, rest1), wood);

            var start2 = new Vector3(FlightX - width * 0.5f, top1.y, StairZ);
            int steps2 = Mathf.RoundToInt((TopH - top1.y) / StairRise);
            var top2 = Flight(parent, "Tramo 2", start2, Vector3.left, steps2, width, plank, wood, railLeft: true, railRight: false);
            Debug.Log($"[SpecialtiesRush] Escalera: descanso a {top1.y:F2} m; llega arriba en x={top2.x:F2}, y={top2.y:F2}");

            // Rellano superior, apoyado sobre lo alto del acantilado.
            Landing(parent, plank, wood);
            Reserve(new Vector3(FlightX, 0f, (Flight1Z + StairZ) * 0.5f), 7f);
            Reserve(new Vector3((start2.x + top2.x) * 0.5f, 0f, StairZ), 11f);

            // Mirador en lo alto.
            var outlook = Load(Woods + "Models/Buildings/OutlookPost_01.fbx");
            if (outlook != null) Model(outlook, parent, G(-4f, 54f), 180f, Col.Mesh, fitHeight: 6f).name = "Mirador";
        }

        /// <summary>
        /// Rellano de tablones entre la escalera y lo alto del acantilado. Su superficie queda 12 cm por encima del
        /// suelo (si coincidiera exactamente, pasto y madera parpadean al pelear por dibujarse) y se sube como un peldaño.
        /// </summary>
        static void Landing(Transform parent, Color plank, Color wood)
        {
            // Solo el borde delantero (z0 → pared) vuela sobre la escalera; el resto descansa sobre lo alto del acantilado.
            const float x0 = TopLandingX0, x1 = TopLandingX1, z0 = 38.3f, z1 = 47.5f;
            const float edgeZ = CliffFaceZ + 1.5f; // desde aquí el suelo ya está a TopH
            float top = TopH + 0.12f, cx = (x0 + x1) * 0.5f, w = x1 - x0;

            // Saliente de roca pegado a la pared: rellena la franja inclinada entre la escalera y lo alto
            // (el terreno no puede hacer una pared vertical), así el rellano descansa sobre roca y suelo.
            RockBlock(parent, "Saliente de roca", new Vector3(x0 - 0.6f, MesaH - 0.5f, CliffFaceZ - 0.45f), new Vector3(x1 + 0.3f, TopH, 45.5f));
            var deck = new GameObject("Rellano").transform;
            deck.SetParent(parent);
            deck.position = new Vector3(cx, top - 0.1f, (z0 + z1) * 0.5f);
            deck.gameObject.AddComponent<BoxCollider>().size = new Vector3(w, 0.2f, z1 - z0);

            // Tablones transversales con dos tonos y una rendija entre ellos.
            var dark = new Color(plank.r * 0.88f, plank.g * 0.88f, plank.b * 0.88f);
            int k = 0;
            for (float z = z0 + 0.17f; z < z1 - 0.1f; z += 0.36f, k++)
                Prim(PrimitiveType.Cube, "Tablón", deck, new Vector3(cx, top - 0.06f, z), new Vector3(w, 0.12f, 0.32f),
                    k % 3 == 1 ? "MaderaPisoOscura" : "MaderaPiso", k % 3 == 1 ? dark : plank, keepCollider: false);
            // Vigas bajo los tablones.
            foreach (float bx in new[] { x0 + 0.25f, cx, x1 - 0.25f })
                Prim(PrimitiveType.Cube, "Viga", deck, new Vector3(bx, top - 0.27f, (z0 + z1) * 0.5f), new Vector3(0.22f, 0.3f, z1 - z0), "Madera", wood, keepCollider: false);

            // Postes hasta la terraza (solo donde hay vacío debajo).
            foreach (var c in new[] { new Vector2(x0 + 0.3f, z0 + 0.3f), new Vector2(x1 - 0.3f, z0 + 0.3f), new Vector2(x0 + 0.3f, CliffFaceZ - 0.4f), new Vector2(x1 - 0.3f, CliffFaceZ - 0.4f) })
                Post(deck, new Vector3(c.x, 0f, c.y), top - 0.4f, wood);

            // Barandillas: lado oeste, lado sur y el tramo este que da al vacío (el este junto a la escalera queda abierto).
            void Rail(Vector3 a, Vector3 b)
            {
                float len = Vector3.Distance(a, b);
                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
                for (int i = 0; i <= posts; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)posts);
                    Prim(PrimitiveType.Cube, "Balaústre", deck, new Vector3(p.x, top + 0.5f, p.z), new Vector3(0.1f, 1f, 0.1f), "Madera", wood, keepCollider: false);
                }
                var rail = Prim(PrimitiveType.Cube, "Pasamanos", deck, (a + b) * 0.5f + Vector3.up * (top + 1f), new Vector3(0.1f, 0.1f, len + 0.1f), "Madera", wood);
                rail.transform.rotation = Quaternion.LookRotation((b - a).normalized);
                var mid = Prim(PrimitiveType.Cube, "Travesaño", deck, (a + b) * 0.5f + Vector3.up * (top + 0.5f), new Vector3(0.06f, 0.06f, len), "Madera", wood, keepCollider: false);
                mid.transform.rotation = rail.transform.rotation;
            }
            // Barandillas solo en la parte que vuela sobre el vacío.
            Rail(new Vector3(x0 + 0.05f, 0f, z0 + 0.05f), new Vector3(x0 + 0.05f, 0f, edgeZ));
            Rail(new Vector3(x0 + 0.05f, 0f, z0 + 0.05f), new Vector3(x1 - 0.05f, 0f, z0 + 0.05f));
            Rail(new Vector3(x1 - 0.05f, 0f, 40.9f), new Vector3(x1 - 0.05f, 0f, edgeZ));
        }

        /// <summary>
        /// Un tramo de escalera recto que sube en la dirección horizontal dir: peldaños visibles, superficie caminable
        /// invisible (rampa lisa), largueros, postes hasta el suelo y barandilla en los lados pedidos. Devuelve el punto de llegada.
        /// </summary>
        static Vector3 Flight(Transform parent, string name, Vector3 start, Vector3 dir, int steps, float width, Color plank, Color wood, bool railLeft, bool railRight)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            var right = Vector3.Cross(Vector3.up, dir);
            var rot = Quaternion.LookRotation(dir);
            float length = steps * StairRun;
            var end = start + dir * length + Vector3.up * (steps * StairRise);

            for (int i = 0; i < steps; i++)
            {
                var p = start + dir * ((i + 0.5f) * StairRun) + Vector3.up * ((i + 1) * StairRise - 0.06f);
                Prim(PrimitiveType.Cube, "Peldaño", root, p, new Vector3(width, 0.12f, StairRun + 0.08f), "MaderaPiso", plank, keepCollider: false)
                    .transform.rotation = rot;
            }
            Plank(root, "Superficie", start, end, width, plank, wood, slats: false, visible: false);

            var slope = Quaternion.LookRotation((end - start).normalized);
            foreach (float s in new[] { -1f, 1f })
            {
                var str = Prim(PrimitiveType.Cube, "Larguero", root, (start + end) * 0.5f + right * s * (width * 0.5f + 0.05f) - Vector3.up * 0.15f,
                    new Vector3(0.14f, 0.35f, (end - start).magnitude), "Madera", wood, keepCollider: false);
                str.transform.rotation = slope;
            }

            for (float d = 1.5f; d < length; d += 3f)
            {
                float y = Mathf.Lerp(start.y, end.y, d / length);
                var b = start + dir * d;
                foreach (float s in new[] { -1f, 1f })
                    Post(root, b + right * s * (width * 0.5f), y - 0.25f, wood);
            }

            void Side(float s)
            {
                var off = right * s * (width * 0.5f + 0.05f);
                for (float d = 0.6f; d < length; d += 1.6f)
                {
                    float y = Mathf.Lerp(start.y, end.y, d / length);
                    var b = start + dir * d + off;
                    Prim(PrimitiveType.Cylinder, "Balaústre", root, new Vector3(b.x, y + 0.5f, b.z), new Vector3(0.08f, 0.5f, 0.08f), "Madera", wood, keepCollider: false);
                }
                var rail = Prim(PrimitiveType.Cube, "Pasamanos", root, (start + end) * 0.5f + off + Vector3.up * 1f, new Vector3(0.08f, 0.08f, (end - start).magnitude), "Madera", wood);
                rail.transform.rotation = slope;
            }
            if (railLeft) Side(-1f);
            if (railRight) Side(1f);
            return end;
        }

        /// <summary>Barandilla recta horizontal (postes + pasamanos) sobre una superficie a altura a.y.</summary>
        static void RailLine(Transform parent, Vector3 a, Vector3 b, Color wood)
        {
            float len = Vector3.Distance(a, b);
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
            for (int i = 0; i <= posts; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)posts);
                Prim(PrimitiveType.Cube, "Balaústre", parent, new Vector3(p.x, a.y + 0.5f, p.z), new Vector3(0.1f, 1f, 0.1f), "Madera", wood, keepCollider: false);
            }
            var rail = Prim(PrimitiveType.Cube, "Pasamanos", parent, (a + b) * 0.5f + Vector3.up * 1f, new Vector3(0.1f, 0.1f, len + 0.1f), "Madera", wood);
            rail.transform.rotation = Quaternion.LookRotation((b - a).normalized);
        }

        /// <summary>Bloque de roca low poly (caras planas) con la cara superior plana en max.y.</summary>
        static void RockBlock(Transform parent, string name, Vector3 min, Vector3 max)
        {
            var rock = Mat("TerrenoRoca", new Color(0.56f, 0.51f, 0.46f));
            const int rings = 4;
            var corners = new[] { new Vector2(min.x, min.z), new Vector2(max.x, min.z), new Vector2(max.x, max.z), new Vector2(min.x, max.z) };
            // 8 puntos por anillo (esquinas + puntos medios) para que las caras se partan en facetas.
            var ring = new Vector3[rings + 1, 8];
            for (int k = 0; k <= rings; k++)
            {
                float t = k / (float)rings;
                float y = Mathf.Lerp(min.y, max.y, t);
                for (int s = 0; s < 8; s++)
                {
                    Vector2 a = corners[s / 2], b = corners[(s / 2 + 1) % 4];
                    var p = s % 2 == 0 ? a : (a + b) * 0.5f;
                    // Desorden en los anillos intermedios; arriba solo un poco, para que el borde siga recto.
                    float j = k == rings ? 0.08f : k == 0 ? 0f : 0.35f;
                    p += new Vector2(Hash(k * 13 + s, 7) - 0.5f, Hash(s * 7 + k, 19) - 0.5f) * 2f * j;
                    ring[k, s] = new Vector3(p.x, y + (k > 0 && k < rings ? (Hash(s, k) - 0.5f) * 0.8f : 0f), p.y);
                }
            }
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int v = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); }
            for (int k = 0; k < rings; k++)
            for (int s = 0; s < 8; s++)
            {
                int s2 = (s + 1) % 8;
                Tri(ring[k, s], ring[k + 1, s], ring[k + 1, s2]);
                Tri(ring[k, s], ring[k + 1, s2], ring[k, s2]);
            }
            var centre = (new Vector3(min.x, max.y, min.z) + new Vector3(max.x, max.y, max.z)) * 0.5f;
            for (int s = 0; s < 8; s++) Tri(ring[rings, s], centre, ring[rings, (s + 1) % 8]);

            var m = new Mesh { name = name.Replace(' ', '_') };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            MeshObject(name, parent, m, rock, true);
        }

        /// <summary>Tablón inclinado de a → b con collider propio (la superficie que se pisa).</summary>
        static void Plank(Transform parent, string name, Vector3 a, Vector3 b, float width, Color plank, Color wood, bool slats, bool visible = true)
        {
            var dir = b - a;
            var deck = Prim(PrimitiveType.Cube, name, parent, (a + b) * 0.5f - Vector3.up * 0.1f, new Vector3(width, 0.2f, dir.magnitude), "MaderaPiso", plank);
            deck.transform.rotation = Quaternion.LookRotation(dir.normalized);
            if (!visible) Object.DestroyImmediate(deck.GetComponent<MeshRenderer>());
            if (!slats) return;
            for (float d = 0.4f; d < dir.magnitude; d += 0.7f)
            {
                var p = a + dir.normalized * d + deck.transform.up * 0.03f;
                var slat = Prim(PrimitiveType.Cube, "Listón", parent, p, new Vector3(width, 0.06f, 0.12f), "Madera", wood, keepCollider: false);
                slat.transform.rotation = deck.transform.rotation;
            }
        }

        static void Post(Transform parent, Vector3 at, float topY, Color wood)
        {
            float bottom = GroundY(at.x, at.z) - 0.3f;
            if (topY - bottom < 0.2f) return;
            Prim(PrimitiveType.Cylinder, "Poste", parent, new Vector3(at.x, (topY + bottom) * 0.5f, at.z), new Vector3(0.22f, (topY - bottom) * 0.5f, 0.22f), "Madera", wood, keepCollider: false);
        }

        // ---------- Puentes ----------

        static void BuildBridges()
        {
            var parent = new GameObject("Puentes").transform;
            var wood = new Color(0.55f, 0.38f, 0.24f);
            var plank = new Color(0.66f, 0.48f, 0.3f);
            var roof = new Color(0.62f, 0.3f, 0.22f);

            Bridge(parent, "Puente techado", new Vector2(-30f, 17f), wood, plank, roof);
            Bridge(parent, "Puente de tablas", new Vector2(-31f, -11f), wood, plank, null);
        }

        static void Bridge(Transform parent, string name, Vector2 near, Color wood, Color plank, Color? roofColor)
        {
            int i = RiverIndexNear(near);
            var c = river[i];
            var flow = RiverDir(i);
            var across = new Vector3(flow.y, 0f, -flow.x); // perpendicular al río
            const float half = 5.2f, width = 2.6f;
            var bridge = new GameObject(name).transform;
            bridge.SetParent(parent);
            bridge.position = new Vector3(c.x, RiverWater, c.y);
            bridge.rotation = Quaternion.LookRotation(across);

            // Tablero arqueado (3 tramos) con su propio collider.
            Vector3 L(float x, float y, float z) => bridge.TransformPoint(new Vector3(x, y, z));
            float bankL = GroundY(L(0, 0, -half).x, L(0, 0, -half).z), bankR = GroundY(L(0, 0, half).x, L(0, 0, half).z);
            float mid = Mathf.Max(bankL, bankR) + 0.5f;
            Vector3 p0 = L(0, 0, -half), p3 = L(0, 0, half);
            p0.y = bankL + 0.02f; p3.y = bankR + 0.02f;
            Vector3 p1 = L(0, 0, -half * 0.35f), p2 = L(0, 0, half * 0.35f);
            p1.y = p2.y = mid;
            Plank(bridge, "Tablero", p0, p1, width, plank, wood, slats: true);
            Plank(bridge, "Tablero", p1, p2, width, plank, wood, slats: true);
            Plank(bridge, "Tablero", p2, p3, width, plank, wood, slats: true);

            // Barandillas.
            foreach (float sx in new[] { -width * 0.5f, width * 0.5f })
            {
                foreach (float z in new[] { -half * 0.7f, -half * 0.35f, 0f, half * 0.35f, half * 0.7f })
                {
                    var b = L(sx, 0, z);
                    float deckY = Mathf.Abs(z) <= half * 0.35f ? mid : Mathf.Lerp(mid, z < 0 ? bankL : bankR, (Mathf.Abs(z) - half * 0.35f) / (half * 0.65f));
                    var post = Prim(PrimitiveType.Cylinder, "Poste", bridge, new Vector3(b.x, deckY + 0.5f, b.z), new Vector3(0.12f, 0.5f, 0.12f), "Madera", wood, keepCollider: false);
                    if (roofColor.HasValue && Mathf.Abs(z) < 0.01f) post.SetActive(false);
                }
                var r0 = L(sx, 0, -half * 0.7f); r0.y = Mathf.Lerp(mid, bankL, 0.5f) + 1f;
                var r1 = L(sx, 0, -half * 0.35f); r1.y = mid + 1f;
                var r2 = L(sx, 0, half * 0.35f); r2.y = mid + 1f;
                var r3 = L(sx, 0, half * 0.7f); r3.y = Mathf.Lerp(mid, bankR, 0.5f) + 1f;
                foreach (var (u, v) in new[] { (r0, r1), (r1, r2), (r2, r3) })
                {
                    var rail = Prim(PrimitiveType.Cube, "Pasamanos", bridge, (u + v) * 0.5f, new Vector3(0.08f, 0.08f, (v - u).magnitude), "Madera", wood);
                    rail.transform.rotation = Quaternion.LookRotation((v - u).normalized);
                }
            }

            // Techo a dos aguas sobre el tramo central (el "paraguas" del boceto).
            if (roofColor.HasValue)
            {
                foreach (float sx in new[] { -width * 0.5f - 0.1f, width * 0.5f + 0.1f })
                foreach (float z in new[] { -half * 0.45f, half * 0.45f })
                {
                    var b = L(sx, 0, z);
                    Prim(PrimitiveType.Cylinder, "Columna", bridge, new Vector3(b.x, mid + 1.3f, b.z), new Vector3(0.18f, 1.3f, 0.18f), "Madera", wood, keepCollider: false);
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    var center = L(s * 0.95f, 0, 0); center.y = mid + 3f;
                    var slab = Prim(PrimitiveType.Cube, "Tejado", bridge, center, new Vector3(2.3f, 0.12f, half * 1.25f), "Techo", roofColor.Value, keepCollider: false);
                    slab.transform.rotation = bridge.rotation * Quaternion.Euler(0f, 0f, -s * 32f);
                }
            }
            Reserve(new Vector3(c.x, 0f, c.y), half + 1f);
        }
    }
}
