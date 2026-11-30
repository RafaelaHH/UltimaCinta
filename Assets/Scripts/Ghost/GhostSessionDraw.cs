using System;
using System.Globalization;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    internal static class GhostSessionDraw
    {
        internal static bool QaEnabled { get; } = (Application.isEditor || Debug.isDebugBuild) &&
            Array.Exists(Environment.GetCommandLineArgs(), arg => arg.Equals("-ucGhostQA", StringComparison.OrdinalIgnoreCase));

        internal static (int seed, int type, int room, float aggression) Choose(
            GhostType[] types, int rooms, float minimum, float maximum, GhostType editorOverride)
        {
            var seed = Guid.NewGuid().GetHashCode();
            if (QaEnabled && int.TryParse(Argument("-ucGhostSeed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var forcedSeed))
                seed = forcedSeed;

            var random = new System.Random(seed);
            var index = random.Next(types.Length);
            var room = random.Next(rooms);
            var aggression = Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
            if (Application.isEditor && !Application.isPlaying && editorOverride != null)
            {
                var editorIndex = Array.IndexOf(types, editorOverride);
                if (editorIndex >= 0) index = editorIndex;
            }
            if (QaEnabled)
            {
                var requested = Argument("-ucGhostType");
                var match = Array.FindIndex(types, type => type != null &&
                    type.DisplayName.Equals(requested, StringComparison.OrdinalIgnoreCase));
                if (match >= 0) index = match;
            }
            return (seed, index, room, aggression);
        }

        private static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
