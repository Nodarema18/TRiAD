using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>A complete visual identity: which body, its colours and its accessories.</summary>
    public readonly struct CharacterLook
    {
        public CharacterLook(Faction body, Color suit, Color gear, Color accent, bool backpack, bool shoulderPads, float height)
        {
            Body = body;
            Suit = suit;
            Gear = gear;
            Accent = accent;
            Backpack = backpack;
            ShoulderPads = shoulderPads;
            Height = height;
        }

        public Faction Body { get; }
        public Color Suit { get; }
        public Color Gear { get; }
        public Color Accent { get; }
        public bool Backpack { get; }
        public bool ShoulderPads { get; }
        public float Height { get; }

        /// <summary>The same id always looks the same, so copying an id copies the person.</summary>
        public static CharacterLook For(int id, Faction faction)
        {
            Color accent = FactionStyle.ColorOf(faction);
            float variation = 0.05f * (id % 4);
            float height = 0.97f + 0.02f * (id % 4);
            switch (faction)
            {
                case Faction.Hiders:
                    return new CharacterLook(faction, new Color(0.27f + variation, 0.29f + variation * 0.7f, 0.2f), new Color(0.2f, 0.16f, 0.11f), accent, true, false, height);
                case Faction.Mimics:
                    return new CharacterLook(faction, new Color(0.1f, 0.08f, 0.13f), new Color(0.15f, 0.12f, 0.18f), accent, false, true, 1.09f);
                default:
                    return new CharacterLook(faction, new Color(0.24f + variation * 0.6f, 0.27f + variation * 0.6f, 0.33f + variation * 0.6f), new Color(0.12f, 0.13f, 0.15f), accent, id % 2 == 0, id % 3 != 0, height);
            }
        }
    }
}
