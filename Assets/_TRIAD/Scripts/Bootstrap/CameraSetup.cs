using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    public static class CameraSetup
    {
        /// <param name="observer">Whose eyes these are, for the Dual Reality System.</param>
        public static void Apply(Camera camera, Faction observer)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 90f;
            camera.fieldOfView = 72f;

            // The facility has dozens of small lights; deferred shading handles them all.
            camera.renderingPath = RenderingPath.DeferredShading;
            camera.gameObject.AddComponent<PerceptionView>().Observer = observer;
        }
    }
}
