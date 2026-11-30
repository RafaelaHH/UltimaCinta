using UnityEngine;
using UltimaCinta.Data;
namespace UltimaCinta.Interaction
{
    [DisallowMultipleComponent]
    public sealed class RitualCircleInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private RitualController ritualController;
        public string Prompt => ritualController != null ? ritualController.CirclePrompt : "";
        public void Configure(RitualController controller) => ritualController = controller;
        public bool Interact(GameObject interactor) => ritualController != null && ritualController.TryPlace(interactor);
    }
}
