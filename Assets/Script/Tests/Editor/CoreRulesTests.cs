using System;
using System.Collections.Generic;
using NUnit.Framework;
using Perfume.Core;
using static Perfume.Tests.DemoLevelFixtures;

namespace Perfume.Tests
{
    public sealed class CoreRulesTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ReferenceRoutesMatchEveryInkSnapshot(int index)
        {
            LevelData level = Create(index);
            Assert.That(LevelValidator.ValidateReferenceRoute(level), Is.Empty);
            var session = new GameSession(level);
            AssertInk(session.State, index, 0);
            for (int i = 0; i < level.ReferenceRoute.Count; i++)
            {
                MoveResult result = session.Move(level.ReferenceRoute[i]);
                Assert.That(result.Succeeded, Is.True, $"step {i + 1}: {result.Error}");
                Assert.That(result.WrongGoal, Is.False);
                AssertInk(result.State, index, i + 1);
                Assert.That(result.State.StepCount, Is.EqualTo(i + 1));
                Assert.That(result.State.Won, Is.EqualTo(i == level.ReferenceRoute.Count - 1));
                Assert.That(result.State.Path.Count, Is.EqualTo(i + 2));
            }
            Assert.That(session.State.ReachedGoalIds.Count, Is.EqualTo(level.Goals.Count));
            Assert.That(session.State.Position, Is.EqualTo(index == 0 ? P(2, 1) : index == 1 ? P(3, 2) : P(4, 0)));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UndoRestoresEverySnapshotAndAllowsReplay(int index)
        {
            LevelData level = Create(index);
            var session = new GameSession(level);
            var snapshots = new List<LevelState> { session.State };
            foreach (Direction direction in level.ReferenceRoute)
            {
                session.Move(direction);
                snapshots.Add(session.State);
            }
            for (int i = snapshots.Count - 2; i >= 0; i--)
            {
                Assert.That(session.TryUndo(), Is.True);
                // 恢复同一个不可变实例，同时保留外部持有的全部中间快照。
                Assert.That(session.State, Is.SameAs(snapshots[i]));
                AssertInk(session.State, index, i);
                Assert.That(session.State.Won, Is.False);
            }
            Assert.That(session.TryUndo(), Is.False);
            foreach (Direction direction in level.ReferenceRoute) session.Move(direction);
            Assert.That(session.State.Won, Is.True);
            Assert.That(snapshots[0].StepCount, Is.Zero);
            Assert.That(snapshots[0].ReachedGoalIds, Is.Empty);
        }

        [Test]
        public void DisplayZeroStillCarriesColorOnFinalTile()
        {
            var session = new GameSession(Create(0));
            foreach (Direction direction in session.Level.ReferenceRoute) session.Move(direction);
            Assert.That(session.State.Ink.GetRemainingSteps(PigmentColor.Red), Is.Zero);
            Assert.That(session.State.Ink.GetRemainingSteps(PigmentColor.Yellow), Is.Zero);
            Assert.That(session.State.Ink.Mask, Is.EqualTo(ColorMask.Orange));
            Assert.That(session.State.Won, Is.True);
        }

        [Test]
        public void ThirdLevelKeepsFirstGoalAndHistoricalColorAfterRedExpires()
        {
            var session = new GameSession(Create(2));
            for (int i = 0; i < 8; i++) session.Move(session.Level.ReferenceRoute[i]);
            Assert.That(session.State.HasReached("purple"), Is.True);
            Assert.That(session.State.Won, Is.False);
            for (int i = 8; i < 10; i++) session.Move(session.Level.ReferenceRoute[i]);
            Assert.That(session.State.Ink.Mask, Is.EqualTo(ColorMask.Purple));
            Assert.That(session.State.Ink.GetRemainingSteps(PigmentColor.Red), Is.Zero);
            session.Move(Direction.Up);
            Assert.That(session.State.Ink.Mask, Is.EqualTo(ColorMask.Blue));
            Assert.That(session.State.Path[8].Color, Is.EqualTo(ColorMask.Purple));
            Assert.That(session.State.HasReached("purple"), Is.True);
        }

