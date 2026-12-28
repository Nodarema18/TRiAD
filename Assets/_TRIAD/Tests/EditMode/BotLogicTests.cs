using System.Collections.Generic;
using NUnit.Framework;
using Triad.Core;

namespace Triad.Tests
{
    public sealed class BotLogicTests
    {
        private readonly AiConfig config = new AiConfig();

        [Test]
        public void BotsPickOnlyTheirOwnPrey()
        {
            List<Sighting> seen = new List<Sighting>
            {
                new Sighting(1, Faction.Hiders, 3f, false),
                new Sighting(2, Faction.Seekers, 4f, false),
                new Sighting(3, Faction.Mimics, 5f, false)
            };
            Assert.AreEqual(3, TargetSelector.SelectPrey(Faction.Hiders, seen, TargetSelector.None));
            Assert.AreEqual(1, TargetSelector.SelectPrey(Faction.Seekers, seen, TargetSelector.None));
            Assert.AreEqual(2, TargetSelector.SelectPrey(Faction.Mimics, seen, TargetSelector.None));
            Assert.AreEqual(2, TargetSelector.SelectThreat(Faction.Hiders, seen));
            Assert.AreEqual(3, TargetSelector.SelectThreat(Faction.Seekers, seen));
            Assert.AreEqual(1, TargetSelector.SelectThreat(Faction.Mimics, seen));
        }

        [Test]
        public void IsolatedAndCurrentTargetsArePreferred()
        {
            List<Sighting> seen = new List<Sighting>
            {
                new Sighting(1, Faction.Hiders, 8f, false),
                new Sighting(2, Faction.Hiders, 10f, true)
            };
            Assert.AreEqual(2, TargetSelector.SelectPrey(Faction.Seekers, seen, TargetSelector.None));
            Assert.AreEqual(1, TargetSelector.SelectPrey(Faction.Seekers, seen, 1));
            Assert.AreEqual(TargetSelector.None, TargetSelector.SelectPrey(Faction.Hiders, seen, 1));
        }

        [Test]
        public void EveryFactionRunsFromItsPredatorEvenWithPreyInReach()
        {
            for (int i = 1; i <= 3; i++)
            {
                BotContext context = Context((Faction)i);
                context.ThreatVisible = true;
                context.ThreatDistance = 6f;
                context.HasPrey = true;
                context.PreyVisible = true;
                Assert.AreEqual(BotState.Escape, BotDecision.Decide(context, config));
            }
        }

        [Test]
        public void EscapeContinuesBrieflyThenRecoversThenPatrols()
        {
            BotContext context = Context(Faction.Seekers);
            context.Current = BotState.Escape;
            context.SecondsSinceThreat = 2f;
            Assert.AreEqual(BotState.Escape, BotDecision.Decide(context, config));
            context.SecondsSinceThreat = 5f;
            Assert.AreEqual(BotState.Recover, BotDecision.Decide(context, config));
            context.Current = BotState.Recover;
            context.SecondsInState = 1f;
            Assert.AreEqual(BotState.Recover, BotDecision.Decide(context, config));
            context.SecondsInState = 4f;
            Assert.AreEqual(BotState.Patrol, BotDecision.Decide(context, config));
        }

        [Test]
        public void ALostTargetIsChasedBrieflyThenForgotten()
        {
            BotContext context = Context(Faction.Seekers);
            context.Current = BotState.Hunt;
            context.HasPrey = true;
            context.SecondsSincePrey = 2f;
            Assert.AreEqual(BotState.Hunt, BotDecision.Decide(context, config));
            context.SecondsSincePrey = 6f;
            Assert.AreEqual(BotState.Patrol, BotDecision.Decide(context, config));
        }

        [Test]
        public void MimicsWatchThenBlendInThenStrike()
        {
            BotContext context = Context(Faction.Mimics);
            context.Personality = Find(MimicPersonality.GroupInfiltrator);
            context.HasPrey = true;
            context.PreyVisible = true;
            context.PreyDistance = 12f;
            Assert.AreEqual(BotState.Observe, BotDecision.Decide(context, config));

            context.Disguised = true;
            Assert.AreEqual(BotState.Follow, BotDecision.Decide(context, config));
            context.PreyDistance = 3f;
            Assert.AreEqual(BotState.Imitate, BotDecision.Decide(context, config));

            context.PreyIsolated = true;
            context.DisguiseHeld = 5f;
            Assert.AreEqual(BotState.Imitate, BotDecision.Decide(context, config));
            context.DisguiseHeld = 60f;
            Assert.AreEqual(BotState.Hunt, BotDecision.Decide(context, config));
        }

