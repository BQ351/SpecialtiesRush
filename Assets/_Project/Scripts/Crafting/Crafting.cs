using System;
using System.Collections.Generic;
using SpecialtiesRush.Inventory;
using UnityEngine;

namespace SpecialtiesRush.Crafting
{
    /// <summary>Recetas desbloqueadas durante la partida (las especialidades llaman a Unlock).</summary>
    public static class RecipeBook
    {
        static readonly HashSet<string> unlocked = new();

        public static event Action<RecipeData> Unlocked;

        public static bool IsUnlocked(RecipeData recipe) => recipe != null && (recipe.unlockedByDefault || unlocked.Contains(recipe.id));

        public static void Unlock(RecipeData recipe)
        {
            if (recipe != null && unlocked.Add(recipe.id)) Unlocked?.Invoke(recipe);
        }

        /// <summary>Ids desbloqueados (para el guardado).</summary>
        public static IEnumerable<string> UnlockedIds => unlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => unlocked.Clear();
    }

    /// <summary>Reglas de fabricación: comprobar, consumir ingredientes y entregar el resultado.</summary>
    public static class Crafter
    {
        /// <summary>Se lanza cada vez que se fabrica algo (el SpecialtyManager lo escucha).</summary>
        public static event Action<RecipeData> Crafted;

        public enum Status { Ready, Locked, MissingIngredients, AlreadyUpgraded }

        public static Status Check(RecipeData recipe, GridInventory backpack)
        {
            if (!RecipeBook.IsUnlocked(recipe)) return Status.Locked;
            if (recipe.backpackUpgrade.x > 0 && backpack.Width >= recipe.backpackUpgrade.x && backpack.Height >= recipe.backpackUpgrade.y)
                return Status.AlreadyUpgraded;
            foreach (var ing in recipe.ingredients)
                if (ing.item == null || !backpack.Has(ing.item, ing.count)) return Status.MissingIngredients;
            return Status.Ready;
        }

        /// <summary>
        /// Fabrica la receta. Consume los ingredientes y añade el resultado; si el resultado no cabe en la
        /// mochila, devuelve los ingredientes y falla (nunca se pierde nada). Devuelve un mensaje para el jugador.
        /// </summary>
        public static bool TryCraft(RecipeData recipe, GridInventory backpack, out string message)
        {
            var status = Check(recipe, backpack);
            if (status != Status.Ready)
            {
                message = status switch
                {
                    Status.Locked => "Receta bloqueada",
                    Status.AlreadyUpgraded => "Tu mochila ya es de ese tamaño",
                    _ => "Te faltan materiales",
                };
                return false;
            }

            foreach (var ing in recipe.ingredients) backpack.Remove(ing.item, ing.count);

            if (recipe.backpackUpgrade.x > 0)
            {
                if (!backpack.TryResize(recipe.backpackUpgrade.x, recipe.backpackUpgrade.y))
                {
                    Refund(recipe, backpack);
                    message = "No se pudo ampliar la mochila";
                    return false;
                }
                message = $"¡Mochila ampliada a {recipe.backpackUpgrade.x}×{recipe.backpackUpgrade.y}!";
                Crafted?.Invoke(recipe);
                return true;
            }

            int left = backpack.Add(recipe.result, recipe.resultCount);
            if (left > 0)
            {
                if (left < recipe.resultCount) backpack.Remove(recipe.result, recipe.resultCount - left);
                Refund(recipe, backpack);
                message = "No cabe en la mochila: haz espacio primero";
                return false;
            }

            message = recipe.resultCount > 1 ? $"+{recipe.resultCount} {recipe.result.displayName}" : $"Fabricaste: {recipe.result.displayName}";
            Crafted?.Invoke(recipe);
            return true;
        }

        static void Refund(RecipeData recipe, GridInventory backpack)
        {
            foreach (var ing in recipe.ingredients)
            {
                int lost = backpack.Add(ing.item, ing.count);
                if (lost > 0) Debug.LogWarning($"[SpecialtiesRush] No cupo al devolver {lost} {ing.item.displayName}");
            }
        }
    }
}
