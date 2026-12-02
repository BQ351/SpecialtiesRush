using System;
using SpecialtiesRush.Items;
using UnityEngine;

namespace SpecialtiesRush.Crafting
{
    public enum CraftingStationType
    {
        MesaDeTrabajo,
        Fogata
    }

    /// <summary>Receta: ingredientes de la mochila → resultado, en una estación concreta (GDD §5.4 y §6.3).</summary>
    [CreateAssetMenu(menuName = "Specialties Rush/Receta", fileName = "Receta_")]
    public class RecipeData : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemData item;
            [Min(1)] public int count;
        }

        public string id;
        public ItemData result;
        [Min(1)] public int resultCount = 1;
        public Ingredient[] ingredients = Array.Empty<Ingredient>();
        public CraftingStationType station = CraftingStationType.MesaDeTrabajo;

        [Header("Desbloqueo")]
        [Tooltip("Disponible desde el principio. Si no, la desbloquea una especialidad (RecipeBook.Unlock).")]
        public bool unlockedByDefault = true;
        [Tooltip("Texto que se muestra mientras está bloqueada, p. ej. \"Recompensa de Nudos\".")]
        public string unlockHint;

        [Header("Fabricación")]
        [Tooltip("Duración de la animación corta de crafteo (GDD: 1–2 s).")]
        [Min(0f)] public float craftSeconds = 1.2f;
        [Tooltip("Si es mayor que cero, en vez de dar un objeto amplía la mochila a este tamaño (mochila de campaña).")]
        public Vector2Int backpackUpgrade;

        public string DisplayName => result != null ? result.displayName : name;
    }
}
