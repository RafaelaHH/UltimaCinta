using System.Collections.Generic;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    internal static class VanCabinBuilder
    {
        private const float BoundsExpansion = 0.8f;
        private const float WallThickness = 0.12f;
        private const float ExitOpeningWidth = 1.6f;
        private const float ShelfThickness = 0.08f;
        private const float EntranceRampLength = 0.9f;
        private const float EntranceRise = 0.4f;
        public static GameObject Build(VanSupplyInteractable van, BoxCollider trigger, List<PickupInteractable> supplies)
        {
            var bounds = trigger.bounds;
            var lengthRunsAlongZ = bounds.extents.z > bounds.extents.x;
            var halfLength = van.Config.Atmosphere.CabinLength * 0.5f;
            var halfWidth = van.Config.Atmosphere.CabinWidth * 0.5f;
            var floorY = bounds.min.y + BoundsExpansion * 0.5f + WallThickness * 0.5f;
            var height = van.Config.Atmosphere.CabinHeight;
            var interior = new GameObject("Interior físico de camioneta");
            interior.transform.SetPositionAndRotation(bounds.center,
                lengthRunsAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
            var floorLocalY = floorY - bounds.center.y;
            var center = Vector3.zero;
            var minX = -halfLength;
            var maxX = halfLength;
            var minZ = -halfWidth;
            var maxZ = halfWidth;

            CreatePart(interior.transform, "Piso interior", new Vector3(center.x, floorLocalY, center.z),
                new Vector3(halfLength * 2f, WallThickness, halfWidth * 2f), CabinColor(0.12f, 0.14f, 0.15f), true);
            CreatePart(interior.transform, "Techo interior", new Vector3(center.x, floorLocalY + height, center.z),
                new Vector3(halfLength * 2f, WallThickness, halfWidth * 2f), CabinColor(0.20f, 0.22f, 0.22f), false);
            CreatePart(interior.transform, "Pared izquierda", new Vector3(center.x, floorLocalY + height * 0.5f, minZ),
                new Vector3(halfLength * 2f, height, WallThickness), CabinColor(0.25f, 0.27f, 0.26f), true);
            CreatePart(interior.transform, "Pared derecha", new Vector3(center.x, floorLocalY + height * 0.5f, maxZ),
                new Vector3(halfLength * 2f, height, WallThickness), CabinColor(0.25f, 0.27f, 0.26f), true);
            CreatePart(interior.transform, "Cabina frontal", new Vector3(minX, floorLocalY + height * 0.5f, center.z),
                new Vector3(WallThickness, height, halfWidth * 2f), CabinColor(0.16f, 0.18f, 0.18f), true);

            var openingHalfWidth = Mathf.Min(ExitOpeningWidth * 0.5f, halfWidth * 0.55f);
            var sideWidth = halfWidth - openingHalfWidth;
            CreatePart(interior.transform, "Marco trasero izquierdo", new Vector3(maxX, floorLocalY + height * 0.5f, center.z - (openingHalfWidth + sideWidth * 0.5f)),
                new Vector3(WallThickness, height, sideWidth), CabinColor(0.16f, 0.18f, 0.18f), true);
            CreatePart(interior.transform, "Marco trasero derecho", new Vector3(maxX, floorLocalY + height * 0.5f, center.z + (openingHalfWidth + sideWidth * 0.5f)),
                new Vector3(WallThickness, height, sideWidth), CabinColor(0.16f, 0.18f, 0.18f), true);
            CreatePart(interior.transform, "Rampa de acceso", new Vector3(maxX + EntranceRampLength * 0.5f,
                floorLocalY - EntranceRise * 0.5f, center.z),
                new Vector3(EntranceRampLength, 0.12f, openingHalfWidth * 2f), CabinColor(0.20f, 0.21f, 0.20f), true,
                -Mathf.Atan2(EntranceRise, EntranceRampLength) * Mathf.Rad2Deg);

            var shelfZOffset = halfWidth - 0.24f;
            var shelfLevels = van.UsesSharedStock ? new[] { 0.58f, 1.04f, 1.51f } : new[] { 0.72f, 1.26f };
            var shelfLength = halfLength * 1.35f;
            var shelfMaterial = CabinColor(0.18f, 0.23f, 0.25f);
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var level in shelfLevels)
                    CreatePart(interior.transform, "Bandeja · equipo", new Vector3(0f, floorLocalY + level, side * shelfZOffset),
                        new Vector3(shelfLength, ShelfThickness, 0.42f), shelfMaterial, true);
            }
            CreatePart(interior.transform, "Lámpara de cabina", new Vector3(center.x, floorLocalY + height - 0.16f, center.z),
                new Vector3(0.42f, 0.08f, 0.18f), CabinColor(0.70f, 0.64f, 0.47f), false);

            var cabinLightObject = new GameObject("Luz cálida de cabina");
            cabinLightObject.transform.SetParent(interior.transform, false);
            cabinLightObject.transform.localPosition = new Vector3(center.x, floorLocalY + height - 0.28f, center.z);
            var cabinLight = cabinLightObject.AddComponent<Light>();
            cabinLight.type = LightType.Point;
            cabinLight.color = new Color(1f, 0.78f, 0.48f);
            cabinLight.intensity = 1.6f;
            cabinLight.range = halfLength + halfWidth;

            var exit = new GameObject("Salida camioneta · E");
            exit.transform.SetParent(interior.transform, false);
            exit.transform.localPosition = new Vector3(maxX - WallThickness, floorLocalY + 0.9f, center.z);
            var exitTrigger = exit.AddComponent<BoxCollider>();
            exitTrigger.isTrigger = true;
            exitTrigger.size = new Vector3(0.8f, 1.8f, ExitOpeningWidth);
            exit.AddComponent<VanExitInteractable>().SetVan(van);

            PlaceSupplies(supplies, interior.transform, floorLocalY, shelfLevels, shelfLength, shelfZOffset);
            if (van.UsesSharedStock)
                VanCabinDetails.Build(interior.transform, van, floorLocalY, halfLength, halfWidth, height, openingHalfWidth);
            VanDeparture.Create(interior.transform, new Vector3(minX + .31f, floorLocalY + 1.53f, .91f), van);
            VanMonitor.Create(interior.transform, new Vector3(minX + 0.18f, floorLocalY + 1.65f, 0f), van);
            CreatePart(interior.transform, "Cabina motor", new Vector3(minX - 0.8f, floorLocalY + 0.75f, 0f),
                new Vector3(1.5f, 1.5f, halfWidth * 1.8f), CabinColor(0.14f, 0.18f, 0.20f), true);
            CreatePart(interior.transform, "Parabrisas", new Vector3(minX - 1.56f, floorLocalY + 1.18f, 0f),
                new Vector3(0.04f, 0.55f, halfWidth * 1.5f), CabinColor(0.04f, 0.08f, 0.10f), false);
            foreach (var x in new[] {minX + 0.3f, maxX - 0.6f})
                foreach (var z in new[] {-halfWidth, halfWidth})
                {
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Rueda de camioneta";
                    wheel.transform.SetParent(interior.transform, false);
                    wheel.transform.localPosition = new Vector3(x, floorLocalY - 0.1f, z);
                    wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    wheel.transform.localScale = new Vector3(0.8f, 0.15f, 0.8f);
                    wheel.GetComponent<Renderer>().sharedMaterial = CabinColor(0.025f, 0.025f, 0.025f);
                }
            interior.SetActive(false);
            return interior;
        }

        public static Vector3 EntryPosition(BoxCollider trigger, VanSupplyInteractable van)
        {
            var bounds = trigger.bounds;
            var lengthRunsAlongZ = bounds.extents.z > bounds.extents.x;
            var halfLength = van.Config.Atmosphere.CabinLength * 0.5f;
            var floorLocalY = bounds.min.y + BoundsExpansion * 0.5f + WallThickness * 0.5f - bounds.center.y;
            var localEntry = new Vector3(halfLength + EntranceRampLength * 0.5f,
                floorLocalY - EntranceRise * 0.5f, 0f);
            var rotation = lengthRunsAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            return bounds.center + rotation * localEntry;
        }

        public static Quaternion EntryRotation(BoxCollider trigger) =>
            trigger.bounds.extents.z > trigger.bounds.extents.x ? Quaternion.identity : Quaternion.Euler(0f, -90f, 0f);

        public static Vector3 InteriorPosition(BoxCollider trigger, int occupantIndex)
        {
            var bounds = trigger.bounds;
            var lengthRunsAlongZ = bounds.extents.z > bounds.extents.x;
            var floorLocalY = bounds.min.y + BoundsExpansion * 0.5f + WallThickness * 0.5f - bounds.center.y;
            var rotation = lengthRunsAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            var lateralOffset = occupantIndex % 2 == 0 ? -0.45f : 0.45f;
            var rowOffset = occupantIndex / 2 == 0 ? -1.1f : 1.1f;
            return bounds.center + rotation * new Vector3(rowOffset, floorLocalY + WallThickness * 0.5f + 0.05f, lateralOffset);
        }

        public static bool ContainsInvestigator(VanSupplyInteractable van, BoxCollider trigger, Transform interior, Vector3 position)
        {
            var local = interior.InverseTransformPoint(position);
            var bounds = trigger.bounds;
            var floorLocalY = bounds.min.y + BoundsExpansion * 0.5f + WallThickness * 0.5f - bounds.center.y;
            var atmosphere = van.Config.Atmosphere;
            return Mathf.Abs(local.x) <= atmosphere.CabinLength * 0.5f &&
                Mathf.Abs(local.z) <= atmosphere.CabinWidth * 0.5f &&
                local.y >= floorLocalY && local.y <= floorLocalY + atmosphere.CabinHeight;
        }

        private static void PlaceSupplies(List<PickupInteractable> supplies, Transform interior, float floorY,
            float[] shelfLevels, float shelfLength, float shelfOffset)
        {
            var perShelf = Mathf.Max(5, Mathf.CeilToInt(supplies.Count / (2f * shelfLevels.Length)));
            var bayWidth = shelfLength / perShelf;
            var pillsIndex = supplies.FindIndex(pickup => pickup != null &&
                pickup.Item != null && pickup.Item.Kind == UltimaCinta.Data.InventoryItemKind.SanityPills);
            var middleShelfBay = perShelf * 2 + 2;
            if (pillsIndex >= 0 && middleShelfBay < supplies.Count)
                (supplies[pillsIndex], supplies[middleShelfBay]) = (supplies[middleShelfBay], supplies[pillsIndex]);
            for (var index = 0; index < supplies.Count; index++)
            {
                var pickup = supplies[index];
                if (pickup == null) continue;
                pickup.EnsureVisual();
                var side = index % 2 == 0 ? -1f : 1f;
                var shelfIndex = index / 2;
                var column = shelfIndex % perShelf;
                var level = Mathf.Min(shelfLevels.Length - 1, shelfIndex / perShelf);
                pickup.transform.rotation = interior.rotation;
                OrientShelfSupply(pickup, interior);
                if (!TryGetRendererBounds(pickup.transform, out var bounds)) continue;
                var size = Vector3.Max(bounds.size, Vector3.one * 0.01f);
                var fit = Mathf.Min(1f, Mathf.Min(bayWidth - 0.06f, 0.34f) / Mathf.Max(size.x, size.z, size.y));
                pickup.transform.localScale *= fit;
                TryGetRendererBounds(pickup.transform, out bounds);
                var x = -shelfLength * 0.5f + bayWidth * (column + 0.5f);
                var center = interior.TransformPoint(new Vector3(x, floorY + shelfLevels[level] +
                    ShelfThickness * 0.5f + bounds.extents.y + 0.01f, side * shelfOffset));
                pickup.transform.position += center - bounds.center;

                if (pickup.TryGetComponent<BoxCollider>(out var box))
                {
                    box.center = pickup.transform.InverseTransformPoint(center);
                    var localSize = pickup.transform.InverseTransformVector(bounds.size);
                    box.size = Vector3.Max(new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z)),
                        pickup.transform.InverseTransformVector(Vector3.up * 0.16f).y * Vector3.one);
                    box.isTrigger = true;
                }
            }
        }

        private static void OrientShelfSupply(PickupInteractable pickup, Transform interior)
        {
            if (!pickup.Item) return;
            bool pills = pickup.Item.Kind == UltimaCinta.Data.InventoryItemKind.SanityPills;
            if (!pills && pickup.Item.DisplayName is not ("Vela blanca" or "Vela negra" or "Campana" or "Agua bendita" or "Incienso" or "Sal")) return;
            var visual = pickup.transform.Find($"Modelo_{pickup.Item.DisplayName}");
            if (!visual) return;
            if (pickup.Item.VisualPrefab) visual.localRotation = pickup.Item.VisualPrefab.transform.localRotation;
            var bounds = ItemVisualFactory.GetVisualBounds(visual.gameObject);
            float sideways = Vector3.Dot(bounds.size, Abs(interior.right));
            float depth = Vector3.Dot(bounds.size, Abs(interior.forward));
            if (pills)
            {
                if (bounds.size.y > Mathf.Max(sideways, depth))
                    visual.localRotation = Quaternion.Euler(0f, 0f, 90f) * visual.localRotation;
                return;
            }
            if (bounds.size.y >= Mathf.Max(sideways, depth) * .95f) return;
            var upAxis = sideways >= depth ? Vector3.right : Vector3.forward;
            visual.localRotation = Quaternion.FromToRotation(upAxis, Vector3.up) * visual.localRotation;
        }

        private static Vector3 Abs(Vector3 vector) =>
            new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));

        private static bool TryGetRendererBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            return found;
        }

        internal static GameObject CreatePart(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid,
            float localRotationZ = 0f)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.transform.localRotation = Quaternion.Euler(0f, 0f, localRotationZ);
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.Destroy(part.GetComponent<Collider>());
            return part;
        }

        internal static Material CabinColor(float red, float green, float blue)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { color = new Color(red, green, blue) };
        }
    }
}
