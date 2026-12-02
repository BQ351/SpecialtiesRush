using SpecialtiesRush.Interaction;
using SpecialtiesRush.Specialties;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Puzzles
{
    /// <summary>
    /// Mesa con uno o varios puzles (p. ej. la mesa de nudos: "Partes de la cuerda" y "Atar 4 nudos").
    /// Con [E] abre el puzle cuya clave coincide con el requisito actual de la especialidad activa.
    /// </summary>
    public class PuzzleTable : MonoBehaviour, IInteractable
    {
        [SerializeField] string displayName = "Mesa de nudos";
        [SerializeField] string specialtyName = "Nudos";
        [SerializeField] PuzzleBase[] puzzles;

        public void Configure(string name, string specialty, PuzzleBase[] list)
        {
            displayName = name;
            specialtyName = specialty;
            puzzles = list;
        }

        PuzzleBase Pick()
        {
            var req = SpecialtyManager.Instance != null ? SpecialtyManager.Instance.CurrentRequirement : null;
            if (req == null || puzzles == null) return null;
            foreach (var p in puzzles) if (p != null && p.Key == req.eventKey) return p;
            return null;
        }

        public string GetPrompt(Interactor who)
        {
            if (PuzzleBase.AnyActive) return null;
            var p = Pick();
            return p != null ? $"{displayName}: {p.Title}" : $"{displayName} (se usa en la especialidad {specialtyName})";
        }

        public void Interact(Interactor who)
        {
            var p = Pick();
            if (p != null) p.Enter(who.Player);
            else Hud.Instance?.Toast($"Acepta {specialtyName} en el Tablero del Campamento y llega al requisito de esta mesa.", 3f);
        }
    }
}
