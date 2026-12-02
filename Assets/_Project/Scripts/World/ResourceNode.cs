using System.Collections;
using SpecialtiesRush.Interaction;
using SpecialtiesRush.Items;
using SpecialtiesRush.UI;
using UnityEngine;

namespace SpecialtiesRush.World
{
    /// <summary>
    /// Fuente de recursos (ramas caídas, piedras, arbustos de fibra...). Da unidades hasta agotarse
    /// y reaparece tras <see cref="respawnSeconds"/>. Con respawnSeconds &lt;= 0 no reaparece (objetos únicos).
    /// </summary>
    public class ResourceNode : MonoBehaviour, IInteractable
    {
        [SerializeField] ItemData item;
        [SerializeField, Min(1)] int unitsPerGather = 1;
        [SerializeField, Min(1)] int totalUnits = 3;
        [SerializeField] float respawnSeconds = 90f;
        [SerializeField] ItemData requiredTool;
        [SerializeField] string verb = "Recolectar";

        int remaining;
        bool depleted;
        Renderer[] renderers;
        Collider[] colliders;

        public void Configure(ItemData item, int perGather, int total, float respawn, ItemData tool = null, string verb = "Recolectar")
        {
            this.item = item;
            unitsPerGather = perGather;
            totalUnits = total;
            respawnSeconds = respawn;
            requiredTool = tool;
            this.verb = verb;
        }

        void Awake()
        {
            remaining = totalUnits;
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
        }

        public string GetPrompt(Interactor who)
        {
            if (depleted || item == null) return null;
            if (requiredTool != null && !who.Backpack.Has(requiredTool))
                return $"{verb} {item.displayName} (necesitas {requiredTool.displayName})";
            return $"{verb} {item.displayName}";
        }

        public void Interact(Interactor who)
        {
            if (depleted || item == null) return;
            if (requiredTool != null && !who.Backpack.Has(requiredTool))
            {
                Hud.Instance?.Toast($"Necesitas {requiredTool.displayName}");
                return;
            }

            int want = Mathf.Min(unitsPerGather, remaining);
            int left = who.Backpack.Add(item, want);
            int got = want - left;
            if (got == 0)
            {
                Hud.Instance?.Toast("La mochila está llena");
                return;
            }

            remaining -= got;
            Hud.Instance?.Toast(left > 0
                ? $"+{got} {item.displayName} (la mochila está llena)"
                : $"+{got} {item.displayName}");

            if (remaining <= 0) Deplete();
        }

        void Deplete()
        {
            depleted = true;
            SetVisible(false);
            if (respawnSeconds > 0f) StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(respawnSeconds);
            remaining = totalUnits;
            depleted = false;
            SetVisible(true);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in renderers) r.enabled = visible;
            foreach (var c in colliders) c.enabled = visible;
        }
    }
}
