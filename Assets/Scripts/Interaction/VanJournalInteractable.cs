using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    public sealed class VanJournalInteractable : MonoBehaviour, IInteractable
    {
        public string Prompt => "E — abrir diario de campo";

        internal static void Create(Transform parent, Vector3 position, InventoryItem model)
        {
            var book = new GameObject("Diario de campo");
            book.transform.SetParent(parent, false);
            book.transform.localPosition = position;
            var visual = ItemVisualFactory.CreateVisual(model, book.transform, 0.28f);
            if (visual != null)
            {
                var bounds = ItemVisualFactory.GetVisualBounds(visual);
                book.transform.position += Vector3.up * bounds.extents.y;
            }

            var trigger = book.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.30f, 0.15f, 0.30f);
            book.AddComponent<VanJournalInteractable>();
        }

        public bool Interact(GameObject player) =>
            player != null && player.TryGetComponent<GhostJournal>(out var journal) && journal.OpenFromVan();
    }
}
