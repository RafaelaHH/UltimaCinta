using System.Collections.Generic;
using UnityEngine;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.UI
{
    internal sealed class FieldMinimap : MonoBehaviour
    {
        private readonly List<(string name, Bounds box)> rooms = new();
        private readonly Dictionary<char, Bounds> floors = new();
        private PickupInteractable[] supplies;
        private char[] supplyFloors;
        private readonly List<NetworkDroppedItem> dropped = new();
        private void OnEnable() => NetworkDroppedItem.NetworkItemSpawned += TrackDrop;
        private void OnDisable() => NetworkDroppedItem.NetworkItemSpawned -= TrackDrop;
        private void TrackDrop(NetworkDroppedItem item)
        {
            if (item && !dropped.Contains(item)) dropped.Add(item);
        }
        private EvidenceTerminal[] sites;
        private ArchiveInscription[] letters;
        private readonly string[] letterRooms = new string[ArchiveInscription.Symbols.Length];
        private readonly HashSet<string> highlightedRooms = new();
        private NetworkPlayerAvatar avatar;
        private GhostWorldController world;
        private GUIStyle label, footer;
        private Texture2D arrow, targetDot;
        private static string LevelName(char level) => level switch
        {
            'U' => "Primer piso", 'B' => "Sótano", 'A' => "Desván", _ => "Planta baja"
        };
        private static Texture2D MakeIcon(bool player)
        {
            const int size = 24;
            var icon = new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float dx=x-11.5f, dy=y-11.5f;
                float radius=dx*dx+dy*dy;
                bool inside=player ? dy>=-8 && dy<=11 && Mathf.Abs(dx)<(12-dy)*.49f &&
                    dy> -4-Mathf.Abs(dx)*.52f : radius<119 && radius>20;
                if (inside) pixels[y*size+x]=player ? Color.white : new Color(.12f,.55f,1f);
            }
            icon.SetPixels32(pixels);
            icon.Apply(false,true);
            return icon;
        }
        private void OnDestroy()
        {
            if (arrow) Destroy(arrow);
            if (targetDot) Destroy(targetDot);
        }
        private PlayerInventory inventory;
        private TapeObjectives objectives;
        private static readonly Color DestinationColor = new Color(.74f,.27f,.91f);
        private readonly List<(Vector3 position, string name, bool optional)> markers = new();
        private readonly List<string> names = new();
        private char floor = 'G';
        private void Start()
        {
            objectives = GetComponent<TapeObjectives>();
            inventory = GetComponent<PlayerInventory>();
            avatar = GetComponent<NetworkPlayerAvatar>();
            world = FindAnyObjectByType<GhostWorldController>();
        }
        private void Cache()
        {
            foreach (var tile in FindObjectsByType<BoxCollider>())
            {
                var zone = tile.transform.parent;
                if (tile.name != "Floor" || !zone || zone.name.Length < 3 || zone.name[1] != '-') continue;
                char level = zone.name[0];
                var b = tile.bounds;
                rooms.Add((zone.name,b));
                if (floors.TryGetValue(level,out var old)) { old.Encapsulate(b); floors[level] = old; }
                else floors[level] = b;
            }
            supplies = FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include);
            supplyFloors = new char[supplies.Length];
            for (int i=0;i<supplies.Length;i++) supplyFloors[i]=FloorAt(supplies[i].transform.position);
            foreach (var drop in FindObjectsByType<NetworkDroppedItem>()) TrackDrop(drop);
            sites=FindObjectsByType<EvidenceTerminal>();
            letters=FindObjectsByType<ArchiveInscription>();
            foreach (var note in letters)
                if (note && !note.seal) letterRooms[note.symbol] = world.IndoorMap.RoomAt(note.transform.position)?.name;
            // Include the vehicle and its stock in the ground floor extent.
            var van = FindAnyObjectByType<VanSupplyInteractable>();
            if (van && floors.TryGetValue('G',out var ground))
            {
                ground.Encapsulate(van.transform.position);
                foreach (var item in supplies)
                    if (item && van.ContainsInvestigator(item.transform.position)) ground.Encapsulate(item.transform.position);
                floors['G'] = ground;
            }
        }
        private char FloorAt(Vector3 point)
        {
            var zone = world.IndoorMap.RoomAt(point);
            return zone && zone.name.Length > 0 ? zone.name[0] : 'G';
        }
        private void OnGUI()
        {
            if (!world || !world.UsesTapeInvestigation || (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer) ||
                Event.current.type != EventType.Repaint) return;
            if (supplies == null) Cache();
            var position = transform.position;
            var zone = world.IndoorMap.RoomAt(position);
            if (zone && zone.name.Length > 1) floor = zone.name[0];
            else floor = 'G';
            if (!floors.TryGetValue(floor,out var limits)) return;
            if (!arrow) arrow=MakeIcon(true);
            if (!targetDot) targetDot=MakeIcon(false);
            float w = Mathf.Clamp(Screen.width * .23f, 164, 290);
            var panel = new Rect(Screen.width-w-12,58,w,w*.74f+80);
            var saved = GUI.color;
            var depth = GUI.depth;
            GUI.depth = -5;
            void Fill(Rect rect, Color color) { GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); }
            Fill(panel,new Color(.035f,.052f,.054f,.94f));
            float k = Mathf.Min((panel.width-16)/limits.size.x,(panel.height-127)/limits.size.z);
            Vector2 Project(Vector3 v) => new Vector2(panel.center.x+(v.x-limits.center.x)*k,
                panel.center.y-35-(v.z-limits.center.z)*k);
            label ??= new GUIStyle(GUI.skin.label) { fontSize=11, alignment=TextAnchor.MiddleCenter, wordWrap=false, clipping=TextClipping.Clip };
            GUI.color=Color.white;
            GUI.Label(new Rect(panel.x,panel.y,w,20),"Estás en " + (zone ? FieldRoomGuide.Name(zone.name) + " · " + LevelName(floor) : "camioneta / exterior"),label);
            EvidenceTerminal goal = null;
            bool recovering = world.TapeStage == 2 && world.CurrentType;
            GhostEvidence? requested = recovering ? world.TraceDestination : world.InvestigationTarget;
            if (requested is GhostEvidence target)
                foreach (var station in sites)
                    if (station && station.Evidence==target) { goal=station; break; }
            char goalFloor=goal ? FloorAt(goal.transform.position) : floor;
            var destination = recovering || !objectives ? null : objectives.SignalRoom;
            string goalHint = goal ? (recovering ? "E · Examina el escondite " + TapeTrace.Place(goal.Evidence)
                : EvidenceTerminal.Guide(goal.Evidence)) : "";
            if (!destination && goal) destination = world.IndoorMap.RoomAt(goal.transform.position);
            char destinationFloor = destination ? destination.name[0] : floor;
            highlightedRooms.Clear();
            if (destination) highlightedRooms.Add(destination.name);
            else if (!goal && (world.TapeStage >= 3 || world.Possessed))
            {
                for (int i = 0; i < letterRooms.Length; i++)
                {
                    bool needed = world.PairsPending ? world.PairUses(i) : (world.ReadPages & (1 << i)) == 0;
                    if (needed && letterRooms[i] != null) highlightedRooms.Add(letterRooms[i]);
                }
            }
            foreach (var room in rooms)
            {
                if (room.name[0]!=floor) continue;
                var center=Project(room.box.center);
                var size=new Vector2(room.box.size.x*k,room.box.size.z*k);
                var rect=new Rect(center-size*.5f,size-Vector2.one);
                Fill(rect,highlightedRooms.Contains(room.name) ? DestinationColor : zone && room.name==zone.name ? new Color(.26f,.48f,.45f) : new Color(.2f,.27f,.29f));
                if(rect.width>room.name.Length*6 && rect.height>13) { GUI.color=Color.white; GUI.Label(rect,room.name.Substring(2),label); }
            }
            Vector3 nearest = default;
            float best = float.PositiveInfinity;
            string place = "";
            markers.Clear();
            names.Clear();
            void Dot(Vector3 point, string action, bool optional=false)
            {
                markers.Add((point, action, optional));
                float distance = (point-position).sqrMagnitude;
                if (distance < best) { nearest = point; best = distance; }
                var xy=Project(point);
                GUI.color=new Color(1,.81f,.33f);
                GUI.Label(new Rect(xy.x-5,xy.y-7,10,14),"●",label);
            }
            for (int i=0;i<supplies.Length;i++)
            {
                var item=supplies[i];
                if (item && item.Item && item.MapVisible && supplyFloors[i]==floor &&
                    !(item.Item.IsProgressionKey && inventory && inventory.ContainsItem(item.Item.DisplayName)))
                    Dot(item.transform.position,item.Item.MapLabel, item.Item.Kind != UltimaCinta.Data.InventoryItemKind.Generic);
            }
            for (int i=dropped.Count-1;i>=0;i--)
            {
                var item=dropped[i];
                if (!item) { dropped.RemoveAt(i); continue; }
                if (item.MapVisible && FloorAt(item.transform.position)==floor) Dot(item.transform.position,item.MapLabel);
            }
            if (world.TapeStage>=3 || world.Possessed)
                foreach(var note in letters)
                    if (note && !note.seal && (world.ReadPages & (1 << note.symbol))==0 && FloorAt(note.transform.position)==floor)
                        Dot(note.transform.position,"carta " + ArchiveInscription.Symbols[note.symbol]);
            GUI.color=Color.white;
            if (goal && goalFloor==floor)
            {
                var dot=Project(goal.transform.position);
                GUI.DrawTexture(new Rect(dot.x-9,dot.y-9,18,18),targetDot);
            }
            var you=Project(position);
            var arrowRect=new Rect(you.x-6,you.y-6,12,12);
            var oldMatrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(transform.eulerAngles.y,you);
            GUI.DrawTexture(arrowRect,arrow);
            GUI.matrix=oldMatrix;
            GUI.Label(new Rect(panel.x+3,panel.yMax-91,w-6,19), highlightedRooms.Count > 0 ?
                "Morado · destino     Flecha · tú" : "Flecha · tú     Amarillo · objetos",label);
            footer ??= new GUIStyle(label) { wordWrap=true };
            bool optional = true;
            foreach (var marker in markers)
            {
                if ((Project(nearest)-Project(marker.position)).sqrMagnitude > 16f) continue;
                if (!names.Contains(marker.name)) names.Add(marker.name);
                optional &= marker.optional;
            }
            if (names.Count > 0)
            {
                var targetRoom = world.IndoorMap.RoomAt(nearest);
                place = targetRoom ? FieldRoomGuide.Name(targetRoom.name) : "Camioneta / exterior";
            }
            string action = names.Count == 0 ? "Sin objetos pendientes en esta planta." :
                place + (optional ? " · Suministros opcionales" : "") + "\n" +
                (names[0].StartsWith("carta ") ? "Lee con E: " : "Recoge con E: ") + string.Join(", ", names) + ".";
            if (zone && inventory && zone.name == "G-EST" && inventory.ContainsItem("KEY_UPPER"))
                action += " Usa la llave en el acceso al primer piso.";
            if (zone && inventory && zone.name == "U-D1" && inventory.ContainsItem("KEY_BASEMENT"))
                action += " Usa la llave en el acceso al sótano.";
            if (goal)
            {
                action = "Punto azul · " + goalHint;
                if (goalFloor!=floor) action += "\nObjetivo en " + LevelName(goalFloor) + ".";
                else action += "\nAcércate al objeto para investigarlo.";
            }
            float insetWidth = 0;
            if (destination)
            {
                string roomName = FieldRoomGuide.Name(destination.name);
                action = (zone == destination ? "Estás en el destino" : "Ve a " + roomName) + " · " + LevelName(destinationFloor);
                if (goal) action += "\nPunto azul · " + goalHint;
                else if (zone == destination) action += "\nActiva la visión nocturna [N].";
                if (destinationFloor != floor && floors.TryGetValue(destinationFloor,out var otherFloor))
                {
                    insetWidth = panel.width*.36f;
                    var mini = new Rect(panel.xMax-insetWidth-4,panel.yMax-64,insetWidth,58);
                    float scale = Mathf.Min(mini.width/otherFloor.size.x,mini.height/otherFloor.size.z);
                    foreach (var tile in rooms)
                    {
                        if (tile.name[0]!=destinationFloor) continue;
                        var bounds=tile.box;
                        Fill(new Rect(mini.center.x+(bounds.min.x-otherFloor.center.x)*scale,
                            mini.center.y-(bounds.max.z-otherFloor.center.z)*scale,
                            Mathf.Max(1,bounds.size.x*scale-1),Mathf.Max(1,bounds.size.z*scale-1)),
                            tile.name==destination.name ? DestinationColor : new Color(.2f,.27f,.29f));
                    }
                }
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(panel.x+4,panel.yMax-70,w-insetWidth-8,69),action,footer);
            GUI.color=saved;
            GUI.depth=depth;
        }
    }
}
