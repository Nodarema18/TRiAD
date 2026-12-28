using System.Collections.Generic;
using NUnit.Framework;
using Triad.Core;

namespace Triad.Tests
{
    public sealed class MatchAndScoringTests
    {
        [Test]
        public void StatesRunInOrderAndLastTenMinutes()
        {
            MatchSimulation game = TestMatch.Create();
            List<MatchState> seen = new List<MatchState>();
            List<float> times = new List<float>();
            game.Match.StateChanged += state =>
            {
                seen.Add(state);
                times.Add(game.Now);
            };
            game.Match.Begin();
            TestMatch.Advance(game, 700f);

            Assert.AreEqual(6, seen.Count);
            for (int i = 0; i < seen.Count; i++)
            {
                Assert.AreEqual((MatchState)(i + 1), seen[i]);
            }

            Assert.AreEqual(540f, times[3] - times[2], 0.2f);
            Assert.AreEqual(600f, times[4] - times[2], 0.2f);
        }

        [Test]
        public void OneHugeFrameStillVisitsEveryState()
        {
            MatchSimulation game = TestMatch.Create();
            int changes = 0;
            game.Match.StateChanged += state => changes++;
            game.Match.Begin();
            game.Tick(5000f);
            Assert.AreEqual(6, changes);
            Assert.AreEqual(MatchState.Results, game.Match.State);
        }

        [Test]
        public void NothingHappensBeforeTheMatchBegins()
        {
            MatchSimulation game = TestMatch.Create();
            TestMatch.Advance(game, 10f);
            Assert.AreEqual(MatchState.WaitingForPlayers, game.Match.State);
            Assert.IsTrue(game.Match.Begin());
            Assert.IsFalse(game.Match.Begin());
        }

        [Test]
        public void CombatIsLockedDuringPreparation()
        {
            MatchSimulation game = TestMatch.Create();
            game.Match.Begin();
            TestMatch.Advance(game, 5f);
            Assert.AreEqual(MatchState.Preparation, game.Match.State);
            AttackResult result = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            Assert.AreEqual(AttackOutcome.CombatDisabled, result.Outcome);
            Assert.IsFalse(game.TryUseAbility(TestMatch.HiderA, AbilityId.Decoy));
        }

        [Test]
        public void TimerReachingZeroStopsCombatAndLocksTheScore()
        {
            MatchSimulation game = TestMatch.CreateActive();
            MatchResult announced = null;
            game.Finished += result => announced = result;
            TestMatch.Advance(game, 601f);

            Assert.IsTrue(game.Match.IsOver);
            Assert.IsNotNull(announced);
            AttackResult late = game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            Assert.AreEqual(AttackOutcome.CombatDisabled, late.Outcome);
            Assert.IsFalse(game.Scores.TryAward("late", ScoreReason.Objective, game.Roster.Find(TestMatch.HiderA)));
        }

        [Test]
        public void EveryScoreValueMatchesTheDesign()
        {
            ScoreSystem scores = new ScoreSystem(new ScoringConfig());
            Assert.AreEqual(100, scores.PointsFor(ScoreReason.Elimination));
            Assert.AreEqual(25, scores.PointsFor(ScoreReason.SurviveEncounter));
            Assert.AreEqual(30, scores.PointsFor(ScoreReason.EscapePredator));
            Assert.AreEqual(50, scores.PointsFor(ScoreReason.Objective));
            Assert.AreEqual(40, scores.PointsFor(ScoreReason.MimicDetection));
            Assert.AreEqual(20, scores.PointsFor(ScoreReason.Assist));
            Assert.AreEqual(100, scores.PointsFor(ScoreReason.RoundSurvival));
        }

