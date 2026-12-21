using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Perfume.Core
{
    public readonly struct BucketDefinition
    {
        public GridPosition Position { get; }
        public PigmentColor Color { get; }
        public int PaintSteps { get; }

        public BucketDefinition(GridPosition position, PigmentColor color, int paintSteps)
        {
            Position = position;
            Color = color;
            PaintSteps = paintSteps;
        }
    }

    public readonly struct GoalDefinition
    {
        public string Id { get; }
        public GridPosition Position { get; }
        public ColorMask Target { get; }

        public GoalDefinition(string id, GridPosition position, ColorMask target)
        {
            Id = id;
            Position = position;
            Target = target;
        }
    }

    /// <summary>配置的独立只读副本；创建后不受 Inspector 或调用方集合修改影响。</summary>
    public sealed class LevelData
    {
        private readonly HashSet<GridPosition> voidLookup;
        private readonly HashSet<GridPosition> wallLookup;
        private readonly HashSet<GridPosition> starLookup;
        private readonly Dictionary<GridPosition, BucketDefinition> bucketLookup;
        private readonly Dictionary<GridPosition, GoalDefinition> goalLookup;

        public string Id { get; }
        public string DisplayName { get; }
        public int Rows { get; }
        public int Columns { get; }
        public GridPosition Start { get; }
        public IReadOnlyList<GridPosition> Voids { get; }
        public IReadOnlyList<GridPosition> Walls { get; }
        public IReadOnlyList<BucketDefinition> Buckets { get; }
        public IReadOnlyList<GoalDefinition> Goals { get; }
        public IReadOnlyList<Direction> ReferenceRoute { get; }
        public IReadOnlyList<GridPosition> Stars { get; }

        public LevelData(string id, string displayName, int rows, int columns, GridPosition start,
            IEnumerable<BucketDefinition> buckets, IEnumerable<GoalDefinition> goals,
            IEnumerable<GridPosition> voids = null, IEnumerable<GridPosition> walls = null,
            IEnumerable<Direction> referenceRoute = null, IEnumerable<GridPosition> stars = null)
        {
            Id = id;
            DisplayName = displayName;
            Rows = rows;
            Columns = columns;
            Start = start;
            Buckets = Copy(buckets);
            Goals = Copy(goals);
            Voids = Copy(voids);
            Walls = Copy(walls);
            ReferenceRoute = Copy(referenceRoute);
            Stars = Copy(stars);

            IReadOnlyList<string> errors = LevelValidator.Validate(this);
            if (errors.Count > 0)
                throw new ArgumentException(string.Join(Environment.NewLine, errors), nameof(id));

            voidLookup = new HashSet<GridPosition>(Voids);
            wallLookup = new HashSet<GridPosition>(Walls);
            starLookup = new HashSet<GridPosition>(Stars);
            bucketLookup = new Dictionary<GridPosition, BucketDefinition>();
            goalLookup = new Dictionary<GridPosition, GoalDefinition>();
            foreach (BucketDefinition bucket in Buckets) bucketLookup.Add(bucket.Position, bucket);
            foreach (GoalDefinition goal in Goals) goalLookup.Add(goal.Position, goal);
        }

        public bool Contains(GridPosition position) => position.Row >= 0 && position.Row < Rows &&
            position.Column >= 0 && position.Column < Columns;
        public bool IsVoid(GridPosition position) => voidLookup.Contains(position);
        public bool IsWall(GridPosition position) => wallLookup.Contains(position);
        public bool HasStar(GridPosition position) => starLookup.Contains(position);
        public bool TryGetBucket(GridPosition position, out BucketDefinition bucket) =>
            bucketLookup.TryGetValue(position, out bucket);
        public bool TryGetGoal(GridPosition position, out GoalDefinition goal) =>
            goalLookup.TryGetValue(position, out goal);

        private static ReadOnlyCollection<T> Copy<T>(IEnumerable<T> values) =>
            new List<T>(values ?? Array.Empty<T>()).AsReadOnly();
    }
}
