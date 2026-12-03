using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace UltimaCinta.Ghost
{
    internal sealed class GhostIndoorMap
    {
        private const float BoundaryTolerance = 0.12f;
        private const float StandingHeight = 3f;
        private const float LevelTolerance = 0.5f;
        private readonly Bounds[] rooms;
        private readonly Transform[] roomRoots;

        internal GhostIndoorMap(Scene scene)
        {
            var byRoom = new Dictionary<Transform, Bounds>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var floor in root.GetComponentsInChildren<BoxCollider>())
            {
                if (floor.name != "Floor" || floor.transform.parent == null) continue;
                var room = floor.transform.parent;
                var bounds = floor.bounds;
                if (byRoom.TryGetValue(room, out var existing)) bounds.Encapsulate(existing);
                byRoom[room] = bounds;
            }
            rooms = new Bounds[byRoom.Count];
            roomRoots = new Transform[rooms.Length];
            int index = 0;
            foreach (var pair in byRoom)
            {
                rooms[index] = pair.Value;
                roomRoots[index++] = pair.Key;
            }
        }

        internal bool Contains(Vector3 point) => rooms.Length == 0 || TryGetLevel(point, out _);

        internal bool IsSameLevel(Vector3 a, Vector3 b)
        {
            if (rooms.Length == 0) return Mathf.Abs(a.y - b.y) <= LevelTolerance;
            return TryGetLevel(a, out var first) && TryGetLevel(b, out var second) && Mathf.Abs(first - second) < LevelTolerance;
        }

        internal bool TrySample(Vector3 point, float radius, out Vector3 sampled)
        {
            sampled = default;
            if (!Contains(point) || !NavMesh.SamplePosition(point, out var hit, radius, NavMesh.AllAreas) ||
                !Contains(hit.position) || Mathf.Abs(hit.position.y - point.y) > LevelTolerance) return false;
            sampled = hit.position;
            return true;
        }

        internal bool TrySampleNearRoomMarker(Vector3 marker, out Vector3 sampled)
        {
            if (TrySample(marker, 0.85f, out sampled)) return true;
            for (var radius = 1f; radius <= 3f; radius += 1f)
            for (var direction = 0; direction < 8; direction++)
            {
                var angle = direction * Mathf.PI / 4f;
                var candidate = marker + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (TrySample(candidate, 0.7f, out sampled) && IsSameLevel(marker, sampled)) return true;
            }
            return false;
        }

        internal bool StaysInside(Vector3 start, Vector3 end)
        {
            var segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) * 2f));
            for (var i = 0; i <= segments; i++)
                if (!Contains(Vector3.Lerp(start, end, i / (float)segments))) return false;
            return true;
        }

        private bool TryGetLevel(Vector3 point, out float level)
        {
            var found = RoomAt(point, out level);
            return found != null;
        }

        internal Transform RoomAt(Vector3 point) => RoomAt(point, out _);

        private Transform RoomAt(Vector3 point, out float level)
        {
            level = float.NegativeInfinity;
            Transform found = null;
            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                var min = room.min;
                var max = room.max;
                var floor = max.y;
                if (point.x < min.x - BoundaryTolerance || point.x > max.x + BoundaryTolerance ||
                    point.z < min.z - BoundaryTolerance || point.z > max.z + BoundaryTolerance ||
                    point.y < floor - BoundaryTolerance || point.y > floor + StandingHeight + BoundaryTolerance) continue;
                if (floor > level) { level = floor; found = roomRoots[i]; }
            }
            return found;
        }
    }
}
