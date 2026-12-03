using UnityEngine;
namespace UltimaCinta.Data
{
    public enum InventoryItemKind { Generic, SanityPills, CameraBattery, CameraTape }

    [CreateAssetMenu(menuName="UltimaCinta/Inventory Item", fileName="InventoryItem")]
    public sealed class InventoryItem : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private GameObject visualPrefab;
        [SerializeField] private InventoryItemKind kind;
        public string DisplayName => displayName;
        public bool IsProgressionKey => displayName is "KEY_UPPER" or "KEY_BASEMENT";
        public string Label => displayName switch
        {
            "KEY_UPPER" => "Llave del primer piso",
            "KEY_BASEMENT" => "Llave del sótano",
            _ => displayName
        };
        public GameObject VisualPrefab => visualPrefab;
        public InventoryItemKind Kind => kind;
    }
}
