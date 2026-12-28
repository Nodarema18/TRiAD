using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Marks a camera as the eyes of one faction.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PerceptionView : MonoBehaviour
    {
        private static readonly List<PerceptionView> Active = new List<PerceptionView>();

        public Faction Observer { get; set; }

        /// <summary>The camera that effects such as steam and light culling follow, or null.</summary>
        public static Transform Main
        {
            get { return Active.Count > 0 ? Active[0].transform : null; }
        }

        private void OnEnable()
        {
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }
    }
}
