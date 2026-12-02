using System.Collections;
using SpecialtiesRush.Player;
using SpecialtiesRush.Specialties;
using SpecialtiesRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpecialtiesRush.Puzzles
{
    /// <summary>
    /// Base de los puzles de mesa (GDD §6.4): la cámara se acerca a un punto de vista, aparece el cursor, el puzle se
    /// juega en pasos en orden; un error solo reinicia el paso actual y tras 2 errores se muestra una pista.
    /// Esc sale sin perder los pasos superados. Avisa al SpecialtyManager al empezar (ReportStart) y al terminar
    /// el último paso (ReportEvent) con la clave del requisito.
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        [SerializeField] protected Transform viewpoint;
        [Tooltip("Clave del requisito (Requirement.eventKey), p. ej. \"nudos.partes\".")]
        [SerializeField] string requirementKey;

        public static PuzzleBase Active { get; private set; }
        public static bool AnyActive => Active != null;
        public static int LastClosedFrame { get; private set; } = -1;

        public string Key => requirementKey;
        public abstract string Title { get; }
        protected abstract int StepCount { get; }
        protected abstract string Instruction(int step);
        protected virtual string Hint(int step) => null;
        protected virtual void OnEnterPuzzle() { }
        protected virtual void OnExitPuzzle() { }
        protected virtual void OnStepBegin(int step) { }
        protected virtual void OnPuzzleUpdate() { }

        protected Camera Cam { get; private set; }
        protected int Step { get; private set; }
        protected int Errors { get; private set; }
        protected bool Finished { get; private set; }

        PlayerController player;
        Vector3 savedLocalPos;
        Quaternion savedLocalRot;
        int openedFrame;

        public void Configure(string key, Transform view)
        {
            requirementKey = key;
            viewpoint = view;
        }

        public void Enter(PlayerController who)
        {
            if (AnyActive || who == null) return;
            player = who;
            Cam = player.CameraPivot != null ? player.CameraPivot.GetComponent<Camera>() : Camera.main;
            if (Cam == null) Cam = Camera.main;

            var t = Cam.transform;
            savedLocalPos = t.localPosition;
            savedLocalRot = t.localRotation;
            player.InputLocked = true;
            player.CameraOverride = true;
            if (viewpoint != null) t.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);

            Active = this;
            openedFrame = Time.frameCount;
            Hud.Instance?.SetCrosshairVisible(false);
            SpecialtyManager.Instance?.ReportStart(requirementKey);
            OnEnterPuzzle();
            OnStepBegin(Step);
            RefreshInstruction();
        }

        public void Exit()
        {
            if (Active != this) return;
            StopAllCoroutines();
            OnExitPuzzle();
            if (Cam != null)
            {
                Cam.transform.localPosition = savedLocalPos;
                Cam.transform.localRotation = savedLocalRot;
            }
            if (player != null)
            {
                player.CameraOverride = false;
                player.InputLocked = false;
            }
            Hud.Instance?.SetPuzzle(null, null);
            Hud.Instance?.SetCrosshairVisible(true);
            Active = null;
            LastClosedFrame = Time.frameCount;
        }

        protected virtual void Update()
        {
            if (Active != this) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && Time.frameCount != openedFrame)
            {
                Exit();
                return;
            }
            if (!Finished) OnPuzzleUpdate();
        }

        /// <summary>El paso actual se superó.</summary>
        protected void StepDone(string message = null)
        {
            if (!string.IsNullOrEmpty(message)) Hud.Instance?.Toast(message, 2.5f);
            Step++;
            Errors = 0;
            if (Step >= StepCount)
            {
                Finished = true;
                SpecialtyManager.Instance?.ReportEvent(requirementKey);
                Hud.Instance?.SetPuzzle(Title, "<color=#9BE27F>¡Completado!</color>");
                StartCoroutine(ExitSoon());
                return;
            }
            OnStepBegin(Step);
            RefreshInstruction();
        }

        /// <summary>Error en el paso actual: se reinicia solo ese paso.</summary>
        protected void StepFailed(string reason)
        {
            Errors++;
            Hud.Instance?.Toast(reason, 2.5f);
            OnStepBegin(Step);
            RefreshInstruction();
        }

        protected bool ShowHint => Errors >= 2;

        protected void RefreshInstruction()
        {
            string text = $"Paso {Mathf.Min(Step + 1, StepCount)}/{StepCount}: {Instruction(Step)}";
            var hint = ShowHint ? Hint(Step) : null;
            if (!string.IsNullOrEmpty(hint)) text += $"\n<color=#FFC250>Pista: {hint}</color>";
            text += "\n<size=15><color=#FFFFFF80>Esc para salir (no pierdes lo avanzado)</color></size>";
            Hud.Instance?.SetPuzzle(Title, text);
        }

        IEnumerator ExitSoon()
        {
            yield return new WaitForSeconds(1.5f);
            Exit();
        }

        protected Ray MouseRay()
        {
            var mouse = Mouse.current;
            var pos = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            return Cam.ScreenPointToRay(pos);
        }

        protected static Material MakeMaterial(Color color, bool unlit = false)
        {
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            return m;
        }
    }
}
