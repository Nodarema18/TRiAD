using UnityEngine;

namespace Triad.Game
{
    /// <summary>Anything a player can use with E.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>0 for a single press, otherwise how long E must be held.</summary>
        public abstract float HoldSeconds { get; }

        public abstract string PromptFor(TriadCharacter user);
        public abstract bool CanUse(TriadCharacter user);
        public abstract void Use(TriadCharacter user);
    }
}
