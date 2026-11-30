using UltimaCinta.Ghost;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    public sealed class ArchiveTuningDial : MonoBehaviour, IInteractable
    {
        [Range(0,2)] public int channel;
        public Transform wheel;
        private GhostWorldController world;
        private int shown = -1;
        private void Start()
        {
            world = FindAnyObjectByType<GhostWorldController>();
            if (world) world.RegisterTuningDesk();
        }
        public string Prompt => world ? $"E — Canal {channel+1} · posición {world.Dial(channel)} · cuenta pulsos audibles o parejas" : "";
        public bool Interact(GameObject player)
        {
            if (!world || !player || player.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead) return false;
            world.TurnDial(channel);
            return true;
        }
        private void Update()
        {
            if (!world || !wheel) return;
            int value = world.Dial(channel);
            if (value == shown) return;
            wheel.localRotation = Quaternion.Euler(0f, value*90f, 0f);
            shown = value;
        }
    }
}