        [Test]
        public void AMimicInRoleRunsLaterUnlessItWasHurt()
        {
            BotContext context = Context(Faction.Mimics);
            context.Personality = Find(MimicPersonality.FriendlyImpostor);
            context.Disguised = true;
            context.ThreatVisible = true;
            context.ThreatDistance = 10f;
            Assert.AreEqual(BotState.Patrol, BotDecision.Decide(context, config));
            context.RecentlyHurt = true;
            Assert.AreEqual(BotState.Escape, BotDecision.Decide(context, config));
        }

        [Test]
        public void BotsStandDownWhenCombatIsOff()
        {
            BotContext context = Context(Faction.Seekers);
            context.CombatEnabled = false;
            context.HasPrey = true;
            context.PreyVisible = true;
            Assert.AreEqual(BotState.Idle, BotDecision.Decide(context, config));
        }

        [Test]
        public void MimicsFoolSeekerBotsUntilTheyWitnessEnough()
        {
            MatchSimulation game = TestMatch.CreateActive();
            Combatant mimic = game.Roster.Find(TestMatch.MimicA);
            SuspicionMemory memory = new SuspicionMemory(config);
            Assert.AreEqual(Faction.Mimics, memory.Believe(Faction.Hiders, mimic));
            Assert.AreEqual(Faction.Seekers, memory.Believe(Faction.Seekers, mimic));
            memory.Raise(mimic.Id, 0.4f);
            memory.Raise(mimic.Id, 0.4f);
            Assert.AreEqual(Faction.Seekers, memory.Believe(Faction.Seekers, mimic));
            memory.Raise(mimic.Id, 0.4f);
            Assert.AreEqual(Faction.Mimics, memory.Believe(Faction.Seekers, mimic));
            memory.Tick(60f);
            Assert.AreEqual(Faction.Seekers, memory.Believe(Faction.Seekers, mimic));

            // Suspecting an innocent Seeker never turns them into a threat.
            Combatant innocent = game.Roster.Find(TestMatch.SeekerB);
            memory.Raise(innocent.Id, 5f);
            Assert.AreEqual(Faction.Seekers, memory.Believe(Faction.Seekers, innocent));
        }

        [Test]
        public void TheFivePersonalitiesAreDistinct()
        {
            MimicPersonalityProfile[] all = MimicPersonalityProfile.CreateDefaults();
            Assert.AreEqual(5, all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.AreEqual((MimicPersonality)i, all[i].personality);
            }
        }

        [Test]
        public void ObservationsPlayBackWithADelay()
        {
            ObservationBuffer buffer = new ObservationBuffer(4);
            Assert.IsFalse(buffer.TryReadDelayed(0, out MovementSample none));
            for (int i = 1; i <= 6; i++)
            {
                buffer.Record(new MovementSample(i, false, 0f));
            }

            Assert.IsTrue(buffer.TryReadDelayed(0, out MovementSample newest));
            Assert.AreEqual(6f, newest.Speed);
            buffer.TryReadDelayed(2, out MovementSample older);
            Assert.AreEqual(4f, older.Speed);
            buffer.TryReadDelayed(50, out MovementSample oldest);
            Assert.AreEqual(3f, oldest.Speed);
        }

        [Test]
        public void StaminaRunsOutAndHasToRecover()
        {
            StaminaPool stamina = new StaminaPool(new MovementConfig());
            for (int i = 0; i < 110; i++)
            {
                stamina.Tick(0.05f, true);
            }

            Assert.IsFalse(stamina.CanSprint);
            for (int i = 0; i < 80; i++)
            {
                stamina.Tick(0.05f, false);
            }

            Assert.IsTrue(stamina.CanSprint);
        }

        private MimicPersonalityProfile Find(MimicPersonality personality)
        {
            return config.personalities[(int)personality];
        }

        private static BotContext Context(Faction self)
        {
            return new BotContext
            {
                Self = self,
                Current = BotState.Patrol,
                CombatEnabled = true,
                SecondsSinceThreat = 100f,
                SecondsSincePrey = 100f
            };
        }
    }
}
