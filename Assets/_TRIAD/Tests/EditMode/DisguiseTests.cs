using System.Collections.Generic;
using NUnit.Framework;
using Triad.Core;

namespace Triad.Tests
{
    public sealed class DualRealityTests
    {
        private MatchSimulation game;
        private Combatant mimic;

        [SetUp]
        public void SetUp()
        {
            game = TestMatch.CreateActive();
            mimic = game.Roster.Find(TestMatch.MimicA);
            Assert.IsTrue(game.Disguises.TryBegin(TestMatch.MimicA, TestMatch.SeekerA, game.Now));
        }

        [Test]
        public void HiderSeesTheTrueMimic()
        {
            Assert.AreEqual(PerceivedAppearance.TrueMimic, PerceptionResolver.ResolveAppearance(Faction.Hiders, Faction.Mimics));
            Assert.AreEqual(Faction.Mimics, mimic.FactionSeenBy(Faction.Hiders));
            Assert.AreEqual("Mimic A", mimic.NameSeenBy(Faction.Hiders));
        }

        [Test]
        public void SeekerSeesASeeker()
        {
            Assert.AreEqual(PerceivedAppearance.SeekerDisguise, PerceptionResolver.ResolveAppearance(Faction.Seekers, Faction.Mimics));
            Assert.AreEqual(Faction.Seekers, mimic.FactionSeenBy(Faction.Seekers));
            Assert.AreEqual("Seeker A", mimic.NameSeenBy(Faction.Seekers));
        }

        [Test]
        public void MimicSeesAFriendlyMimic()
        {
            Assert.AreEqual(PerceivedAppearance.FriendlyMimic, PerceptionResolver.ResolveAppearance(Faction.Mimics, Faction.Mimics));
            Assert.AreEqual(Faction.Mimics, mimic.FactionSeenBy(Faction.Mimics));
            Assert.AreEqual("Mimic A", mimic.NameSeenBy(Faction.Mimics));
        }

        [Test]
        public void EveryOtherPairLooksNormal()
        {
            for (int observer = 0; observer <= 3; observer++)
            {
                Assert.AreEqual(PerceivedAppearance.Normal, PerceptionResolver.ResolveAppearance((Faction)observer, Faction.Hiders));
                Assert.AreEqual(PerceivedAppearance.Normal, PerceptionResolver.ResolveAppearance((Faction)observer, Faction.Seekers));
                Assert.AreEqual(Faction.Hiders, PerceptionResolver.ResolveFaction((Faction)observer, Faction.Hiders));
                Assert.AreEqual(Faction.Seekers, PerceptionResolver.ResolveFaction((Faction)observer, Faction.Seekers));
            }
        }

        [Test]
        public void LookingNeverChangesTheMimic()
        {
            for (int observer = 1; observer <= 3; observer++)
            {
                mimic.FactionSeenBy((Faction)observer);
                mimic.NameSeenBy((Faction)observer);
                Assert.AreEqual(Faction.Mimics, mimic.Faction);
                Assert.AreEqual("Mimic A", mimic.Name);
            }
        }

        [Test]
        public void EveryMimicHasAFalseIdentityFromTheStart()
        {
            MatchSimulation fresh = TestMatch.Create();
            fresh.Match.Begin();
            TestMatch.Advance(fresh, 4f);
            Assert.AreEqual(MatchState.Preparation, fresh.Match.State);
            for (int id = TestMatch.MimicA; id <= TestMatch.MimicB; id++)
            {
                Combatant one = fresh.Roster.Find(id);
                Assert.IsTrue(one.Disguise.IsActive);
                Assert.IsFalse(one.Disguise.IsChosen);
                Assert.AreEqual(Faction.Seekers, fresh.Roster.Find(one.Disguise.CopiedId).Faction);
            }
        }

        [Test]
        public void CombatRulesIgnoreAppearances()
        {
            Assert.AreEqual(AttackOutcome.WrongFaction, game.TryAttack(TestMatch.SeekerA, TestMatch.MimicA, 1f, true).Outcome);
            Assert.IsTrue(game.TryAttack(TestMatch.MimicA, TestMatch.SeekerB, 1f, false).Landed);
            Assert.AreEqual(AttackOutcome.Eliminated, game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true).Outcome);
        }

        [Test]
        public void StrikingKeepsTheAppearanceButBreaksTheAct()
        {
            game.TryAttack(TestMatch.MimicA, TestMatch.SeekerB, 1f, false);
            Assert.AreEqual(Faction.Seekers, mimic.FactionSeenBy(Faction.Seekers));
            Assert.IsFalse(mimic.Disguise.IsChosen);
            Assert.AreEqual(1f, mimic.Disguise.Instability(game.Now, new DisguiseConfig()), 0.001f);
            Assert.IsTrue(game.Disguises.TryBegin(TestMatch.MimicA, TestMatch.SeekerA, game.Now));
            Assert.AreEqual(0f, mimic.Disguise.Instability(game.Now, new DisguiseConfig()), 0.001f);
        }

