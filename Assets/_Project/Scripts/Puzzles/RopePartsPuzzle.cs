using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpecialtiesRush.Puzzles
{
    /// <summary>
    /// Nudos · requisito 2 "Partes de la cuerda" (GDD §6.4): una cuerda sobre la mesa; el jugador hace clic en la parte
    /// que se pide: 1) chicote, 2) firme, 3) seno. Acertar pinta la parte y muestra su nombre; fallar repite el paso.
    /// La cuerda se genera al empezar, como segmentos de cilindro con collider para poder señalarlos.
    /// </summary>
    public class RopePartsPuzzle : PuzzleBase
    {
        public enum Part { Chicote, Firme, Seno }

        [SerializeField] Transform ropeRoot;

        static readonly Part[] Order = { Part.Chicote, Part.Firme, Part.Seno };
        static readonly Color RopeColor = new(0.8f, 0.68f, 0.45f);
        static readonly Color[] PartColors = { new(0.95f, 0.45f, 0.3f), new(0.35f, 0.6f, 0.95f), new(0.5f, 0.85f, 0.4f) };

        readonly Dictionary<Part, List<Renderer>> segments = new();
        readonly List<GameObject> labels = new();
        Material ropeMat;
        readonly Material[] partMats = new Material[3];
        float pulse;

        public override string Title => "Partes de la cuerda";
        protected override int StepCount => Order.Length;

        protected override string Instruction(int step) => step >= Order.Length ? "" : Order[step] switch
        {
            Part.Chicote => "haz clic en el <b>chicote</b>: el extremo libre, el que \"trabaja\" al hacer el nudo.",
            Part.Firme => "haz clic en el <b>firme</b>: la parte larga y fija de la cuerda, la que no se mueve.",
            _ => "haz clic en el <b>seno</b>: la curva que forma la cuerda al doblarla sobre sí misma.",
        };

        protected override string Hint(int step) => "la parte correcta parpadea en la cuerda.";

        public void ConfigureRope(Transform root) => ropeRoot = root;

        void Awake()
        {
            ropeMat = MakeMaterial(RopeColor);
            for (int i = 0; i < 3; i++) partMats[i] = MakeMaterial(PartColors[i]);
            BuildRope();
        }

        /// <summary>Cuerda en forma de "J": firme largo, seno en curva y chicote corto de vuelta.</summary>
        void BuildRope()
        {
            if (ropeRoot == null) ropeRoot = transform;
            var firme = new List<Vector3>();
            for (int i = 0; i <= 6; i++) firme.Add(new Vector3(Mathf.Lerp(-0.55f, 0.05f, i / 6f), 0f, -0.1f));
            var seno = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(-90f, 90f, i / 8f) * Mathf.Deg2Rad;
                seno.Add(new Vector3(0.05f + Mathf.Cos(a) * 0.1f, 0f, Mathf.Sin(a) * 0.1f));
            }
            var chicote = new List<Vector3>();
            for (int i = 0; i <= 3; i++) chicote.Add(new Vector3(Mathf.Lerp(0.05f, -0.22f, i / 3f), 0f, 0.1f));

            AddSegments(Part.Firme, firme);
            AddSegments(Part.Seno, seno);
            AddSegments(Part.Chicote, chicote);
        }

        void AddSegments(Part part, List<Vector3> points)
        {
            segments[part] = new List<Renderer>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                var a = ropeRoot.TransformPoint(points[i]);
                var b = ropeRoot.TransformPoint(points[i + 1]);
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = $"Cuerda ({part})";
                seg.transform.SetParent(ropeRoot, true);
                seg.transform.position = (a + b) * 0.5f + Vector3.up * 0.018f;
                seg.transform.up = (b - a).normalized;
                seg.transform.localScale = new Vector3(0.032f, Vector3.Distance(a, b) * 0.55f, 0.032f);
                var r = seg.GetComponent<Renderer>();
                r.sharedMaterial = ropeMat;
                seg.AddComponent<RopePartTag>().part = part;
                segments[part].Add(r);
            }
        }

        protected override void OnEnterPuzzle()
        {
            for (int i = 0; i < Step && i < Order.Length; i++) Paint(Order[i], true);
        }

        protected override void OnExitPuzzle() => SetPulse(false);

        protected override void OnStepBegin(int step) => SetPulse(false);

        protected override void OnPuzzleUpdate()
        {
            if (ShowHint && Step < Order.Length)
            {
                pulse += Time.deltaTime * 6f;
                bool on = Mathf.Sin(pulse) > 0f;
                foreach (var r in segments[Order[Step]]) r.sharedMaterial = on ? partMats[(int)Order[Step]] : ropeMat;
            }

            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (!Physics.Raycast(MouseRay(), out var hit, 5f)) return;
            var tag = hit.collider.GetComponent<RopePartTag>();
            if (tag == null) return;

            var wanted = Order[Step];
            if (tag.part == wanted)
            {
                Paint(wanted, true);
                StepDone($"¡Correcto! Eso es el {Name(wanted)}.");
            }
            else StepFailed($"Eso es el {Name(tag.part)}, no el {Name(wanted)}.");
        }

        void SetPulse(bool on)
        {
            pulse = 0f;
            for (int i = Step; i < Order.Length; i++)
                foreach (var r in segments[Order[i]]) r.sharedMaterial = ropeMat;
        }

        void Paint(Part part, bool withLabel)
        {
            foreach (var r in segments[part]) r.sharedMaterial = partMats[(int)part];
            if (!withLabel || labels.Exists(l => l.name == "Etiqueta " + part)) return;
            var mid = segments[part][segments[part].Count / 2].transform.position;
            var text = new GameObject("Etiqueta " + part).AddComponent<TextMesh>();
            text.transform.SetParent(ropeRoot, true);
            text.transform.position = mid + Vector3.up * 0.06f;
            if (viewpoint != null) text.transform.rotation = Quaternion.LookRotation(text.transform.position - viewpoint.position);
            text.text = Name(part);
            text.characterSize = 0.012f;
            text.fontSize = 64;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = PartColors[(int)part];
            text.font = UI.UiFactory.DefaultFont;
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            labels.Add(text.gameObject);
        }

        static string Name(Part p) => p == Part.Chicote ? "chicote" : p == Part.Firme ? "firme" : "seno";
    }
}
