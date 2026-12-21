using System;

namespace Perfume.Core
{
    /// <summary>零基行列坐标；Row 向下增加，Column 向右增加，与画面世界坐标无关。</summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int Row { get; }
        public int Column { get; }

        public GridPosition(int row, int column)
        {
            Row = row;
            Column = column;
        }

        public bool Equals(GridPosition other) => Row == other.Row && Column == other.Column;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => unchecked((Row * 397) ^ Column);
        public override string ToString() => $"({Row}, {Column})";
        public static bool operator ==(GridPosition left, GridPosition right) => left.Equals(right);
        public static bool operator !=(GridPosition left, GridPosition right) => !left.Equals(right);
    }

    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }
}
