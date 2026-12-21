using System;

namespace Perfume.Core
{
    public static class MoveRules
    {
        public static bool IsDirectionValid(Direction direction) =>
            direction >= Direction.Up && direction <= Direction.Right;

        public static MoveResult Move(LevelState state, Direction direction)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            MoveError error = CheckMove(state, direction, out GridPosition destination);
            if (error != MoveError.None) return new MoveResult(state, error);

            InkState ink = state.Ink.ConsumeStep();
            BucketDefinition? collectedBucket = null;
            GoalDefinition? enteredGoal = null;
            GoalDefinition? matchedGoal = null;
            if (state.Level.TryGetBucket(destination, out BucketDefinition bucket))
            {
                ink = ink.Collect(bucket);
                collectedBucket = bucket;
            }
            if (state.Level.TryGetGoal(destination, out GoalDefinition goal))
            {
                enteredGoal = goal;
                if (ink.Mask == goal.Target) matchedGoal = goal;
            }

            // 保持当前 Demo 行为：错色目标也提交落格，但不记目标完成，不人为增加失败状态。
            // 星星与桶/目标可同格，合法抵达即拾取，不改变油漆消耗或胜利判定。
            GridPosition? collectedStar = state.IsStarAvailable(destination) ? destination : (GridPosition?)null;
            return new MoveResult(state.Advance(destination, ink, direction, matchedGoal),
                MoveError.None, collectedBucket, enteredGoal, collectedStar);
        }

        /// <summary>只检查下一格合法性，不扣油漆、不建历史，也不判断整盘是否还有解。</summary>
        public static bool CanMove(LevelState state, Direction direction)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return CheckMove(state, direction, out _) == MoveError.None;
        }

        public static bool HasLegalMove(LevelState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return CanMove(state, Direction.Up) || CanMove(state, Direction.Down) ||
                CanMove(state, Direction.Left) || CanMove(state, Direction.Right);
        }

        private static MoveError CheckMove(LevelState state, Direction direction, out GridPosition destination)
        {
            destination = state.Position;
            if (state.Won) return MoveError.AlreadyWon;
            if (!IsDirectionValid(direction)) return MoveError.InvalidDirection;

            switch (direction)
            {
                case Direction.Up: destination = new GridPosition(state.Position.Row - 1, state.Position.Column); break;
                case Direction.Down: destination = new GridPosition(state.Position.Row + 1, state.Position.Column); break;
                case Direction.Left: destination = new GridPosition(state.Position.Row, state.Position.Column - 1); break;
                case Direction.Right: destination = new GridPosition(state.Position.Row, state.Position.Column + 1); break;
            }

            if (!state.Level.Contains(destination)) return MoveError.OutOfBounds;
            if (state.Level.IsVoid(destination)) return MoveError.Void;
            if (state.Level.IsWall(destination)) return MoveError.Wall;
            if (state.HasVisited(destination)) return MoveError.AlreadyVisited;
            return MoveError.None;
        }
    }
}