        [Test]
        public void InvalidMovesDoNotChangeStateHeadingOrHistory()
        {
            var session = new GameSession(Create(0));
            LevelState initial = session.State;
            Assert.That(session.Move(Direction.Up).Error, Is.EqualTo(MoveError.OutOfBounds));
            Assert.That(session.Move((Direction)99).Error, Is.EqualTo(MoveError.InvalidDirection));
            Assert.That(session.State, Is.SameAs(initial));
            Assert.That(session.UndoCount, Is.Zero);
            session.Move(Direction.Right);
            LevelState afterMove = session.State;
            Assert.That(session.Move(Direction.Left).Error, Is.EqualTo(MoveError.AlreadyVisited));
            Assert.That(session.State, Is.SameAs(afterMove));
            Assert.That(session.State.Heading, Is.EqualTo(Direction.Right));
            Assert.That(session.UndoCount, Is.EqualTo(1));
        }

        [Test]
        public void VoidAndWallAreRejectedWithoutInkConsumption()
        {
            var session = new GameSession(new LevelData("blocked", "障碍测试", 2, 3, P(0, 0),
                new[] { B(0, 0, PigmentColor.Red, 5) }, new[] { G("g", 1, 2, ColorMask.Red) },
                new[] { P(0, 1) }, new[] { P(1, 0) }));
            LevelState before = session.State;
            Assert.That(session.Move(Direction.Right).Error, Is.EqualTo(MoveError.Void));
            Assert.That(session.Move(Direction.Down).Error, Is.EqualTo(MoveError.Wall));
            Assert.That(session.State, Is.SameAs(before));
            Assert.That(session.IsStuck, Is.True);
            session.Reset();
            Assert.That(session.State.StepCount, Is.Zero);
        }

        [Test]
        public void WrongGoalCommitsButDoesNotWinOrFreezeMovement()
        {
            var session = new GameSession(Create(0));
            session.Move(Direction.Down);
            MoveResult result = session.Move(Direction.Down);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.WrongGoal, Is.True);
            Assert.That(session.State.StepCount, Is.EqualTo(2));
            Assert.That(session.State.ReachedGoalIds, Is.Empty);
            Assert.That(session.Move(Direction.Right).Succeeded, Is.True);
            Assert.That(session.TryUndo(), Is.True);
            Assert.That(session.TryUndo(), Is.True);
            Assert.That(session.State.Position, Is.EqualTo(P(1, 1)));
        }

        [Test]
        public void SameColorBucketsAddAfterConsumingStep()
        {
            var session = new GameSession(new LevelData("add", "叠加", 1, 3, P(0, 0),
                new[] { B(0, 0, PigmentColor.Red, 2), B(0, 1, PigmentColor.Red, 3) },
                new[] { G("g", 0, 2, ColorMask.Red) }));
            session.Move(Direction.Right);
            Assert.That(session.State.Ink.Red, Is.EqualTo(6));
            Assert.That(session.State.Ink.GetRemainingSteps(PigmentColor.Red), Is.EqualTo(5));
        }

        [Test]
        public void EmptyInkCanMoveAndCollectLater()
        {
            var session = new GameSession(new LevelData("empty", "无色", 1, 4, P(0, 0),
                new[] { B(0, 2, PigmentColor.Blue, 1) }, new[] { G("g", 0, 3, ColorMask.Blue) }));
            Assert.That(session.Move(Direction.Right).State.Ink.Mask, Is.EqualTo(ColorMask.None));
            Assert.That(session.Move(Direction.Right).CollectedBucket.HasValue, Is.True);
            Assert.That(session.Move(Direction.Right).State.Won, Is.True);
        }

