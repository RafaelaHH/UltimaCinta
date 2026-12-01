#if UNITY_EDITOR
using System;
using System.IO;
using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    public static class UltimaCintaVanStockSetup
    {
        private const string MansionPath = "Assets/Scenes/Mansion_Generated.unity";
        private const string ConfigPath = "Assets/Scripts/Data/GameConfig.asset";
        private const string KeyItems = "Assets/Generated/KeyItems/";
        private const string RitualItems = "Assets/Scripts/Data/RitualItems";

        [MenuItem("Tools/UltimaCinta/V2/Configurar camioneta")]
        public static void Prepare()
        {
            var scene = SceneManager.GetSceneByPath(MansionPath);
            var openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(MansionPath, OpenSceneMode.Additive);
            try
            {
                var van = Array.Find(Object.FindObjectsByType<VanSupplyInteractable>(FindObjectsInactive.Include),
                    candidate => candidate.gameObject.scene == scene);
                if (van == null) throw new InvalidOperationException("Falta Camioneta_Equipo en Mansion_Generated.");
                Configure(van);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("No se pudo guardar Mansion_Generated.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (openedHere && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
            }
        }

        internal static int Configure(VanSupplyInteractable van)
        {
            var config = van.Config != null ? van.Config : AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null) throw new InvalidOperationException("Falta GameConfig para la camioneta.");
            var atmosphere = config.Atmosphere;
            var scene = van.gameObject.scene;
            var stock = van.transform.Find("Suministros V2");
            if (stock == null)
            {
                stock = new GameObject("Suministros V2").transform;
                stock.SetParent(van.transform, false);
            }

            var ritualGuids = AssetDatabase.FindAssets("t:InventoryItem", new[] { RitualItems });
            var ritualPaths = Array.ConvertAll(ritualGuids, AssetDatabase.GUIDToAssetPath);
            Array.Sort(ritualPaths, StringComparer.Ordinal);
            if (ritualPaths.Length != 11) throw new InvalidOperationException("El catálogo debe contener los once objetos rituales.");

            foreach (var pickup in Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include))
                if (pickup.gameObject.scene == scene && !pickup.transform.IsChildOf(stock) && !IsHouseKey(pickup))
                    Object.DestroyImmediate(pickup.gameObject);

            foreach (var name in new[] { "camcorder", "linterna", "medidoremf", "termometro", "librodeescritura" })
                Add(stock, LoadItem(KeyItems + name + ".asset"), atmosphere.VanToolStock);
            Add(stock, LoadItem(KeyItems + "bateria.asset"), atmosphere.VanBatteryStock);
            var tape = LoadItem(KeyItems + "cinta.asset");
            var tapeData = new SerializedObject(tape);
            tapeData.FindProperty("kind").intValue = (int)InventoryItemKind.CameraTape;
            tapeData.ApplyModifiedPropertiesWithoutUndo();
            Add(stock, tape, atmosphere.VanTapeStock);
            Add(stock, LoadItem(KeyItems + "pastillas.asset"), atmosphere.VanPillsStock);
            Add(stock, LoadItem(KeyItems + "fuse.asset"), 1);
            foreach (var key in stock.GetComponentsInChildren<PickupInteractable>(true))
                if (IsHouseKey(key)) Object.DestroyImmediate(key.gameObject);
            PlaceHouseKey(scene, "G-EST", "KEY_UPPER");
            PlaceHouseKey(scene, "U-D1", "KEY_BASEMENT");
            foreach (var clock in Object.FindObjectsByType<NightClock>(FindObjectsInactive.Include))
                if (clock.gameObject.scene == scene) RequireHouseKeys(clock);
            foreach (var path in ritualPaths) Add(stock, LoadItem(path), 1);

            van.ConfigureSharedStock(config, LoadItem(KeyItems + "diario.asset"));
            EditorUtility.SetDirty(van);
            foreach (var ritual in Object.FindObjectsByType<RitualController>(FindObjectsInactive.Include))
            {
                if (ritual.gameObject.scene != scene) continue;
                var properties = new SerializedObject(ritual);
                properties.FindProperty("useVanStock").boolValue = true;
                properties.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"V2-02 camioneta: {stock.childCount} grupos de equipo y dos llaves en cajoneras de la casa.", van);
            return stock.childCount;
        }

        internal static void RequireHouseKeys(NightClock clock)
        {
            var properties = new SerializedObject(clock);
            properties.FindProperty("requireHouseKeys").boolValue = true;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool IsHouseKey(PickupInteractable pickup) =>
            pickup.Item != null && (pickup.Item.DisplayName == "KEY_UPPER" || pickup.Item.DisplayName == "KEY_BASEMENT");

        private static void PlaceHouseKey(Scene scene, string roomName, string keyId)
        {
            Transform room = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                room = Array.Find(root.GetComponentsInChildren<Transform>(true), t => t.name == roomName);
                if (room != null) break;
            }
            var floor = room?.Find("Floor")?.GetComponent<BoxCollider>();
            if (floor == null) throw new InvalidOperationException($"Falta el piso de {roomName}.");

            var cabinet = room.Find("Cajonera de madera");
            var hideouts = keyId == "KEY_BASEMENT" ? room.GetComponentsInChildren<HideoutInteractable>(true) :
                Array.Empty<HideoutInteractable>();
            var position = FindCabinetPosition(floor.bounds, cabinet, hideouts);
            if (cabinet == null)
            {
                cabinet = new GameObject("Cajonera de madera").transform;
                cabinet.SetParent(room, false);
                CreateCabinetPart(cabinet, "Armazón", new Vector3(0f, 0.39f, 0f), new Vector3(0.76f, 0.78f, 0.46f), true);
                for (var drawer = 0; drawer < 3; drawer++)
                {
                    var height = 0.17f + drawer * 0.22f;
                    CreateCabinetPart(cabinet, "Frente de cajón", new Vector3(0f, height, 0.24f), new Vector3(0.68f, 0.18f, 0.045f), false);
                    CreateCabinetPart(cabinet, "Tirador", new Vector3(0f, height, 0.275f), new Vector3(0.14f, 0.032f, 0.023f), false);
                }
            }

            cabinet.position = position;
            cabinet.rotation = Quaternion.Euler(0f, position.z > floor.bounds.center.z ? 180f : 0f, 0f);
            var pickup = Add(cabinet, LoadItem(KeyItems + keyId + ".asset"), 1);
            pickup.transform.localPosition = new Vector3(0.13f, 0.91f, 0.04f);
            pickup.transform.localScale = Vector3.one * 0.58f;
            var interaction = pickup.GetComponent<BoxCollider>();
            interaction.size = new Vector3(0.5f, 0.32f, 0.5f);
        }

        private static Vector3 FindCabinetPosition(Bounds floor, Transform cabinet, HideoutInteractable[] hideouts)
        {
            Physics.SyncTransforms();
            foreach (var offset in new[] { 0.65f, 1.15f, 1.65f, 2.15f, 2.65f, 3.15f })
            {
                foreach (var x in new[] { floor.min.x + offset, floor.max.x - offset })
                foreach (var z in new[] { floor.min.z + 0.58f, floor.max.z - 0.58f, floor.center.z })
                {
                    var center = new Vector3(x, floor.max.y + 0.4f, z);
                    if (x < floor.min.x + 0.45f || x > floor.max.x - 0.45f) continue;
                    var nearHideout = Array.Exists(hideouts, hideout =>
                    {
                        if (!hideout.IsUnderBed || !hideout.TryGetComponent<Collider>(out var volume)) return false;
                        var bounds = volume.bounds;
                        var atBedHeight = new Vector3(x, bounds.center.y, z);
                        return bounds.SqrDistance(atBedHeight) < 1.35f * 1.35f;
                    });
                    if (nearHideout) continue;
                    var overlapping = Physics.OverlapBox(center, new Vector3(0.41f, 0.36f, 0.33f),
                        Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                    if (!Array.Exists(overlapping, collider => cabinet == null || !collider.transform.IsChildOf(cabinet)))
                        return new Vector3(x, floor.max.y, z);
                }
            }
            throw new InvalidOperationException("No hay espacio libre sobre el piso para la cajonera.");
        }

        private static void CreateCabinetPart(Transform parent, string name, Vector3 position, Vector3 size, bool solid)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var materialName = name == "Tirador" ? "Mansion_Frame" : "Mansion_Door";
            part.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>($"Assets/Generated/MansionMaterials/{materialName}.mat");
            if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        private static InventoryItem LoadItem(string path) =>
            AssetDatabase.LoadAssetAtPath<InventoryItem>(path) ??
            throw new FileNotFoundException("Inventario de camioneta incompleto.", path);

        internal static PickupInteractable Add(Transform parent, InventoryItem item, int quantity, NightAct act = NightAct.Arrival)
        {
            var name = $"Stock · {item.DisplayName}";
            var root = parent.Find(name)?.gameObject;
            if (root == null)
            {
                root = new GameObject(name);
                root.transform.SetParent(parent, false);
                root.AddComponent<BoxCollider>().isTrigger = true;
                var identity = root.AddComponent<NetworkObject>();
                identity.Flags |= NetworkObjectFlags.MasterClientObject;
                identity.Flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                root.AddComponent<PickupInteractable>();
            }
            var pickup = root.GetComponent<PickupInteractable>();
            pickup.ConfigureStock(item, quantity, act);
            EditorUtility.SetDirty(pickup);
            return pickup;
        }
    }
}
#endif
