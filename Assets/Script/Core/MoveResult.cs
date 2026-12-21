namespace Perfume.Core
{
    public enum MoveError
    {
        None,
        AlreadyWon,
        InvalidDirection,
        OutOfBounds,
        Void,
        Wall,
        AlreadyVisited
    }

    public sealed class MoveResult
    {
        public bool Succeeded => Error == MoveError.None;
        public MoveError Error { get; }
        public LevelState State { get; }
        public BucketDefinition? CollectedBucket { get; }
        public GoalDefinition? EnteredGoal { get; }
        public GridPosition? CollectedStar { get; }
        public bool WrongGoal => EnteredGoal.HasValue && State.Ink.Mask != EnteredGoal.Value.Target;

        internal MoveResult(LevelState state, MoveError error,
            BucketDefinition? collectedBucket = null, GoalDefinition? enteredGoal = null,
            GridPosition? collectedStar = null)
        {
            State = state;
            Error = error;
            CollectedBucket = collectedBucket;
            EnteredGoal = enteredGoal;
            CollectedStar = collectedStar;
        }
    }
}
