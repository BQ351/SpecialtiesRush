using SpecialtiesRush.Interaction;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Specialties
{
    /// <summary>Tablero del Campamento (plaza): con [E] abre la lista de especialidades para aceptarlas.</summary>
    public class SpecialtyBoard : MonoBehaviour, IInteractable
    {
        public string GetPrompt(Interactor who) => "Ver el Tablero del Campamento";

        public void Interact(Interactor who) => SpecialtyBoardUI.Instance?.Open(transform);
    }
}
