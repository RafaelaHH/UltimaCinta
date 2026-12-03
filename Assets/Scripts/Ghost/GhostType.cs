using System.Collections.Generic;
using UltimaCinta.Data;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    [CreateAssetMenu(fileName = "GhostType", menuName = "UltimaCinta/Ghost Type")]
    public sealed class GhostType : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(0f)] private float movementSpeed;
        [SerializeField] private GhostEvidence[] evidences = new GhostEvidence[0];
        [SerializeField] private GhostBehavior behavior;
        [SerializeField] private InventoryItem[] ritualItems = new InventoryItem[0];
        [SerializeField] private GameObject ghostPrefab;
        [SerializeField] private UltimaCinta.Data.GhostSoundProfile soundProfile;

        private Texture2D portrait;
        private Texture2D silhouette;
        public Texture2D Silhouette => silhouette ? silhouette : silhouette = Resources.Load<Texture2D>("Retratos/" + soundProfile + "-silueta");
        private Texture2D faceSheet;
        internal Texture2D FaceSheet => faceSheet ? faceSheet : faceSheet = Resources.Load<Texture2D>("Retratos/" + soundProfile + "-susto");
        public Texture2D Portrait => portrait ? portrait : portrait = Resources.Load<Texture2D>("Retratos/" + soundProfile);
        public string DisplayName => displayName;
        public float MovementSpeed => movementSpeed;
        public IReadOnlyList<GhostEvidence> Evidences => evidences;
        public GhostBehavior Behavior => behavior;
        public IReadOnlyList<InventoryItem> RitualItems => ritualItems;
        public GameObject GhostPrefab => ghostPrefab;
        public UltimaCinta.Data.GhostSoundProfile SoundProfile => soundProfile;
    }
}
