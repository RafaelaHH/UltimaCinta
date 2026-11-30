using UnityEngine;

namespace UltimaCinta.Interaction
{
    internal static class VanCabinDetails
    {
        public static void Build(Transform cabin, VanSupplyInteractable van, float floor, float length, float width,
            float height, float opening)
        {
            var steel = VanCabinBuilder.CabinColor(0.29f, 0.34f, 0.37f);
            var trim = VanCabinBuilder.CabinColor(0.09f, 0.12f, 0.14f);
            var amber = VanCabinBuilder.CabinColor(0.79f, 0.49f, 0.10f);
            var rubber = VanCabinBuilder.CabinColor(0.12f, 0.13f, 0.13f);
            var detail = new GameObject("Revestimiento y equipamiento de la unidad").transform;
            detail.SetParent(cabin, false);

            for (var index = -4; index <= 4; index++)
            {
                var x = index * length / 5f;
                foreach (var side in new[] { -1f, 1f })
                {
                    Part(detail, "Nervadura de aluminio", x, floor + height * 0.5f, side * (width - 0.065f),
                        new Vector3(0.065f, height - 0.2f, 0.09f), steel);
                    Part(detail, "Placa antideslizante", x, floor + 0.063f, side * 0.96f,
                        new Vector3(length / 5f - 0.025f, 0.006f, 0.055f), amber);
                }
                Part(detail, "Refuerzo de techo", x, floor + height - 0.08f, 0f,
                    new Vector3(0.075f, 0.07f, width * 2f - 0.16f), steel);
            }

            foreach (var side in new[] { -1f, 1f })
            {
                var wall = side * (width - 0.10f);
                Part(detail, "Zócalo perforado", 0f, floor + 0.24f, wall,
                    new Vector3(length * 1.97f, 0.32f, 0.05f), trim);
                Part(detail, "Canaleta eléctrica", 0f, floor + height - 0.29f, wall,
                    new Vector3(length * 1.86f, 0.045f, 0.045f), trim);
                Part(detail, "Junta de puerta", length - 0.07f, floor + height * 0.5f, side * (opening + 0.06f),
                    new Vector3(0.09f, height * 0.9f, 0.055f), rubber);
                Part(detail, "Pilar de estantería", -length * 0.67f, floor + 0.89f, wall,
                    new Vector3(0.06f, 1.7f, 0.06f), steel);
                Part(detail, "Pilar de estantería", length * 0.67f, floor + 0.89f, wall,
                    new Vector3(0.06f, 1.7f, 0.06f), steel);
                Part(detail, "Maletín de investigación", -length * 0.44f, floor + 0.24f, side * (width - 0.27f),
                    new Vector3(0.61f, 0.32f, 0.34f), trim);
                Part(detail, "Cierres del maletín", -length * 0.44f, floor + 0.37f, side * (width - 0.09f),
                    new Vector3(0.20f, 0.04f, 0.027f), amber);
            }

            Part(detail, "Mesa de operaciones", -length + 0.32f, floor + 0.86f, 0f,
                new Vector3(0.62f, 0.08f, 1.55f), steel);
            Part(detail, "Gabinete de equipos", -length + 0.30f, floor + 0.44f, 0f,
                new Vector3(0.55f, 0.77f, 1.36f), trim);
            Part(detail, "Marco superior de carga", length - 0.05f, floor + height - 0.18f, 0f,
                new Vector3(0.16f, 0.26f, width * 2f), steel);
            VanJournalInteractable.Create(cabin, new Vector3(-length + 0.38f, floor + 0.92f, 0.4f), van.JournalModel);
            VanFieldBoard.Create(cabin, new Vector3(-length + 0.12f, floor + 1.56f, -width * 0.65f), van);
        }

        private static void Part(Transform parent, string name, float x, float y, float z, Vector3 dimensions, Material finish) =>
            VanCabinBuilder.CreatePart(parent, name, new Vector3(x, y, z), dimensions, finish, false);
    }
}
