using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        public static readonly Vector3 PetRestGardenPosition = new Vector3(14, 0, 0);
        private sealed partial class Builder
        {
            private void AcademyRestGarden()
            {
                var garden = new GameObject("Pet rest grove / interactive meeting point");
                garden.transform.SetParent(root, false); garden.transform.localPosition = PetRestGardenPosition;
                var station = garden.AddComponent<InteractiveStation>();
                station.Id = "pet-rest-grove"; station.Mode = "pets"; station.Subject = "math";
                station.Prompt = "Oddychová záhrada · spoločníci"; station.InteractionRadius = 2.6f;
                layout.Stations.Add(station);
                // Match the existing rendered seating instead of letting players pass through it.
                for (int side = -1; side <= 1; side += 2)
                {
                    RestGroveBox(garden.transform, "Rest grove seat collision", new Vector3(side * .8f, .46f, side * 1.4f), new Vector3(1.6f, .14f, .5f));
                    RestGroveBox(garden.transform, "Rest grove back collision", new Vector3(side * .8f, .75f, side * 1.63f), new Vector3(1.6f, .48f, .09f));
                    RestGroveBox(garden.transform, "Rest grove sail post collision", new Vector3(1.7f, 1.45f, side * 1.5f), new Vector3(.09f, 2.9f, .09f));
                }
            }

            private static void RestGroveBox(Transform parent, string name, Vector3 position, Vector3 size)
            {
                var item = new GameObject(name); item.transform.SetParent(parent, false); item.transform.localPosition = position;
                item.AddComponent<BoxCollider>().size = size;
            }
        }
    }
}
