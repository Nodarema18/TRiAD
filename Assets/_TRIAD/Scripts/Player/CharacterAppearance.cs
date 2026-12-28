using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// One visible body and its motion: walk cycle, crouch, strike, and the tells of an
    /// unstable disguise. FactionPerceptionController decides who gets to see it.
    /// </summary>
    public sealed class CharacterAppearance : MonoBehaviour
    {
        private CharacterBody body;
        private float stride;
        private float crouch;
        private float swingTime;
        private float tellTime;
        private TellKind tell;
        private bool lampsPowered = true;
        private bool rendered = true;

        public CharacterLook Look { get; private set; }

        public bool IsRendered
        {
            get { return body != null && body.IsRendered; }
        }

        /// <summary>Puts on a new identity. Rebuilds the body only when it really changes.</summary>
        public void Apply(CharacterLook look)
        {
            if (body != null)
            {
                Destroy(body.Root.gameObject);
            }

            Look = look;
            body = new CharacterBody(transform, look);
            lampsPowered = true;
            body.SetRendered(rendered);
        }

        public void SetRendered(bool value)
        {
            rendered = value;
            if (body != null)
            {
                body.SetRendered(value);
            }
        }

        public void PlaySwing()
        {
            swingTime = 0.35f;
        }

        public void PlayTell(TellKind kind, float seconds)
        {
            tell = kind;
            tellTime = seconds;
        }

        public void Animate(float planarSpeed, bool crouching, float instability, float deltaTime)
        {
            if (body == null)
            {
                return;
            }

            crouch = Mathf.MoveTowards(crouch, crouching ? 1f : 0f, deltaTime * 5f);
            stride += planarSpeed * deltaTime * 2.1f;
            float effort = Mathf.Clamp01(planarSpeed / 5f);
            float step = Mathf.Sin(stride);
            float reach = 12f + 26f * effort;
            reach *= Mathf.Clamp01(planarSpeed);

            body.Hips.localPosition = new Vector3(0f, Mathf.Lerp(0.96f, 0.6f, crouch) + Mathf.Abs(Mathf.Cos(stride)) * 0.03f * effort, 0f);
            Bend(body.LeftThigh, body.LeftShin, step, Mathf.Cos(stride), reach);
            Bend(body.RightThigh, body.RightShin, -step, -Mathf.Cos(stride), reach);

            float breathing = Mathf.Sin(Time.time * 1.6f) * 1.2f;
            float lean = Mathf.Lerp(3f + 9f * effort, 24f, crouch) + breathing;
            body.Chest.localRotation = Quaternion.Euler(lean, step * 5f * effort, 0f);

            bool mimic = Look.Body == Faction.Mimics;
            float elbow = mimic ? -16f : -28f - 40f * effort;
            body.LeftArm.localRotation = Quaternion.Euler(-step * reach * 0.8f - lean, 0f, -7f);
            body.LeftForearm.localRotation = Quaternion.Euler(elbow, 0f, 0f);

            swingTime = Mathf.Max(0f, swingTime - deltaTime);
            float strike = Mathf.Sin(swingTime / 0.35f * Mathf.PI);
            body.RightArm.localRotation = Quaternion.Euler(Mathf.Lerp(step * reach * 0.8f - lean, -115f, strike), 0f, Mathf.Lerp(7f, -14f, strike));
            body.RightForearm.localRotation = Quaternion.Euler(Mathf.Lerp(elbow, -12f, strike), 0f, 0f);

            AnimateHead(lean, instability, mimic, deltaTime);
        }

        private void Bend(Transform thigh, Transform shin, float step, float lift, float reach)
        {
            float knee = Mathf.Max(0f, lift) * reach * 1.5f + 4f;
            thigh.localRotation = Quaternion.Euler(Mathf.Lerp(-step * reach, -62f - step * reach * 0.5f, crouch), 0f, 0f);
            shin.localRotation = Quaternion.Euler(Mathf.Lerp(knee, 108f + knee * 0.3f, crouch), 0f, 0f);
        }

        private void AnimateHead(float lean, float instability, bool mimic, float deltaTime)
        {
            // Identity Crisis: a slow head sway that grows over time. True Mimics always
            // carry their head at a slight, wrong angle.
            float sway = Mathf.Sin(Time.time * 1.7f) * 7f * instability;
            float tilt = mimic ? 9f + Mathf.Sin(Time.time * 0.7f) * 5f : sway;
            Quaternion pose = Quaternion.Euler(-lean * 0.8f, 0f, tilt);
            bool powered = true;

            if (tellTime > 0f)
            {
                tellTime -= deltaTime;
                if (tell == TellKind.HeadTwitch)
                {
                    pose = Quaternion.Euler(-lean * 0.8f, Mathf.Sin(Time.time * 45f) * 22f, 16f);
                }
                else if (tell == TellKind.VisorFailure)
                {
                    powered = Mathf.Repeat(Time.time * 9f, 1f) > 0.45f;
                }
            }

            body.Head.localRotation = pose;
            if (powered != lampsPowered)
            {
                lampsPowered = powered;
                body.SetLampsPowered(powered);
            }
        }
    }
}
