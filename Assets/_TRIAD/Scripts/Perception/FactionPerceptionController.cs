using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// The Dual Reality System on one character. A Mimic carries two bodies, its true form
    /// and a copied Seeker, and this class shows whichever one the current observer should
    /// see. It only ever switches renderers: faction, hitbox, movement and AI are untouched.
    /// </summary>
    public sealed class FactionPerceptionController : MonoBehaviour
    {
        private Combatant state;
        private CharacterAppearance trueForm;
        private CharacterAppearance seekerForm;
        private Renderer friendlyMark;
        private bool visible = true;

        /// <summary>What the last observer was shown.</summary>
        public PerceivedAppearance Current { get; private set; }

        public bool IsTrueFormRendered
        {
            get { return trueForm.IsRendered; }
        }

        public bool IsSeekerFormRendered
        {
            get { return seekerForm != null && seekerForm.IsRendered; }
        }

        public bool IsFriendlyMarkRendered
        {
            get { return friendlyMark != null && friendlyMark.enabled; }
        }

        public CharacterLook SeekerLook
        {
            get { return seekerForm.Look; }
        }

        public void Configure(Combatant combatant)
        {
            state = combatant;
            trueForm = CreateForm("True Form");
            trueForm.Apply(CharacterLook.For(state.Id, state.Faction));
            if (state.Faction != Faction.Mimics)
            {
                return;
            }

            seekerForm = CreateForm("Seeker Form");
            seekerForm.SetRendered(false);
            GameObject mark = PrimitiveFactory.Create(PrimitiveType.Cube, "Friendly Mark", transform, new Vector3(0f, 2.18f, 0f),
                new Vector3(0.045f, 0.045f, 0.045f), MaterialLibrary.Glow(FactionStyle.ColorOf(Faction.Mimics)), false);
            mark.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            friendlyMark = mark.GetComponent<Renderer>();
            friendlyMark.enabled = false;
            RefreshIdentity();
        }

        /// <summary>Copies the look of the Seeker this Mimic is impersonating.</summary>
        public void RefreshIdentity()
        {
            if (seekerForm == null)
            {
                return;
            }

            int identity = state.Disguise.IsActive ? state.Disguise.CopiedId : state.Id;
            seekerForm.Apply(CharacterLook.For(identity, Faction.Seekers));
        }

        /// <summary>Shows this character as the given faction sees it.</summary>
        public void ShowTo(Faction observer)
        {
            Current = PerceptionResolver.ResolveAppearance(observer, state.Faction);
            bool disguised = Current == PerceivedAppearance.SeekerDisguise && seekerForm != null;
            trueForm.SetRendered(visible && !disguised);
            if (seekerForm != null)
            {
                seekerForm.SetRendered(visible && disguised);
                friendlyMark.enabled = visible && Current == PerceivedAppearance.FriendlyMimic;
            }
        }

        /// <summary>Hides or shows the character for everyone (eliminated, or the local player).</summary>
        public void SetVisible(bool value)
        {
            visible = value;
            if (!value)
            {
                trueForm.SetRendered(false);
                if (seekerForm != null)
                {
                    seekerForm.SetRendered(false);
                    friendlyMark.enabled = false;
                }
            }
        }

        public void PlaySwing()
        {
            trueForm.PlaySwing();
            if (seekerForm != null)
            {
                seekerForm.PlaySwing();
            }
        }

        /// <summary>Tells belong to the disguise. The true form has nothing to give away.</summary>
        public void PlayTell(TellKind kind, float seconds)
        {
            if (seekerForm != null)
            {
                seekerForm.PlayTell(kind, seconds);
            }
        }

        public void Animate(float planarSpeed, bool crouching, float instability, float deltaTime)
        {
            trueForm.Animate(planarSpeed, crouching, 0f, deltaTime);
            if (seekerForm != null)
            {
                seekerForm.Animate(planarSpeed, crouching, instability, deltaTime);
            }
        }

        private CharacterAppearance CreateForm(string formName)
        {
            GameObject instance = new GameObject(formName);
            instance.transform.SetParent(transform, false);
            return instance.AddComponent<CharacterAppearance>();
        }
    }
}