        [Test]
        public void TheSameEventNeverPaysTwice()
        {
            MatchSimulation game = TestMatch.CreateActive();
            Combatant hider = game.Roster.Find(TestMatch.HiderA);
            Assert.IsTrue(game.Scores.TryAward("event", ScoreReason.Objective, hider));
            Assert.IsFalse(game.Scores.TryAward("event", ScoreReason.Objective, hider));
            Assert.AreEqual(50, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void AssistsPayTheTeammateWhoHelped()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, false);
            game.TryAttack(TestMatch.HiderB, TestMatch.MimicA, 1f, false);
            Assert.AreEqual(1, game.Roster.Find(TestMatch.HiderA).Stats.Assists);
            Assert.AreEqual(1, game.Roster.Find(TestMatch.HiderB).Stats.Eliminations);
            Assert.AreEqual(120, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void ObjectivesPayOncePerTeam()
        {
            MatchSimulation game = TestMatch.CreateActive();
            Assert.IsFalse(game.TryCompleteObjective(TestMatch.HiderA, 1));
            game.Objectives.Reveal(1);
            Assert.IsTrue(game.TryCompleteObjective(TestMatch.HiderA, 1));
            Assert.IsFalse(game.TryCompleteObjective(TestMatch.HiderB, 1));
            Assert.IsTrue(game.TryCompleteObjective(TestMatch.SeekerA, 1));
            Assert.AreEqual(50, game.Scores.TeamScore(Faction.Hiders));
            Assert.AreEqual(50, game.Scores.TeamScore(Faction.Seekers));
        }

        [Test]
        public void CloseCallsAreEscapesAndDistantOnesAreSurvived()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.ObservePair(TestMatch.HiderA, TestMatch.SeekerA, 3f, true);
            game.ObservePair(TestMatch.HiderB, TestMatch.SeekerB, 11f, true);
            TestMatch.Advance(game, 6f);
            game.ObservePair(TestMatch.HiderA, TestMatch.SeekerA, 25f, false);
            game.ObservePair(TestMatch.HiderB, TestMatch.SeekerB, 25f, false);
            Assert.AreEqual(1, game.Roster.Find(TestMatch.HiderA).Stats.Escapes);
            Assert.AreEqual(55, game.Scores.TeamScore(Faction.Hiders));

            // The same pair cannot farm it straight away.
            game.ObservePair(TestMatch.HiderA, TestMatch.SeekerA, 3f, true);
            TestMatch.Advance(game, 6f);
            game.ObservePair(TestMatch.HiderA, TestMatch.SeekerA, 25f, false);
            Assert.AreEqual(55, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void DisconnectingRemovesThePlayerButKeepsTeamPoints()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            Assert.IsTrue(game.Leave(TestMatch.HiderA));
            Assert.IsFalse(game.Leave(TestMatch.HiderA));
            Assert.IsNull(game.Roster.Find(TestMatch.HiderA));
            Assert.AreEqual(100, game.Scores.TeamScore(Faction.Hiders));
            AttackResult onGhost = game.TryAttack(TestMatch.SeekerA, TestMatch.HiderA, 1f, true);
            Assert.AreEqual(AttackOutcome.TargetUnavailable, onGhost.Outcome);
            TestMatch.Advance(game, 610f);
            Assert.IsNotNull(game.Result);
        }

        [Test]
        public void AWipedOutTeamReturnsSoonerAndTheMatchContinues()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            game.TryAttack(TestMatch.HiderB, TestMatch.MimicB, 1f, true);
            Assert.AreEqual(0, game.Roster.CountAlive(Faction.Mimics));
            Assert.AreEqual(MatchState.ActiveMatch, game.Match.State);
            TestMatch.Advance(game, 5.2f);
            Assert.AreEqual(2, game.Roster.CountAlive(Faction.Mimics));
        }

        [Test]
        public void RespawnRestoresHealthAndProtectsBriefly()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            TestMatch.Advance(game, 11f);
            Combatant mimic = game.Roster.Find(TestMatch.MimicA);
            Assert.IsFalse(mimic.IsAlive);
            TestMatch.Advance(game, 1.2f);
            Assert.IsTrue(mimic.IsAlive);
            Assert.AreEqual(2, mimic.Life);
            Assert.AreEqual(100f, mimic.Health);
            Assert.AreEqual(AttackOutcome.SpawnProtected, game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true).Outcome);
            TestMatch.Advance(game, 4f);
            Assert.AreEqual(AttackOutcome.Eliminated, game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true).Outcome);
            Assert.AreEqual(200, game.Scores.TeamScore(Faction.Hiders));
        }

        [Test]
        public void SurvivalBonusGoesOnlyToTheNeverEliminated()
        {
            MatchSimulation game = TestMatch.CreateActive();
            game.TryAttack(TestMatch.HiderA, TestMatch.MimicA, 1f, true);
            TestMatch.Advance(game, 601f);
            Assert.AreEqual(300, game.Result.HiderScore);
            Assert.AreEqual(200, game.Result.SeekerScore);
            Assert.AreEqual(100, game.Result.MimicScore);
            Assert.AreEqual(Faction.Hiders, game.Result.Winner);
        }

        [Test]
        public void EqualScoresAreADraw()
        {
            MatchSimulation game = TestMatch.CreateActive();
            TestMatch.Advance(game, 601f);
            Assert.AreEqual(Faction.None, game.Result.Winner);
        }

        [Test]
        public void AbilitiesEnforceOwnerAndCooldown()
        {
            MatchSimulation game = TestMatch.CreateActive();
            Assert.IsFalse(game.TryUseAbility(TestMatch.SeekerA, AbilityId.MimicDetector));
            Assert.IsTrue(game.TryUseAbility(TestMatch.HiderA, AbilityId.MimicDetector));
            Assert.IsFalse(game.TryUseAbility(TestMatch.HiderA, AbilityId.MimicDetector));
            TestMatch.Advance(game, 35.2f);
            Assert.IsTrue(game.TryUseAbility(TestMatch.HiderA, AbilityId.MimicDetector));
        }

        [Test]
        public void TeamsAreEqualAndPreferencesHoldWhileThereIsRoom()
        {
            Faction[] wishes = new Faction[12];
            for (int i = 0; i < 6; i++)
            {
                wishes[i] = Faction.Mimics;
            }

            Faction[] teams = TeamAssigner.Assign(wishes, 4, new System.Random(3));
            int[] counts = new int[4];
            foreach (Faction team in teams)
            {
                counts[(int)team]++;
            }

            Assert.AreEqual(0, counts[0]);
            Assert.AreEqual(4, counts[1]);
            Assert.AreEqual(4, counts[2]);
            Assert.AreEqual(4, counts[3]);
            Assert.AreEqual(Faction.Mimics, teams[0]);
        }

        [Test]
        public void CampingIsReportedAndMovingResetsIt()
        {
            CampingMonitor monitor = new CampingMonitor(new PacingConfig());
            Assert.IsFalse(monitor.Observe(1, 0f, 0f, 0f, 0f));
            Assert.IsFalse(monitor.Observe(1, 1f, 0f, 0f, 39f));
            Assert.IsTrue(monitor.Observe(1, 1f, 0f, 0f, 41f));
            Assert.IsFalse(monitor.Observe(1, 9f, 0f, 0f, 70f));
            Assert.IsFalse(monitor.Observe(1, 9f, 0f, 0f, 100f));
        }
    }
}
