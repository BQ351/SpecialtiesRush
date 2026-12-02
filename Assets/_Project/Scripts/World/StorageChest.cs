using SpecialtiesRush.Interaction;
using SpecialtiesRush.Inventory;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.World
{
    /// <summary>Baúl de la cabaña: almacenamiento grande pero fijo. Abre la mochila y el baúl lado a lado.</summary>
    [RequireComponent(typeof(GridInventory))]
    public class StorageChest : MonoBehaviour, IInteractable
    {
        GridInventory inventory;

        void Awake() => inventory = GetComponent<GridInventory>();

        public string GetPrompt(Interactor who) => $"Abrir {inventory.DisplayName}";

        public void Interact(Interactor who) => InventoryUI.Instance?.Open(inventory, transform);
    }
}
