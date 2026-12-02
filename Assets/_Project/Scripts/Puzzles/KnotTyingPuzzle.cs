using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpecialtiesRush.Puzzles
{
    /// <summary>
    /// Nudos · requisito 3 "Atar 4 nudos básicos" (GDD §6.4). Cada nudo es un paso: llano, ballestrinque, as de guía y ocho.
    /// El jugador agarra el chicote (punto S) y lo arrastra con el ratón por los puntos de paso numerados en orden.
    /// Puntos azules: la cuerda pasa por ENCIMA. Puntos naranjas: pasa por DEBAJO (mantener Shift al cruzarlos).
    /// Saltarse el orden, cruzar por el lado equivocado o soltar antes de terminar devuelve la cuerda al inicio del nudo.
    /// Cada nudo tiene más puntos que el anterior (4 → 5 → 6 → 6).
    /// </summary>
    public class KnotTyingPuzzle : PuzzleBase
    {
        [SerializeField] Transform board;
        [Tooltip("Radio (m) para considerar que el chicote pasa por un punto.")]
        [SerializeField] float pointRadius = 0.035f;

        struct Waypoint
        {
            public Vector2 pos;
            public bool under;
            public Waypoint(float x, float z, bool under) { pos = new Vector2(x, z); this.under = under; }
        }

        class Knot
        {
            public string name, use;
            public Waypoint[] points;
            public bool post;
        }

        static readonly Vector2 Start = new(-0.38f, 0f);

        static readonly Knot[] Knots =
        {
            new() { name = "Nudo llano", use = "une dos cuerdas del mismo grosor.", points = new[]
                { new Waypoint(-0.24f, 0.06f, false), new Waypoint(-0.08f, -0.08f, true), new Waypoint(0.08f, 0.08f, false), new Waypoint(0.24f, -0.02f, true) } },
            new() { name = "Ballestrinque", use = "fija una cuerda a un poste o un árbol; se ajusta y se suelta fácil.", post = true, points = new[]
                { new Waypoint(-0.2f, 0f, false), new Waypoint(0f, 0.12f, true), new Waypoint(0.14f, 0f, false), new Waypoint(0f, -0.12f, true), new Waypoint(0.22f, 0.1f, false) } },
            new() { name = "As de guía", use = "hace un lazo fijo que no se cierra: rescate y amarres.", points = new[]
                { new Waypoint(-0.25f, -0.1f, false), new Waypoint(-0.1f, 0.05f, true), new Waypoint(0.05f, 0.15f, false), new Waypoint(0.15f, 0.02f, true), new Waypoint(0.05f, -0.1f, false), new Waypoint(0.25f, -0.05f, true) } },
            new() { name = "Nudo ocho", use = "hace de tope para que la cuerda no se escape de un agujero o polea.", points = new[]
                { new Waypoint(-0.2f, 0f, false), new Waypoint(-0.1f, 0.12f, true), new Waypoint(0.05f, 0f, false), new Waypoint(0.18f, -0.12f, true), new Waypoint(0.25f, 0.05f, false), new Waypoint(0.05f, 0.1f, true) } },
        };

        static readonly Color Over = new(0.35f, 0.65f, 1f), Under = new(1f, 0.6f, 0.25f), Done = new(0.55f, 0.9f, 0.45f);
        static readonly Color RopeColor = new(0.85f, 0.72f, 0.45f);

        readonly List<GameObject> markers = new();
        readonly List<Renderer> markerRenderers = new();
        GameObject startMarker, postObject;
        LineRenderer rope;
        Material overMat, underMat, doneMat, ropeMat, startMat;
        bool dragging;
        int next;
        readonly List<Vector3> path = new();
        float pulse;

        public override string Title => "Atar 4 nudos básicos";
        protected override int StepCount => Knots.Length;

        protected override string Instruction(int step)
        {
            if (step >= Knots.Length) return "";
            var k = Knots[step];
            return $"<b>{k.name}</b> ({k.points.Length} puntos). Arrastra el chicote desde <b>S</b> por los puntos en orden. " +
                   "Azul: por encima · Naranja: por debajo (mantén <b>Shift</b> al cruzarlo).";
        }

        protected override string Hint(int step) => "el siguiente punto parpadea; suelta el ratón solo al llegar al último.";

        public void ConfigureBoard(Transform b) => board = b;

        void Awake()
        {
            if (board == null) board = transform;
            overMat = MakeMaterial(Over);
            underMat = MakeMaterial(Under);
            doneMat = MakeMaterial(Done);
            ropeMat = MakeMaterial(RopeColor, unlit: true);
            startMat = MakeMaterial(new Color(0.95f, 0.45f, 0.3f));

            var go = new GameObject("Cuerda (chicote)");
            go.transform.SetParent(board, false);
            rope = go.AddComponent<LineRenderer>();
            rope.sharedMaterial = ropeMat;
            rope.widthMultiplier = 0.022f;
            rope.numCapVertices = 4;
            rope.numCornerVertices = 4;
            rope.useWorldSpace = true;
            rope.positionCount = 0;
        }

        Vector3 W(Vector2 p) => board.TransformPoint(new Vector3(p.x, 0.02f, p.y));

        protected override void OnStepBegin(int step)
        {
            ClearMarkers();
            dragging = false;
            next = 0;
            path.Clear();
            rope.positionCount = 0;
            if (step >= Knots.Length) return;
            var k = Knots[step];

            startMarker = Marker("S", W(Start), startMat, 0.04f);
            if (k.post)
            {
                postObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                postObject.name = "Poste";
                Destroy(postObject.GetComponent<Collider>());
                postObject.transform.SetParent(board, true);
                postObject.transform.position = W(Vector2.zero) + Vector3.up * 0.06f;
                postObject.transform.localScale = new Vector3(0.05f, 0.06f, 0.05f);
                postObject.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.45f, 0.3f, 0.18f));
            }
            for (int i = 0; i < k.points.Length; i++)
            {
                var wp = k.points[i];
                var m = Marker((i + 1).ToString(), W(wp.pos), wp.under ? underMat : overMat, 0.032f);
                markers.Add(m);
                markerRenderers.Add(m.GetComponent<Renderer>());
            }
        }

        GameObject Marker(string label, Vector3 pos, Material mat, float size)
        {
            var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = "Punto " + label;
            Destroy(m.GetComponent<Collider>());
            m.transform.SetParent(board, true);
            m.transform.position = pos;
            m.transform.localScale = Vector3.one * size;
            m.GetComponent<Renderer>().sharedMaterial = mat;

            var text = new GameObject("Número").AddComponent<TextMesh>();
            text.transform.SetParent(m.transform, true);
            text.transform.position = pos + Vector3.up * 0.035f;
            if (viewpoint != null) text.transform.rotation = Quaternion.LookRotation(text.transform.position - viewpoint.position);
            text.text = label;
            text.characterSize = 0.01f;
            text.fontSize = 64;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.font = UI.UiFactory.DefaultFont;
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            return m;
        }

        void ClearMarkers()
        {
            foreach (var m in markers) if (m != null) Destroy(m);
            markers.Clear();
            markerRenderers.Clear();
            if (startMarker != null) Destroy(startMarker);
            if (postObject != null) Destroy(postObject);
        }

        protected override void OnExitPuzzle()
        {
            dragging = false;
            rope.positionCount = 0;
        }

        protected override void OnPuzzleUpdate()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null || Step >= Knots.Length) return;
            var k = Knots[Step];

            // Pista: el siguiente punto parpadea.
            if (ShowHint && next < markerRenderers.Count)
            {
                pulse += Time.deltaTime * 8f;
                markers[next].transform.localScale = Vector3.one * (0.032f + 0.012f * Mathf.Abs(Mathf.Sin(pulse)));
            }

            if (!TipOnBoard(out var tip)) return;

            if (!dragging)
            {
                if (mouse.leftButton.wasPressedThisFrame && Vector3.Distance(tip, W(Start)) < pointRadius * 1.6f)
                {
                    dragging = true;
                    path.Clear();
                    path.Add(W(Start));
                }
                return;
            }

            if (!mouse.leftButton.isPressed)
            {
                dragging = false;
                StepFailed("Soltaste la cuerda antes de terminar el nudo: vuelve a empezar desde S.");
                return;
            }

            // ¿Pasa por algún punto?
            for (int i = 0; i < k.points.Length; i++)
            {
                if (i < next) continue;
                if (Vector2.Distance(new Vector2(tip.x, tip.z), new Vector2(W(k.points[i].pos).x, W(k.points[i].pos).z)) > pointRadius) continue;
                if (i != next) { dragging = false; StepFailed($"Te saltaste el orden: toca el punto {next + 1} antes que el {i + 1}."); return; }

                bool shift = kb != null && kb.shiftKey.isPressed;
                if (k.points[i].under != shift)
                {
                    dragging = false;
                    StepFailed(k.points[i].under ? "Por el punto naranja la cuerda pasa por DEBAJO: mantén Shift al cruzarlo."
                                                 : "Por el punto azul la cuerda pasa por ENCIMA: no mantengas Shift.");
                    return;
                }
                markerRenderers[i].sharedMaterial = doneMat;
                markers[i].transform.localScale = Vector3.one * 0.032f;
                path.Add(W(k.points[i].pos));
                next++;
                if (next >= k.points.Length)
                {
                    dragging = false;
                    DrawRope(null);
                    StepDone($"¡{k.name}! Sirve para lo siguiente: {k.use}");
                    return;
                }
                break;
            }
            DrawRope(tip);
        }

        bool TipOnBoard(out Vector3 tip)
        {
            var plane = new Plane(board.up, board.TransformPoint(new Vector3(0f, 0.02f, 0f)));
            var ray = MouseRay();
            if (plane.Raycast(ray, out float d)) { tip = ray.GetPoint(d); return true; }
            tip = default;
            return false;
        }

        void DrawRope(Vector3? tip)
        {
            int n = path.Count + (tip.HasValue ? 1 : 0);
            rope.positionCount = n;
            for (int i = 0; i < path.Count; i++) rope.SetPosition(i, path[i] + Vector3.up * 0.005f);
            if (tip.HasValue) rope.SetPosition(n - 1, tip.Value + Vector3.up * 0.005f);
        }
    }
}