        [Test]
        public void ANewLifeGetsANewIdentity()
        {
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            Assert.IsFalse(mimic.Disguise.IsActive);
            Assert.AreEqual(Faction.Seekers, mimic.FactionSeenBy(Faction.Seekers));
            TestMatch.Advance(game, 12.5f);
            Assert.IsTrue(mimic.IsAlive);
            Assert.IsTrue(mimic.Disguise.IsActive);
        }

        [Test]
        public void OnlyMimicsMayCopyAndOnlySeekersCanBeCopied()
        {
            Assert.IsFalse(game.Disguises.TryBegin(TestMatch.HiderA, TestMatch.SeekerA, game.Now));
            Assert.IsFalse(game.Disguises.TryBegin(TestMatch.MimicB, TestMatch.HiderA, game.Now));
        }

        [Test]
        public void TheIdentitySurvivesTheCopiedPlayerDisconnecting()
        {
            game.Leave(TestMatch.SeekerA);
            TestMatch.Advance(game, 1f);
            Assert.AreEqual("Seeker A", mimic.NameSeenBy(Faction.Seekers));
        }

        [Test]
        public void IdentityCrisisBuildsUpAndStays()
        {
            DisguiseConfig config = new DisguiseConfig();
            Assert.AreEqual(0f, mimic.Disguise.Instability(game.Now, config), 0.001f);
            TestMatch.Advance(game, 55f);
            Assert.AreEqual(0.5f, mimic.Disguise.Instability(game.Now, config), 0.02f);
            TestMatch.Advance(game, 60f);
            Assert.AreEqual(1f, mimic.Disguise.Instability(game.Now, config), 0.001f);
            Assert.AreEqual(Faction.Seekers, mimic.FactionSeenBy(Faction.Seekers));
        }

        [Test]
        public void TellsBecomeMoreFrequent()
        {
            int early = 0;
            int late = 0;
            for (int round = 0; round < 30; round++)
            {
                MatchSimulation sample = new MatchSimulation(new GameConfig(), round);
                sample.Join(1, "S", Faction.Seekers, true);
                sample.Join(2, "M", Faction.Mimics, true);
                sample.Match.Begin();
                TestMatch.Advance(sample, 18.1f);
                sample.Disguises.TryBegin(2, 1, sample.Now);
                float began = sample.Now;
                sample.Disguises.TellShown += (who, kind) =>
                {
                    if (sample.Now - began < 30f)
                    {
                        early++;
                    }
                    else if (sample.Now - began >= 60f)
                    {
                        late++;
                    }
                };
                TestMatch.Advance(sample, 89f);
            }

            Assert.Greater(early, 0);
            Assert.Greater(late, early);
        }

        [Test]
        public void ASeekerIsNotPaidForStandingNearAHiddenMimic()
        {
            game.ObservePair(TestMatch.SeekerA, TestMatch.MimicA, 2f, true);
            TestMatch.Advance(game, 6f);
            game.ObservePair(TestMatch.SeekerA, TestMatch.MimicA, 30f, false);
            Assert.AreEqual(0, game.Scores.TeamScore(Faction.Seekers));
        }

        [Test]
        public void ASeekerIsPaidForEscapingAMimicThatStruck()
        {
            game.TryAttack(TestMatch.MimicA, TestMatch.SeekerA, 1f, false);
            game.ObservePair(TestMatch.SeekerA, TestMatch.MimicA, 2f, true);
            TestMatch.Advance(game, 6f);
            game.ObservePair(TestMatch.SeekerA, TestMatch.MimicA, 30f, false);
            Assert.AreEqual(30, game.Scores.TeamScore(Faction.Seekers));
        }

        [Test]
        public void AScanPaysOncePerHiderAndMimicLife()
        {
            Assert.IsTrue(game.ReportDetection(TestMatch.HiderA, TestMatch.MimicA));
            Assert.IsFalse(game.ReportDetection(TestMatch.HiderA, TestMatch.MimicA));
            Assert.IsTrue(game.ReportDetection(TestMatch.HiderB, TestMatch.MimicA));
            Assert.IsFalse(game.ReportDetection(TestMatch.SeekerA, TestMatch.MimicA));
            Assert.IsFalse(game.ReportDetection(TestMatch.HiderA, TestMatch.SeekerA));
            Assert.AreEqual(80, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void ThreeObserversSeeThreeThingsAtTheSameMoment()
        {
            HashSet<int> seen = new HashSet<int>();
            for (int observer = 1; observer <= 3; observer++)
            {
                seen.Add((int)PerceptionResolver.ResolveAppearance((Faction)observer, mimic.Faction));
            }

            Assert.AreEqual(3, seen.Count);
        }
    }
}
