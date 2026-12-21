using System;
using System.Collections.Generic;

namespace Perfume.Core
{
    public readonly struct PathStep
    {
        public GridPosition Position { get; }
        public ColorMask Color { get; }

        public PathStep(GridPosition position, ColorMask color)
        {
            Position = position;
            Color = color;
        }
    }

    /// <summary>不可变的完整局面快照。UI只能读取，移动和撤回都不会改写旧快照。</summary>
    public sealed class LevelState
    {
        private readonly HashSet<GridPosition> visited;
        private readonly HashSet<string> reached;

        public LevelData Level { get; }
        public GridPosition Position { get; }
        public InkState Ink { get; }
        public Direction Heading { get; }
        public IReadOnlyList<PathStep> Path { get; }
        public IReadOnlyList<string> ReachedGoalIds { get; }
        public IReadOnlyList<GridPosition> CollectedStars { get; }
        public int CollectedStarCount => CollectedStars.Count;
        public int StepCount => Path.Count - 1;
        public bool Won => ReachedGoalIds.Count == Level.Goals.Count;

        private LevelState(LevelData level, GridPosition position, InkState ink, Direction heading,
            List<PathStep> path, List<string> reachedGoalIds)
        {
            Level = level;
            Position = position;
            Ink = ink;
            Heading = heading;
            Path = path.AsReadOnly();
            ReachedGoalIds = reachedGoalIds.AsReadOnly();
            visited = new HashSet<GridPosition>();
            var collectedStars = new List<GridPosition>();
            // 当前规则禁止重访，拾取记录可由路径与静态星星配置唯一推导，避免重复维护两份可变状态。
            // 起点属于路径，初始化/重置自然包含起点星星；旧快照仍保留自己的只读记录。
            foreach (PathStep step in path)
                if (visited.Add(step.Position) && level.HasStar(step.Position)) collectedStars.Add(step.Position);
            CollectedStars = collectedStars.AsReadOnly();
            reached = new HashSet<string>(reachedGoalIds, StringComparer.Ordinal);
        }

        public static LevelState CreateInitial(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            InkState ink = default;
            if (level.TryGetBucket(level.Start, out BucketDefinition bucket)) ink = ink.Collect(bucket);
            return new LevelState(level, level.Start, ink, Direction.Up,
                new List<PathStep> { new PathStep(level.Start, ink.Mask) }, new List<string>());
        }

        public bool HasVisited(GridPosition position) => visited.Contains(position);
        public bool HasReached(string goalId) => reached.Contains(goalId);
        public bool HasCollectedStar(GridPosition position) => Level.HasStar(position) && HasVisited(position);
        public bool IsStarAvailable(GridPosition position) => Level.HasStar(position) && !HasVisited(position);

        internal LevelState Advance(GridPosition position, InkState ink, Direction heading,
            GoalDefinition? matchedGoal)
        {
            var path = new List<PathStep>(Path) { new PathStep(position, ink.Mask) };
            var goals = new List<string>(ReachedGoalIds);
            if (matchedGoal.HasValue && !HasReached(matchedGoal.Value.Id)) goals.Add(matchedGoal.Value.Id);
            return new LevelState(Level, position, ink, heading, path, goals);
        }
    }
}