        [TestCase(Direction.Right, Direction.Down, Direction.Left)]
        [TestCase(Direction.Down, Direction.Right, Direction.Up)]
        public void GoalsCanBeReachedInEitherOrder(Direction first, Direction second, Direction third)
        {
            var session = new GameSession(new LevelData("order", "顺序", 2, 2, P(0, 0),
                Array.Empty<BucketDefinition>(),
                new[] { G("a", 0, 1, ColorMask.None), G("b", 1, 0, ColorMask.None) }));
            session.Move(first);
            Assert.That(session.State.ReachedGoalIds.Count, Is.EqualTo(1));
            session.Move(second);
            Assert.That(session.Move(third).State.Won, Is.True);
        }

        [Test]
        public void ExtraColorDoesNotSatisfyGoal()
        {
            var session = new GameSession(new LevelData("exact", "精确混色", 1, 3, P(0, 0),
                new[] { B(0, 0, PigmentColor.Red, 4), B(0, 1, PigmentColor.Blue, 4) },
                new[] { G("g", 0, 2, ColorMask.Red) }));
            session.Move(Direction.Right);
            Assert.That(session.Move(Direction.Right).WrongGoal, Is.True);
        }

        [Test]
        public void WonSessionRejectsMovesAndUndoRestoresPlaying()
        {
            var session = new GameSession(Create(0));
            foreach (Direction direction in session.Level.ReferenceRoute) session.Move(direction);
            int count = session.UndoCount;
            Assert.That(session.Move(Direction.Up).Error, Is.EqualTo(MoveError.AlreadyWon));
            Assert.That(session.UndoCount, Is.EqualTo(count));
            Assert.That(session.IsStuck, Is.False);
            session.TryUndo();
            Assert.That(session.State.Won, Is.False);
            Assert.That(session.Move(Direction.Right).State.Won, Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ResetRestoresInitialStateWithoutChangingHeldSnapshots(int index)
        {
            var session = new GameSession(Create(index));
            foreach (Direction direction in session.Level.ReferenceRoute) session.Move(direction);
            LevelState won = session.State;
            session.Reset();
            AssertInk(session.State, index, 0);
            Assert.That(session.State.Position, Is.EqualTo(session.Level.Start));
            Assert.That(session.State.Path.Count, Is.EqualTo(1));
            Assert.That(session.State.Heading, Is.EqualTo(Direction.Up));
            Assert.That(session.State.ReachedGoalIds, Is.Empty);
            Assert.That(session.CanUndo, Is.False);
            Assert.That(won.Won, Is.True);
        }

        [Test]
        public void ConfigurationAndStateCollectionsCannotBeMutatedByCaller()
        {
            var buckets = new List<BucketDefinition> { B(0, 0, PigmentColor.Red, 2) };
            var goals = new List<GoalDefinition> { G("g", 0, 1, ColorMask.Red) };
            var level = new LevelData("copy", "副本", 1, 2, P(0, 0), buckets, goals);
            buckets.Clear();
            goals.Clear();
            var state = LevelState.CreateInitial(level);
            Assert.That(level.Buckets.Count, Is.EqualTo(1));
            Assert.That(level.Goals.Count, Is.EqualTo(1));
            Assert.Throws<NotSupportedException>(() => ((IList<BucketDefinition>)level.Buckets).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<PathStep>)state.Path).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<string>)state.ReachedGoalIds).Add("fake"));
        }

        [Test]
        public void InvalidConfigurationReportsLevelAndPosition()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new LevelData("bad", "错误", 2, 2,
                P(0, 0), new[] { B(4, 0, PigmentColor.Red, 2) }, new[] { G("g", 1, 1, ColorMask.Red) }));
            Assert.That(error.Message, Does.Contain("bad").And.Contain("(4, 0)"));
        }

        [TestCase("duplicate-start-bucket")]
        [TestCase("goal-on-void")]
        [TestCase("goal-on-start")]
        [TestCase("duplicate-goal-id")]
        [TestCase("invalid-mask")]
        [TestCase("invalid-pigment")]
        [TestCase("zero-amount")]
        [TestCase("overflow")]
        [TestCase("no-goals")]
        [TestCase("zero-size")]
        [TestCase("empty-id")]
        [TestCase("invalid-route-direction")]
        public void InvalidConfigurationsAreRejected(string kind)
        {
            var buckets = new List<BucketDefinition>();
            var goals = new List<GoalDefinition> { G("g", 1, 1, ColorMask.Red) };
            var voids = new List<GridPosition>();
            var route = new List<Direction>();
            string id = "validation";
            int rows = 2;
            switch (kind)
            {
                case "duplicate-start-bucket": buckets.Add(B(0, 0, PigmentColor.Red, 1)); buckets.Add(B(0, 0, PigmentColor.Blue, 1)); break;
                case "goal-on-void": voids.Add(P(1, 1)); break;
                case "goal-on-start": goals[0] = G("g", 0, 0, ColorMask.Red); break;
                case "duplicate-goal-id": goals.Add(G("g", 0, 1, ColorMask.Red)); break;
                case "invalid-mask": goals[0] = G("g", 1, 1, (ColorMask)8); break;
                case "invalid-pigment": buckets.Add(B(0, 0, (PigmentColor)9, 1)); break;
                case "zero-amount": buckets.Add(B(0, 0, PigmentColor.Red, 0)); break;
                case "overflow": buckets.Add(B(0, 0, PigmentColor.Red, int.MaxValue)); break;
                case "no-goals": goals.Clear(); break;
                case "zero-size": rows = 0; break;
                case "empty-id": id = " "; break;
                case "invalid-route-direction": route.Add((Direction)9); break;
            }
            Assert.Throws<ArgumentException>(() => new LevelData(id, "校验", rows, 2,
                P(0, 0), buckets, goals, voids, referenceRoute: route));
        }

        [Test]
        public void OptionalReferenceRouteMustBeLegalAndFinishAllGoals()
        {
            LevelData invalid = new LevelData("route", "路线", 2, 2, P(0, 0),
                Array.Empty<BucketDefinition>(), new[] { G("g", 1, 1, ColorMask.None) },
                referenceRoute: new[] { Direction.Up });
            Assert.That(LevelValidator.ValidateReferenceRoute(invalid), Is.Not.Empty);
            LevelData incomplete = new LevelData("incomplete", "路线", 2, 2, P(0, 0),
                Array.Empty<BucketDefinition>(), new[] { G("g", 1, 1, ColorMask.None) },
                referenceRoute: new[] { Direction.Right });
            Assert.That(LevelValidator.ValidateReferenceRoute(incomplete), Is.Not.Empty);
        }

        [Test]
        public void StarConfigurationIsOptionalAndReadOnly()
        {
            Assert.That(Create(0).Stars, Is.Empty);
            var stars = new List<GridPosition> { P(0, 1) };
            LevelData level = CreateStarLevel(stars);
            stars.Clear();
            Assert.That(level.Stars, Is.EqualTo(new[] { P(0, 1) }));
            Assert.That(level.HasStar(P(0, 1)), Is.True);
            Assert.Throws<NotSupportedException>(() => ((IList<GridPosition>)level.Stars).Clear());
        }

        [TestCase(-1, 0)]
        [TestCase(2, 0)]
        [TestCase(0, 3)]
        [TestCase(0, 2)]
        [TestCase(1, 1)]
        public void InvalidStarPositionIsRejected(int row, int column)
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new LevelData("invalid-stars", "星星校验",
                2, 3, P(0, 0), Array.Empty<BucketDefinition>(), new[] { G("g", 1, 2, ColorMask.None) },
                new[] { P(0, 2) }, new[] { P(1, 1) }, stars: new[] { P(row, column) }));
            Assert.That(error.Message, Does.Contain("Stars").And.Contain(P(row, column).ToString()));
        }

        [Test]
        public void DuplicateStarPositionsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => CreateStarLevel(new[] { P(0, 1), P(0, 1) }));
        }

        [Test]
        public void LegalMoveCollectsStarAndReportsPosition()
        {
            var session = new GameSession(CreateStarLevel(new[] { P(0, 1) }));
            LevelState initial = session.State;
            Assert.That(initial.IsStarAvailable(P(0, 1)), Is.True);
            Assert.That(initial.HasCollectedStar(P(0, 1)), Is.False);
            MoveResult result = session.Move(Direction.Right);
            Assert.That(result.CollectedStar, Is.EqualTo((GridPosition?)P(0, 1)));
            Assert.That(session.State.CollectedStarCount, Is.EqualTo(1));
            Assert.That(session.State.CollectedStars, Is.EqualTo(new[] { P(0, 1) }));
            Assert.That(session.State.HasCollectedStar(P(0, 1)), Is.True);
            Assert.That(session.State.IsStarAvailable(P(0, 1)), Is.False);
            Assert.That(initial.CollectedStars, Is.Empty);
            Assert.Throws<NotSupportedException>(() => ((IList<GridPosition>)session.State.CollectedStars).Clear());
        }

        [Test]
        public void StartStarIsCollectedWithoutConsumingAStep()
        {
            var session = new GameSession(CreateStarLevel(new[] { P(0, 0), P(0, 1) }));
            Assert.That(session.State.CollectedStars, Is.EqualTo(new[] { P(0, 0) }));
            Assert.That(session.State.StepCount, Is.Zero);
            Assert.That(session.CanUndo, Is.False);
            session.Move(Direction.Right);
            Assert.That(session.State.CollectedStarCount, Is.EqualTo(2));
            session.TryUndo();
            Assert.That(session.State.CollectedStars, Is.EqualTo(new[] { P(0, 0) }));
            session.Reset();
            Assert.That(session.State.CollectedStars, Is.EqualTo(new[] { P(0, 0) }));
        }

        [Test]
        public void UndoRestoresStarAndRecollectDoesNotDuplicateCount()
        {
            var session = new GameSession(CreateStarLevel(new[] { P(0, 1) }));
            session.Move(Direction.Right);
            LevelState collected = session.State;
            session.TryUndo();
            Assert.That(session.State.CollectedStarCount, Is.Zero);
            Assert.That(session.State.IsStarAvailable(P(0, 1)), Is.True);
            Assert.That(session.Move(Direction.Right).CollectedStar.HasValue, Is.True);
            Assert.That(session.State.CollectedStarCount, Is.EqualTo(1));
            session.Reset();
            Assert.That(session.State.CollectedStars, Is.Empty);
            Assert.That(session.State.IsStarAvailable(P(0, 1)), Is.True);
            Assert.That(collected.CollectedStarCount, Is.EqualTo(1));
            Assert.That(session.Level.Stars.Count, Is.EqualTo(1));
        }

        [Test]
        public void InvalidMovesAndLegalityQueriesDoNotCollectStars()
        {
            var session = new GameSession(CreateStarLevel(new[] { P(0, 1) }));
            Assert.That(MoveRules.CanMove(session.State, Direction.Right), Is.True);
            Assert.That(MoveRules.HasLegalMove(session.State), Is.True);
            Assert.That(session.State.CollectedStars, Is.Empty);
            Assert.That(session.Move(Direction.Up).CollectedStar.HasValue, Is.False);
            Assert.That(session.Move((Direction)99).CollectedStar.HasValue, Is.False);
            Assert.That(session.State.CollectedStars, Is.Empty);
            session.Move(Direction.Right);
            LevelState collected = session.State;
            Assert.That(session.Move(Direction.Left).Error, Is.EqualTo(MoveError.AlreadyVisited));
            Assert.That(session.State, Is.SameAs(collected));
            Assert.That(session.UndoCount, Is.EqualTo(1));
            Assert.That(session.State.IsStarAvailable(P(1, 0)), Is.False);
            Assert.That(session.State.HasCollectedStar(P(0, 0)), Is.False);
        }

        [Test]
        public void MultipleStarsIncludingFinalGoalAreCollectedInRouteOrder()
        {
            var session = new GameSession(CreateStarLevel(new[] { P(1, 2), P(1, 1), P(0, 1) }));
            session.Move(Direction.Right);
            session.Move(Direction.Down);
            MoveResult result = session.Move(Direction.Right);
            Assert.That(result.State.Won, Is.True);
            Assert.That(result.CollectedStar, Is.EqualTo((GridPosition?)P(1, 2)));
            Assert.That(result.State.CollectedStars, Is.EqualTo(new[] { P(0, 1), P(1, 1), P(1, 2) }));
            Assert.That(session.Move(Direction.Up).CollectedStar.HasValue, Is.False);
            session.TryUndo();
            Assert.That(session.State.Won, Is.False);
            Assert.That(session.State.IsStarAvailable(P(1, 2)), Is.True);
            Assert.That(session.State.CollectedStarCount, Is.EqualTo(2));
        }

        [Test]
        public void StarOnWrongColorGoalIsStillCollectedOnValidArrival()
        {
            var level = new LevelData("wrong-star-goal", "错色目标星星", 1, 2, P(0, 0),
                Array.Empty<BucketDefinition>(), new[] { G("g", 0, 1, ColorMask.Red) }, stars: new[] { P(0, 1) });
            var session = new GameSession(level);
            MoveResult result = session.Move(Direction.Right);
            Assert.That(result.WrongGoal, Is.True);
            Assert.That(result.CollectedStar.HasValue, Is.True);
            Assert.That(session.State.Won, Is.False);
            session.TryUndo();
            Assert.That(session.State.IsStarAvailable(P(0, 1)), Is.True);
        }

        [Test]
        public void StarsDoNotChangeInkOrGoalRules()
        {
            var buckets = new[] { B(0, 0, PigmentColor.Red, 5), B(0, 1, PigmentColor.Blue, 4) };
            var goals = new[] { G("g", 1, 2, ColorMask.Purple) };
            var plain = new GameSession(new LevelData("plain", "普通", 2, 3, P(0, 0), buckets, goals));
            var starred = new GameSession(new LevelData("starred", "星星", 2, 3, P(0, 0), buckets, goals,
                stars: new[] { P(0, 0), P(0, 1), P(1, 0) }));
            foreach (Direction direction in new[] { Direction.Right, Direction.Down, Direction.Right })
            {
                MoveResult actual = starred.Move(direction);
                MoveResult expected = plain.Move(direction);
                Assert.That(actual.State.Ink.Red, Is.EqualTo(expected.State.Ink.Red));
                Assert.That(actual.State.Ink.Blue, Is.EqualTo(expected.State.Ink.Blue));
                Assert.That(actual.State.StepCount, Is.EqualTo(expected.State.StepCount));
                Assert.That(actual.State.Won, Is.EqualTo(expected.State.Won));
            }
            Assert.That(starred.State.Won, Is.True);
            Assert.That(starred.State.IsStarAvailable(P(1, 0)), Is.True);
            Assert.That(starred.State.CollectedStarCount, Is.EqualTo(2));
        }

        [Test]
        public void NewSessionDoesNotInheritAnotherSessionsStars()
        {
            LevelData level = CreateStarLevel(new[] { P(0, 1) });
            var first = new GameSession(level);
            first.Move(Direction.Right);
            var second = new GameSession(level);
            Assert.That(second.State.CollectedStars, Is.Empty);
            Assert.That(second.State.IsStarAvailable(P(0, 1)), Is.True);
            Assert.That(first.State.CollectedStarCount, Is.EqualTo(1));
        }

        private static LevelData CreateStarLevel(IEnumerable<GridPosition> stars) =>
            new LevelData("stars", "星星测试", 2, 3, P(0, 0), Array.Empty<BucketDefinition>(),
                new[] { G("g", 1, 2, ColorMask.None) }, stars: stars);

        private static void AssertInk(LevelState state, int level, int step)
        {
            Assert.That(state.Ink.Red, Is.EqualTo(Red[level][step]), $"level {level}, step {step}, red");
            Assert.That(state.Ink.Yellow, Is.EqualTo(Yellow[level][step]), $"level {level}, step {step}, yellow");
            Assert.That(state.Ink.Blue, Is.EqualTo(Blue[level][step]), $"level {level}, step {step}, blue");
        }
    }
}
