using SpecialtiesRush.Inventory;
using SpecialtiesRush.Player;
using SpecialtiesRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpecialtiesRush.Interaction
{
    /// <summary>Todo lo que el jugador puede usar con [E] o clic izquierdo.</summary>
    public interface IInteractable
    {
        /// <summary>Texto mostrado al apuntar, p. ej. "Recolectar Ramas secas". Null o vacío = no interactuable ahora.</summary>
        string GetPrompt(Interactor who);
        void Interact(Interactor who);
    }

    /// <summary>Lanza un rayo desde el centro de la cámara y activa el IInteractable apuntado.</summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        // Medido desde los ojos (1,65 m de pie): 4 m permite alcanzar objetos del suelo a ~3,6 m de los pies.
        // Con 3 m solo se llegaba a ~2,5 m y había que agacharse para acercar la cámara al suelo.
        [SerializeField] float range = 4f;
        [Tooltip("Radio de ayuda para apuntar a objetos pequeños (ramas, piedras) si el rayo fino no los toca.")]
        [SerializeField] float aimAssistRadius = 0.2f;
        [SerializeField] GridInventory backpack;

        IInteractable focused;
        PlayerController player;

        public GridInventory Backpack => backpack;
        public PlayerController Player => player;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            if (backpack == null) backpack = GetComponent<GridInventory>();
        }

        void Update()
        {
            if (player != null && player.InputLocked)
            {
                focused = null;
                Hud.Instance?.SetPrompt(null);
                return;
            }

            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            focused = FindTarget(ray);

            string prompt = focused?.GetPrompt(this);
            if (string.IsNullOrEmpty(prompt)) focused = null;
            Hud.Instance?.SetPrompt(focused != null ? $"[E] {prompt}" : null);

            bool pressed = (Keyboard.current?.eKey.wasPressedThisFrame ?? false)
                           || (Mouse.current?.leftButton.wasPressedThisFrame ?? false);
            // La E que acaba de cerrar una pantalla (p. ej. el crafteo) no debe volver a abrirla en el mismo frame.
            bool justClosedUi = (CraftingUI.Instance != null && CraftingUI.Instance.ClosedFrame == Time.frameCount)
                                || (SpecialtyBoardUI.Instance != null && SpecialtyBoardUI.Instance.ClosedFrame == Time.frameCount)
                                || Puzzles.PuzzleBase.LastClosedFrame == Time.frameCount;
            if (pressed && focused != null && !justClosedUi) focused.Interact(this);
        }

        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>
        /// Primero el rayo exacto; si no da con nada interactuable, prueba un rayo "grueso" para no exigir
        /// puntería perfecta con objetos pequeños. Nunca atraviesa paredes: solo cuenta lo que esté antes del primer
        /// obstáculo sólido que toca el rayo exacto. Se ignoran los colliders del propio jugador.
        /// </summary>
        IInteractable FindTarget(Ray ray)
        {
            float maxDist = range;
            int n = Physics.RaycastNonAlloc(ray, hits, range, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            IInteractable best = null;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform) || hits[i].distance >= nearest) continue;
                nearest = hits[i].distance;
                best = hits[i].collider.GetComponentInParent<IInteractable>();
            }
            if (best != null) return best;
            if (nearest < maxDist) maxDist = nearest + aimAssistRadius; // no mirar detrás de un obstáculo

            n = Physics.SphereCastNonAlloc(ray, aimAssistRadius, hits, maxDist, ~0, QueryTriggerInteraction.Ignore);
            nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform) || hits[i].distance >= nearest) continue;
                var target = hits[i].collider.GetComponentInParent<IInteractable>();
                if (target == null) continue;
                nearest = hits[i].distance;
                best = target;
            }
            return best;
        }
    }
}
