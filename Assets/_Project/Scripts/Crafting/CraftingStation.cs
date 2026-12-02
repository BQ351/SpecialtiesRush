using System.Collections.Generic;
using SpecialtiesRush.Interaction;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.Crafting
{
    /// <summary>Estación de crafteo (mesa de trabajo, fogata...). Con [E] abre la pantalla de recetas.</summary>
    public class CraftingStation : MonoBehaviour, IInteractable
    {
        [SerializeField] string displayName = "Mesa de trabajo";
        [SerializeField] CraftingStationType type = CraftingStationType.MesaDeTrabajo;
        [SerializeField] RecipeData[] recipes;

        public string DisplayName => displayName;
        public CraftingStationType Type => type;
        public IReadOnlyList<RecipeData> Recipes => recipes;

        public void Configure(string name, CraftingStationType stationType, RecipeData[] stationRecipes)
        {
            displayName = name;
            type = stationType;
            recipes = stationRecipes;
        }

        public string GetPrompt(Interactor who) => $"Usar {displayName}";

        public void Interact(Interactor who) => CraftingUI.Instance?.Open(this, who);
    }
}
