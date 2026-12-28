using Triad.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Triad.Game
{
    /// <summary>One ability on the HUD: key, name, and a bar that refills as it cools down.</summary>
    public sealed class AbilityCard
    {
        private static readonly Vector2 Size = new Vector2(300f, 50f);

        private readonly AbilityId ability;
        private readonly Color ready;
        private readonly Text name;
        private readonly Text status;
        private readonly RectTransform fill;

        public AbilityCard(Transform parent, string key, AbilityId ability, Color teamColor, Vector2 position)
        {
            this.ability = ability;
            ready = teamColor;
            Vector2 left = new Vector2(0f, 0.5f);
            Vector2 right = new Vector2(1f, 0.5f);
            Image card = UiFactory.Card(parent, "Ability " + key, teamColor, new Vector2(1f, 0f), position, Size);
            Image cap = UiFactory.Box(card.transform, "Key", new Color(1f, 1f, 1f, 0.1f), left, new Vector2(12f, 2f), new Vector2(28f, 28f));
            UiFactory.Label(cap.transform, key, 17, UiFactory.Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            name = UiFactory.Label(card.transform, AbilitySystem.NameOf(ability), 17, UiFactory.Ink, TextAnchor.MiddleLeft, left, new Vector2(52f, 2f), new Vector2(180f, 30f));
            status = UiFactory.Label(card.transform, string.Empty, 15, teamColor, TextAnchor.MiddleRight, right, new Vector2(-14f, 2f), new Vector2(70f, 30f));
            fill = UiFactory.Meter(card.transform, "Cooldown", teamColor, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Size.x, 3f));
        }

        public void Refresh(AbilitySystem abilities, int id, float now)
        {
            float remaining = abilities.Remaining(id, ability, now);
            bool usable = remaining <= 0f;
            name.color = usable ? UiFactory.Ink : UiFactory.Dim;
            status.text = usable ? "READY" : Mathf.CeilToInt(remaining) + "s";
            status.color = usable ? ready : UiFactory.Dim;
            UiFactory.SetMeter(fill, 1f - remaining / Mathf.Max(0.01f, abilities.SecondsFor(ability)));
        }
    }
}
