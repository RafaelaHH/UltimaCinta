using UltimaCinta.Data;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    internal static class TapeReplaySet
    {
        public static GameObject Create(GhostSoundProfile profile, Vector3 focus, Vector3 direction)
        {
            var root = new GameObject("Rastro visible solo al rebobinar");
            var flat = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (flat == Vector3.zero) flat = Vector3.forward;
            root.transform.SetPositionAndRotation(focus - flat * .22f, Quaternion.LookRotation(flat));
            switch (profile)
            {
                case GhostSoundProfile.Ghoul:
                    for (int i = 0; i < 5; i++)
                    {
                        Part(root.transform, PrimitiveType.Sphere, new Vector3(i % 2 == 0 ? -.12f : .12f, -.9f, -.21f * i),
                            new Vector3(.13f,.026f,.29f), new Color(.19f,.10f,.06f));
                    }
                    break;
                case GhostSoundProfile.Vampire:
                    Part(root.transform, PrimitiveType.Capsule, new Vector3(0,.21f,.01f),
                        new Vector3(.49f,.72f,.12f), new Color(.06f,.035f,.04f));
                    Part(root.transform, PrimitiveType.Sphere, new Vector3(0,.86f,.01f),
                        new Vector3(.25f,.29f,.15f), new Color(.12f,.09f,.09f));
                    Part(root.transform, PrimitiveType.Sphere, new Vector3(.05f,.33f,-.1f),
                        new Vector3(.13f,.16f,.025f), new Color(.74f,.49f,.17f));
                    break;
                case GhostSoundProfile.Poltergeist:
                    for (int i = 0; i < 4; i++)
                    {
                        var book = Part(root.transform, PrimitiveType.Cube, new Vector3(.29f*i-.4f,.3f + .18f*i,-.1f),
                            new Vector3(.24f,.055f,.35f), new Color(.30f,.16f,.12f));
                        book.localRotation = Quaternion.Euler(12*i,10*i,23*i);
                    }
                    break;
                default:
                    Part(root.transform, PrimitiveType.Cube, new Vector3(.35f,.1f,.15f),
                        new Vector3(.82f,1.85f,.09f),new Color(.22f,.12f,.08f));
                    for (int i = -1; i <= 1; i += 2)
                        Part(root.transform, PrimitiveType.Cube, new Vector3(.35f+i*.43f,.1f,.09f),
                            new Vector3(.065f,1.94f,.14f),new Color(.42f,.27f,.16f));
                    Part(root.transform, PrimitiveType.Sphere, new Vector3(.64f,.01f,.065f),
                        new Vector3(.09f,.09f,.06f),new Color(.61f,.45f,.17f));
                    break;
            }
            var prop = Resources.Load<GameObject>("Rebobinado/" + Ghost.TapeTrace.Model(profile));
            if (prop)
            {
                var token = Object.Instantiate(prop, root.transform);
                token.transform.localPosition = new Vector3(.24f,.22f,-.29f);
                token.transform.localRotation = Quaternion.Euler(0,180,18);
            }
            return root;
        }

        private static Transform Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor",color);
            part.GetComponent<Renderer>().SetPropertyBlock(properties);
            return part.transform;
        }
    }
}
