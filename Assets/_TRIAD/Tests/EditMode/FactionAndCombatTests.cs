using NUnit.Framework;
using Triad.Core;

namespace Triad.Tests
{
    public sealed class FactionAndCombatTests
    {
        private MatchSimulation game;

        [SetUp]
        public void SetUp()
        {
            game = TestMatch.CreateActive();
        }

        [Test]
        public void HidersHuntMimics()
        {
            AssertHunts(TestMatch.HiderA, TestMatch.MimicA);
        }

        [Test]
        public void SeekersHuntHiders()
        {
            AssertHunts(TestMatch.SeekerA, TestMatch.HiderA);
        }

        [Test]
        public void MimicsHuntSeekers()
        {
            AssertHunts(TestMatch.MimicA, TestMatch.SeekerA);
        }

        [Test]
        public void ExactlyThreeOfNineFactionPairsAreValid()
        {
            int valid = 0;
            for (int a = 1; a <= 3; a++)
            {
                for (int b = 1; b <= 3; b++)
                {
                    if (FactionRelations.CanEliminate((Faction)a, (Faction)b))
                    {
                        valid++;
                        Assert.IsFalse(FactionRelations.CanEliminate((Faction)b, (Faction)a));
                        Assert.AreEqual((Faction)a, FactionRelations.PredatorOf((Faction)b));
                    }
                }
            }

            Assert.AreEqual(3, valid);
            Assert.IsFalse(FactionRelations.CanEliminate(Faction.None, Faction.None));
        }

        [Test]
        public void PreyCannotHurtItsPredator()
        {
            AssertNoDamage(TestMatch.MimicA, TestMatch.HiderA, AttackOutcome.WrongFaction);
            AssertNoDamage(TestMatch.HiderA, TestMatch.SeekerA, AttackOutcome.WrongFaction);
            AssertNoDamage(TestMatch.SeekerA, TestMatch.MimicA, AttackOutcome.WrongFaction);
        }

        [Test]
        public void FriendlyFireAndSelfHitsDoNothing()
        {
            AssertNoDamage(TestMatch.HiderA, TestMatch.HiderB, AttackOutcome.FriendlyFire);
            AssertNoDamage(TestMatch.SeekerA, TestMatch.SeekerA, AttackOutcome.SelfHit);
        }

        [Test]
        public void WrongFactionFeedbackReadsLikeFriendlyFire()
        {
            AttackResult wrong = game.TryAttack(TestMatch.SeekerA, TestMatch.MimicA, 1f, false);
            AttackResult friendly = game.TryAttack(TestMatch.SeekerB, TestMatch.SeekerA, 1f, false);
            Assert.AreEqual(friendly.FeedbackText, wrong.FeedbackText);
        }

        [Test]
        public void FrontNeedsTwoHitsAndBehindNeedsOne()
        {
            AttackResult first = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, false);
            Assert.AreEqual(AttackOutcome.Damaged, first.Outcome);
            TestMatch.Advance(game, 1.2f);
            AttackResult second = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, false);
            Assert.AreEqual(AttackOutcome.Eliminated, second.Outcome);

            AttackResult ambush = game.TryAttack(TestMatch.HiderB, TestMatch.MimicB, 1f, true);
            Assert.AreEqual(AttackOutcome.Eliminated, ambush.Outcome);
        }

        [Test]
        public void CooldownAppliesEvenAfterAMiss()
        {
            AttackResult miss = game.TryAttack(TestMatch.HiderA, CombatSystem.NoTarget, 0f, false);
            Assert.AreEqual(AttackOutcome.Missed, miss.Outcome);
            AttackResult tooSoon = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, false);
            Assert.AreEqual(AttackOutcome.OnCooldown, tooSoon.Outcome);
        }

        [Test]
        public void OutOfRangeAndUnknownTargetsAreRejected()
        {
            AssertNoDamage(TestMatch.HiderA, TestMatch.MimicA, AttackOutcome.OutOfRange, 9f);
            AttackResult unknown = game.TryAttack(TestMatch.HiderB, 999, 1f, false);
            Assert.AreEqual(AttackOutcome.TargetUnavailable, unknown.Outcome);
            AttackResult ghost = game.TryAttack(999, TestMatch.MimicA, 1f, false);
            Assert.AreEqual(AttackOutcome.AttackerUnavailable, ghost.Outcome);
        }

        [Test]
        public void SimultaneousAttacksGiveOneElimination()
        {
            AttackResult first = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            AttackResult second = game.TryAttack(TestMatch.HiderB, TestMatch.MimicA, 1f, true);
            Assert.AreEqual(AttackOutcome.Eliminated, first.Outcome);
            Assert.AreEqual(AttackOutcome.TargetUnavailable, second.Outcome);
            Assert.AreEqual(100, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void AnEliminatedAttackerCannotStrikeInTheSameInstant()
        {
            game.TryAttack(TestMatch.MimicA, TestMatch.SeekerA, 1f, true);
            AttackResult late = game.TryAttack(TestMatch.SeekerA, TestMatch.HiderA, 1f, true);
            Assert.AreEqual(AttackOutcome.AttackerUnavailable, late.Outcome);
            Assert.IsTrue(game.Roster.Find(TestMatch.HiderA).IsAlive);
        }

        [Test]
        public void HealthReturnsAfterADelay()
        {
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, false);
            Combatant mimic = game.Roster.Find(TestMatch.MimicA);
            TestMatch.Advance(game, 5f);
            Assert.AreEqual(50f, mimic.Health, 0.01f);
            TestMatch.Advance(game, 20f);
            Assert.AreEqual(100f, mimic.Health, 0.01f);
        }

        private void AssertHunts(int hunter, int prey)
        {
            Assert.IsTrue(game.TryAttack(hunter, prey, 1f, true).Landed);
            Assert.IsFalse(game.Roster.Find(prey).IsAlive);
        }

        private void AssertNoDamage(int attacker, int target, AttackOutcome expected, float distance = 1f)
        {
            float before = game.Roster.Find(target).Health;
            AttackResult result = game.TryAttack(attacker, target, distance, true);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(before, game.Roster.Find(target).Health);
            Assert.IsTrue(game.Roster.Find(target).IsAlive);
        }
    }
}
