using SpecialtiesRush.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Puzles de la semana 2. Por ahora: la Mesa de nudos (zona Recreativa, borde oeste de la plaza, mirando al río)
    /// con "Partes de la cuerda" (nudos.partes) y "Atar 4 nudos básicos" (nudos.cuatro).
    /// </summary>
    public static partial class CampSceneBuilder
    {
        static void AttachKnotTable()
        {
            if (Object.FindAnyObjectByType<PuzzleTable>() != null) { Debug.Log("[SpecialtiesRush] La mesa de nudos ya está en la escena."); return; }

            var at = GroundAt(-22f, 3f);
            var toPlaza = -at; toPlaza.y = 0f; toPlaza.Normalize();
            var right = Vector3.Cross(Vector3.up, toPlaza);

            var root = new GameObject("Mesa de nudos");
            Undo.RegisterCreatedObjectUndo(root, "Mesa de nudos");
            root.transform.position = at;

            var tableAsset = Load(Woods + "Models/Props/Furniture/Table_01_a.fbx") ?? tableModel;
            float top = at.y + 0.85f;
            if (tableAsset != null)
            {
                float yaw = Quaternion.LookRotation(toPlaza).eulerAngles.y; // largo de la mesa perpendicular a la plaza
                var table = Model(tableAsset, root.transform, at, yaw, Col.Box, fitHeight: 0.85f);
                var tb = Bounds(table);
                if (Mathf.Max(tb.size.x, tb.size.z) > 2.2f)
                {
                    float k = 2f / Mathf.Max(tb.size.x, tb.size.z);
                    table.transform.localScale = new Vector3(k, 1f, k);
                    tb = Bounds(table);
                }
                top = tb.max.y;
            }

            Transform Spot(string name, Vector3 center)
            {
                var t = new GameObject(name).transform;
                t.SetParent(root.transform, true);
                t.position = center;
                t.rotation = Quaternion.LookRotation(-toPlaza); // +x del puzle va hacia la izquierda del jugador... y se lee de frente
                return t;
            }
            Transform View(string name, Vector3 target)
            {
                var v = new GameObject(name).transform;
                v.SetParent(root.transform, true);
                v.position = target + toPlaza * 0.55f + Vector3.up * 0.62f;
                v.rotation = Quaternion.LookRotation(target - v.position);
                return v;
            }

            // Cuerda para "Partes de la cuerda" (mitad izquierda de la mesa vista desde la plaza).
            var ropeCenter = new Vector3(at.x, top, at.z) + right * 0.45f;
            var ropeRoot = Spot("Cuerda de estudio", ropeCenter);
            ropeRoot.rotation = Quaternion.LookRotation(toPlaza, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);
            var partsGo = new GameObject("Puzle: Partes de la cuerda");
            partsGo.transform.SetParent(root.transform, false);
            var parts = partsGo.AddComponent<RopePartsPuzzle>();
            parts.Configure("nudos.partes", View("Vista: Partes de la cuerda", ropeCenter));
            parts.ConfigureRope(ropeRoot);

            // Tablero de puntos para "Atar 4 nudos" (mitad derecha).
            var boardCenter = new Vector3(at.x, top, at.z) - right * 0.45f;
            var board = Spot("Tablero de nudos", boardCenter);
            board.rotation = Quaternion.LookRotation(toPlaza, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);
            var plank = Prim(PrimitiveType.Cube, "Tabla", board, Vector3.zero, Vector3.one, "MaderaPiso", new Color(0.72f, 0.56f, 0.36f), keepCollider: false);
            plank.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            plank.transform.localRotation = Quaternion.identity;
            plank.transform.localScale = new Vector3(0.95f, 0.016f, 0.45f);
            var knotsGo = new GameObject("Puzle: Atar 4 nudos");
            knotsGo.transform.SetParent(root.transform, false);
            var knots = knotsGo.AddComponent<KnotTyingPuzzle>();
            knots.Configure("nudos.cuatro", View("Vista: Atar 4 nudos", boardCenter));
            knots.ConfigureBoard(board);

            var table2 = root.AddComponent<PuzzleTable>();
            table2.Configure("Mesa de nudos", "Nudos", new PuzzleBase[] { parts, knots });
            // Sin collider propio en la raíz: el de la mesa basta para el [E] y no tapa la cuerda al hacer clic en ella.

            Sign(root.transform, "Mesa de nudos", at + toPlaza * 1.6f + right * 1.4f, new Color(0.95f, 0.6f, 0.2f));
            Reserve(at, 2.5f);
            Debug.Log($"[SpecialtiesRush] Mesa de nudos colocada en {at}.");
        }

        [MenuItem("Specialties Rush/Añadir puzles de Nudos a la escena abierta")]
        public static void AddKnotPuzzlesToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SpecialtiesRush] Sal de Play primero."); return; }
            rng = new System.Random(17);
            LoadLibrary();
            Physics.SyncTransforms();
            AttachKnotTable();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
