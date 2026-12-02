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
                // No extra wall or bench collider: the existing radial walkways stay open.
            }
        }
    }
}
