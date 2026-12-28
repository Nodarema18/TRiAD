using UnityEngine;
using UnityEngine.Rendering;

namespace Triad.Game
{
    /// <summary>
    /// Just before each camera draws, shows every character the way that camera's faction
    /// sees them. Because it runs per camera, several observers can see different things in
    /// the same frame. On a network, each player's machine has its own camera and runs this
    /// locally.
    /// </summary>
    public sealed class PerceptionDirector : MonoBehaviour
    {
        private MatchRuntime runtime;

        public void Configure(MatchRuntime owner)
        {
            runtime = owner;
        }

        private void OnEnable()
        {
            Camera.onPreCull += Prepare;
            RenderPipelineManager.beginCameraRendering += PrepareScriptable;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= Prepare;
            RenderPipelineManager.beginCameraRendering -= PrepareScriptable;
        }

        private void PrepareScriptable(ScriptableRenderContext context, Camera view)
        {
            Prepare(view);
        }

        private void Prepare(Camera view)
        {
            if (runtime == null)
            {
                return;
            }

            PerceptionView eyes = view.GetComponent<PerceptionView>();
            if (eyes == null)
            {
                return;
            }

            foreach (TriadCharacter character in runtime.Characters)
            {
                character.Perception.ShowTo(eyes.Observer);
            }
        }
    }
}
