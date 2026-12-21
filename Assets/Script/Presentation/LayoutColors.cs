using Perfume.Core;
using UnityEngine;

namespace Perfume.Presentation
{
    /// <summary>灰盒使用的可辨识色板；正式美术可替换Sprite，不参与玩法判断。</summary>
    public static class LayoutColors
    {
        public static Color ForMask(ColorMask mask)
        {
            switch (mask)
            {
                case ColorMask.Red: return new Color(1f, .19f, .31f);
                case ColorMask.Yellow: return new Color(1f, .9f, .12f);
                case ColorMask.Orange: return new Color(1f, .57f, .08f);
                case ColorMask.Blue: return new Color(.09f, .55f, 1f);
                case ColorMask.Purple: return new Color(.65f, .28f, 1f);
                case ColorMask.Green: return new Color(.27f, .9f, .17f);
                case ColorMask.Brown: return new Color(.51f, .31f, .22f);
                default: return new Color(.65f, .7f, .75f);
            }
        }
    }
}
