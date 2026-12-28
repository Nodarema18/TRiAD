using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Colours and names. Presentation only; rules live in FactionRelations.</summary>
    public static class FactionStyle
    {
        public static Color ColorOf(Faction faction)
        {
            switch (faction)
            {
                case Faction.Hiders: return new Color(0.25f, 0.85f, 0.4f);
                case Faction.Seekers: return new Color(0.95f, 0.25f, 0.22f);
                case Faction.Mimics: return new Color(0.66f, 0.32f, 0.95f);
                default: return new Color(0.75f, 0.78f, 0.8f);
            }
        }

        public static string NameOf(Faction faction)
        {
            switch (faction)
            {
                case Faction.Hiders: return "HIDERS";
                case Faction.Seekers: return "SEEKERS";
                case Faction.Mimics: return "MIMICS";
                default: return "NOBODY";
            }
        }
    }
}
