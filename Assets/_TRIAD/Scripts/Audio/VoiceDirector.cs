using System;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    public enum VoiceTopic
    {
        Search = 0,
        Alert = 1,
        Lead = 2
    }

    /// <summary>
    /// Voice deception with placeholder audio: fictional written lines shown as
    /// captions over a murmur. A disguise borrows the copied character's voice pitch.
    /// No real player's voice is ever recorded or used.
    /// </summary>
    public sealed class VoiceDirector
    {
        private const float HearingRadius = 15f;

        private static readonly string[] SearchLines =
        {
            "Area clear.", "Did you check the hallway?", "Nothing in here.", "Keep your eyes open."
        };

        private static readonly string[] AlertLines =
        {
            "Wait, I heard something.", "I think someone went downstairs.", "Did you hear that?", "Over there."
        };

        private static readonly string[] LeadLines =
        {
            "Follow me.", "Stay close.", "I've got your back.", "Let's move."
        };

        private static readonly string[] WrongLines =
        {
            "Area clear. Area clear.", "Did you... check the clear?", "Follow you.", "I heard me."
        };

        private readonly MatchRuntime runtime;

        public VoiceDirector(MatchRuntime runtime)
        {
            this.runtime = runtime;
        }

        /// <summary>Speaker name as it appears, and the line. Raised only when in earshot.</summary>
        public event Action<string, string> CaptionHeard;

        public void Speak(TriadCharacter speaker, VoiceTopic topic)
        {
            switch (topic)
            {
                case VoiceTopic.Alert:
                    Say(speaker, Pick(AlertLines), 1f);
                    break;
                case VoiceTopic.Lead:
                    Say(speaker, Pick(LeadLines), 1f);
                    break;
                default:
                    Say(speaker, Pick(SearchLines), 1f);
                    break;
            }
        }

        public void SpeakAny(TriadCharacter speaker)
        {
            Speak(speaker, (VoiceTopic)UnityEngine.Random.Range(0, 3));
        }

        /// <summary>An Identity Crisis slip: odd wording and a voice that is slightly off.</summary>
        public void SpeakWrongLine(TriadCharacter speaker)
        {
            Say(speaker, Pick(WrongLines), 0.82f);
        }

        private void Say(TriadCharacter speaker, string line, float pitchError)
        {
            TriadCharacter listener = runtime.LocalCharacter;
            Faction ears = listener != null ? listener.State.Faction : Faction.None;

            // Seekers hear the voice of the Seeker being copied; everyone else is not fooled.
            bool deceived = speaker.State.FactionSeenBy(ears) != speaker.State.Faction && speaker.State.Disguise.IsActive;
            int identity = deceived ? speaker.State.Disguise.CopiedId : speaker.Id;
            float pitch = (0.82f + (identity % 7) * 0.06f) * pitchError;
            speaker.PlaySound(runtime.Sounds.Murmur, 0.8f, pitch);
            runtime.MakeNoise(speaker.Position, HearingRadius, speaker.Id);

            bool audible = listener != null && Vector3.Distance(listener.Position, speaker.Position) <= HearingRadius;
            if (audible && CaptionHeard != null)
            {
                CaptionHeard(speaker.State.NameSeenBy(ears), line);
            }
        }

        private static string Pick(string[] lines)
        {
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }
    }
}
