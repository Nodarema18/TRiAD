using UnityEngine;

namespace Triad.Game
{
    public static class DeveloperTools
    {
        /// <summary>True in the editor and in development builds, never in a release build.</summary>
        public static bool Available
        {
            get { return Application.isEditor || Debug.isDebugBuild; }
        }
    }
}
