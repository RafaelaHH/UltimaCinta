using System.Collections.Generic;
using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UltimaCinta.Interaction
{
    public sealed class VanFieldBoard : MonoBehaviour, IInteractable
    {
        private static readonly string[] FloorNames = { "Sótano", "Planta baja", "Primer piso", "Desván" };
        private static readonly char[] FloorPrefixes = { 'B', 'G', 'U', 'A' };
        private readonly List<(string Name, Bounds Bounds)> _rooms = new();
        private VanSupplyInteractable _van;
        private GameObject _viewer;
        private int _floor = 1;

        public string Prompt => "E — tablero de investigación";

        internal static void Create(Transform cabin, Vector3 position, VanSupplyInteractable van)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Tablero · planos y suministros";
            panel.transform.SetParent(cabin, false);
            panel.transform.localPosition = position;
            panel.transform.localScale = new Vector3(0.09f, 0.75f, 0.85f);
            panel.GetComponent<Renderer>().sharedMaterial = VanCabinBuilder.CabinColor(0.10f, 0.15f, 0.17f);
            panel.GetComponent<BoxCollider>().isTrigger = true;
            panel.AddComponent<VanFieldBoard>()._van = van;

            var header = new GameObject("Rótulo del tablero", typeof(TextMesh));
            header.transform.SetParent(cabin, false);
            header.transform.SetLocalPositionAndRotation(position + Vector3.right * 0.055f, Quaternion.Euler(0f, -90f, 0f));
            var text = header.GetComponent<TextMesh>();
            text.text = "OPERACIONES\nPLANOS · EQUIPO";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 48;
            text.characterSize = 0.045f;
            text.color = new Color(0.88f, 0.74f, 0.46f);
        }

        public bool Interact(GameObject player)
        {
            if (player == null || !_van.ContainsInvestigator(player.transform.position)) return false;
            _viewer = _viewer == player ? null : player;
            if (_viewer != null && _rooms.Count == 0) CacheRooms();
            return true;
        }

        private void Update()
        {
            if (_viewer == null) return;
            if (!_van.ContainsInvestigator(_viewer.transform.position) || Keyboard.current?.mKey.wasPressedThisFrame == true)
                _viewer = null;
            else if (Keyboard.current?.tabKey.wasPressedThisFrame == true)
                _floor = (_floor + 1) % FloorNames.Length;
        }

        private void CacheRooms()
        {
            foreach (var collider in FindObjectsByType<BoxCollider>())
            {
                if (collider.name != "Floor" || collider.gameObject.scene != _van.gameObject.scene) continue;
                var room = collider.transform.parent;
                if (room == null || room.name.Length < 3 || room.name[1] != '-') continue;
                _rooms.Add((room.name, collider.bounds));
            }
        }

        private void OnGUI()
        {
            if (_viewer == null) return;
            var width = Mathf.Min(780f, Screen.width - 32f);
            var height = Mathf.Min(440f, Screen.height - 32f);
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            var color = GUI.color;
            GUI.color = new Color(0.07f, 0.10f, 0.11f, 0.98f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.BeginGroup(panel);
            GUI.Label(new Rect(20f, 14f, width - 40f, 25f), $"{FloorNames[_floor]}   ·   Tab: cambiar planta   ·   M: cerrar");
            DrawMap(new Rect(20f, 48f, width * 0.53f - 30f, height - 125f));
            DrawTeam(new Rect(20f, height - 66f, width * 0.55f, 52f));
            GUILayout.BeginArea(new Rect(width * 0.54f, 47f, width * 0.44f, height - 58f));
            GUILayout.Label("EXISTENCIAS");
            for (var index = 0; index < _van.Supplies.Count; index += 2)
            {
                GUILayout.BeginHorizontal();
                DrawStock(_van.Supplies[index]);
                if (index + 1 < _van.Supplies.Count) DrawStock(_van.Supplies[index + 1]);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
            GUI.EndGroup();
            GUI.color = color;
        }

        private void DrawMap(Rect area)
        {
            var prefix = FloorPrefixes[_floor];
            var bounds = default(Bounds);
            var found = false;
            foreach (var room in _rooms)
            {
                if (room.Name[0] != prefix) continue;
                if (found) bounds.Encapsulate(room.Bounds);
                else { bounds = room.Bounds; found = true; }
            }
            if (!found) return;

            var scale = Mathf.Min(area.width / bounds.size.x, area.height / bounds.size.z);
            foreach (var room in _rooms)
            {
                if (room.Name[0] != prefix) continue;
                var rect = new Rect(area.x + (room.Bounds.min.x - bounds.min.x) * scale,
                    area.y + (bounds.max.z - room.Bounds.max.z) * scale,
                    room.Bounds.size.x * scale - 1f, room.Bounds.size.z * scale - 1f);
                GUI.color = new Color(0.25f, 0.32f, 0.32f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (rect.width >= 31f && rect.height >= 16f)
                    GUI.Label(new Rect(rect.x + 2f, rect.y, rect.width, 20f), room.Name);
            }
        }

        private void DrawTeam(Rect area)
        {
            GUILayout.BeginArea(area);
            GUILayout.Label("INVESTIGADORES · CORDURA");
            GUILayout.BeginHorizontal();
            var online = false;
            foreach (var avatar in NetworkPlayerAvatar.ActivePlayers)
            {
                if (avatar == null || !avatar.IsNetworkStarted || !avatar.Object.IsValid ||
                    avatar.Object.NetworkTypeId.IsSceneObject) continue;
                online = true;
                var state = avatar.IsDead ? "caído" : $"{avatar.Sanity:0}%";
                GUILayout.Label($"{avatar.Object.StateAuthority.PlayerId} · {state}");
            }
            if (!online && _viewer.TryGetComponent<SanityController>(out var sanity))
                GUILayout.Label(sanity.IsDead ? "Caído" : $"{sanity.Value:0}%");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static void DrawStock(PickupInteractable pickup)
        {
            var text = pickup == null ? "Agotado" : $"{pickup.Item.DisplayName} · {pickup.RemainingStock}";
            GUILayout.Label(text, GUILayout.Width(137f));
        }
    }
}
