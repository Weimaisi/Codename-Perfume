using System;

namespace Perfume.Core
{
    public enum PigmentColor
    {
        Red = 0,
        Yellow = 1,
        Blue = 2
    }

    [Flags]
    public enum ColorMask
    {
        None = 0,
        Red = 1,
        Yellow = 2,
        Orange = Red | Yellow,
        Blue = 4,
        Purple = Red | Blue,
        Green = Yellow | Blue,
        Brown = Red | Yellow | Blue
    }

    /// <summary>通道值包含当前格。内部值为 1 时，HUD 显示 0，但仍参与当前格混色。</summary>
    public readonly struct InkState
    {
        public int Red { get; }
        public int Yellow { get; }
        public int Blue { get; }
        public ColorMask Mask =>
            (Red > 0 ? ColorMask.Red : ColorMask.None) |
            (Yellow > 0 ? ColorMask.Yellow : ColorMask.None) |
            (Blue > 0 ? ColorMask.Blue : ColorMask.None);

        public InkState(int red, int yellow, int blue)
        {
            if (red < 0 || yellow < 0 || blue < 0)
                throw new ArgumentOutOfRangeException(nameof(red), "油漆内部值不得为负数。");

            Red = red;
            Yellow = yellow;
            Blue = blue;
        }

        public int GetAmount(PigmentColor color)
        {
            switch (color)
            {
                case PigmentColor.Red: return Red;
                case PigmentColor.Yellow: return Yellow;
                case PigmentColor.Blue: return Blue;
                default: throw new ArgumentOutOfRangeException(nameof(color));
            }
        }

        public int GetRemainingSteps(PigmentColor color) => Math.Max(0, GetAmount(color) - 1);

        internal InkState ConsumeStep() =>
            new InkState(Math.Max(0, Red - 1), Math.Max(0, Yellow - 1), Math.Max(0, Blue - 1));

        internal InkState Collect(BucketDefinition bucket)
        {
            // 桶标值不含桶格本身，不能直接把标值作为内部通道值。
            int internalAmount = checked(bucket.PaintSteps + 1);
            switch (bucket.Color)
            {
                case PigmentColor.Red: return new InkState(checked(Red + internalAmount), Yellow, Blue);
                case PigmentColor.Yellow: return new InkState(Red, checked(Yellow + internalAmount), Blue);
                case PigmentColor.Blue: return new InkState(Red, Yellow, checked(Blue + internalAmount));
                default: throw new ArgumentOutOfRangeException(nameof(bucket));
            }
        }
    }
}
