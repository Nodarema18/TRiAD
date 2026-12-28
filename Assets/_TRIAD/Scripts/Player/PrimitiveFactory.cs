using UnityEngine;

namespace Triad.Game
{
    public static class PrimitiveFactory
    {
        public static GameObject Create(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, bool solid)
        {
            GameObject instance = GameObject.CreatePrimitive(type);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localScale = localScale;
            instance.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
            {
                Object.Destroy(instance.GetComponent<Collider>());
            }

            return instance;
        }
    }
}
