using System;
using SpecialtiesRush.Crafting;
using SpecialtiesRush.Items;
using UnityEngine;

namespace SpecialtiesRush.Specialties
{
    /// <summary>Tipo de requisito (GDD §5.5 y §6.2): solo informativo, para la lista y el tablero.</summary>
    public enum RequirementType { Crafteo, Conocimiento, Fisico, Entorno, Almacenamiento, Recoleccion }

    /// <summary>Cómo se cumple un requisito.</summary>
    public enum CompletionRule
    {
        /// <summary>Fabricar <c>count</c> unidades de <c>item</c> en una estación.</summary>
        CraftItem,
        /// <summary>Tener a la vez en la mochila todos los <c>items</c> (con sus cantidades).</summary>
        HaveItems,
        /// <summary>Lo completa un puzle o un objeto del mundo llamando a SpecialtyManager.ReportEvent(eventKey).</summary>
        Event
    }

    public enum Medal { None = 0, Bronce = 1, Plata = 2, Oro = 3 }

    [Serializable]
    public struct ItemCount
    {
        public ItemData item;
        [Min(1)] public int count;
    }

    [Serializable]
    public class Requirement
    {
        public string title;
        public RequirementType type;
        [TextArea] public string detail;

        [Header("Rush (segundos reales)")]
        public float gold = 60f;
        public float silver = 100f;
        public float bronze = 160f;

        [Header("Cómo se cumple")]
        public CompletionRule rule;
        public ItemData item;
        [Min(1)] public int count = 1;
        public ItemCount[] items = Array.Empty<ItemCount>();
        public string eventKey;

        [Header("Cuándo empieza el cronómetro")]
        [Tooltip("Empieza en cuanto este requisito pasa a ser el actual.")]
        public bool startImmediately;
        [Tooltip("...o al conseguir alguno de estos objetos (p. ej. la primera fibra).")]
        public ItemData[] startItems = Array.Empty<ItemData>();
        [Tooltip("...o al abrir una estación de crafteo (requisitos de crafteo).")]
        public bool startOnCraftingStation;
        [Tooltip("...o cuando un puzle llama a SpecialtyManager.ReportStart(startEventKey).")]
        public string startEventKey;

        public Medal MedalFor(float seconds) => seconds <= gold ? Medal.Oro : seconds <= silver ? Medal.Plata : Medal.Bronce;
    }

    /// <summary>Especialidad del Club de Conquistadores adaptada al juego (GDD §6.2).</summary>
    [CreateAssetMenu(menuName = "Specialties Rush/Especialidad", fileName = "Especialidad_")]
    public class SpecialtyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public string category;
        public Color categoryColor = Color.white;
        [Tooltip("Clase en la que se cursa (para la investidura).")]
        public string playerClass = "Amigo";
        [Tooltip("Especialidad que hay que completar antes (opcional).")]
        public SpecialtyData prerequisite;
        public Requirement[] requirements = Array.Empty<Requirement>();

        [Header("Recompensas")]
        [Tooltip("Recetas que se desbloquean al aceptar (p. ej. la bolsa de muestras para Árboles).")]
        public RecipeData[] recipesOnAccept = Array.Empty<RecipeData>();
        [Tooltip("Recetas que se desbloquean al completar.")]
        public RecipeData[] recipesOnComplete = Array.Empty<RecipeData>();
        [TextArea] public string rewardText;
    }
}
