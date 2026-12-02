using UnityEngine;

namespace SpecialtiesRush.Items
{
    /// <summary>Definición de un objeto: recurso, herramienta o material crafteado.</summary>
    [CreateAssetMenu(menuName = "Specialties Rush/Item", fileName = "Item_")]
    public class ItemData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("Color de relleno mientras no haya icono.")]
        public Color color = Color.white;

        [Header("Forma en la mochila (casillas)")]
        [Min(1)] public int width = 1;
        [Min(1)] public int height = 1;

        [Min(1)] public int maxStack = 1;
        public bool isTool;
    }
}
