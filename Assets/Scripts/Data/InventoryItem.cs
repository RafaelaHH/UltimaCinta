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
        public string KeyInstruction => displayName switch
        {
            "KEY_UPPER" => "Pulsa E en la puerta de acceso al primer piso.",
            "KEY_BASEMENT" => "Pulsa E en la puerta de acceso al sótano.",
            _ => ""
        };
        public string MapLabel => kind switch
        {
            InventoryItemKind.CameraBattery => "batería",
            InventoryItemKind.SanityPills => "pastillas de cordura",
            InventoryItemKind.CameraTape => "cinta",
            _ => Label
        };
        public GameObject VisualPrefab => visualPrefab;
        public InventoryItemKind Kind => kind;
    }
}
