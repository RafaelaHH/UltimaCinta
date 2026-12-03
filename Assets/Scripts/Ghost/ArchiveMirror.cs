using UnityEngine;
using UltimaCinta.Interaction;

namespace UltimaCinta.Ghost
{
    public sealed class ArchiveMirror : MonoBehaviour, IInteractable
    {
        private GhostWorldController world;
        private void Start()
        {
            world = FindAnyObjectByType<GhostWorldController>();
            if (GetComponentInChildren<Collider>()) return;
            var mesh = GetComponentInChildren<Renderer>();
            if (!mesh) return;
            var hit = mesh.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = mesh.localBounds.center;
            hit.size = mesh.localBounds.size;
        }

        public string Prompt => world && world.Awakened ? "E · Examinar el reflejo" : "";
        public bool Interact(GameObject player)
        {
            if (!player || !world || !world.Awakened || !world.CurrentType) return false;
            if ((world.CurrentType.Behavior & GhostBehavior.DoesNotAppearInMirrors) != 0)
            {
                player.GetComponent<UltimaCinta.Player.PlayerInventory>()?.ShowMessage("El espejo está vacío. Algo respira detrás.");
                return true;
            }
            var film = player.GetComponent<ArchiveCinematic>();
            if (!film) return false;
            film.PlayAt(transform, false);
            return true;
        }
    }
}
