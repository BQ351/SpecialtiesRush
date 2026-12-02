using SpecialtiesRush.Interaction;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Camp
{
    /// <summary>
    /// Libro de guardia junto a la fogata: desde las 21:00 el jugador se reporta aquí y se va a dormir a su carpa.
    /// Antes de esa hora explica cuándo podrá hacerlo.
    /// </summary>
    public class CampfireReport : MonoBehaviour, IInteractable
    {
        public string GetPrompt(Interactor who)
        {
            var clock = CampClock.Instance;
            if (clock == null || clock.Sleeping || clock.CampOver) return null;
            return clock.CanReport ? "Reportarse en la fogata y dormir" : $"Libro de guardia (reportarse desde las {clock.ReportFromHour:00}:00)";
        }

        public void Interact(Interactor who)
        {
            var clock = CampClock.Instance;
            if (clock == null) return;
            if (!clock.TryReport())
                Hud.Instance?.Toast($"Aún es temprano: repórtate a partir de las {clock.ReportFromHour:00}:00. Aprovecha para avanzar en tus especialidades.", 3.5f);
        }
    }
}
