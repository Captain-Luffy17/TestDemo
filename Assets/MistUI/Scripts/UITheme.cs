using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public static class UITheme
    {
        public static readonly Color32 Fg = new Color32(0xD6, 0xDC, 0xDB, 255);
        public static readonly Color32 FgDim = new Color32(0xD6, 0xDC, 0xDB, 0x8C);
        public static readonly Color32 Amber = new Color32(0xC8, 0xA0, 0x63, 255);
        public static readonly Color32 Line = new Color32(255, 255, 255, 0x18);
        public static readonly Color32 Ink = new Color32(8, 11, 13, 0x48);
        public static readonly Color32 Playback = new Color32(0x96, 0xD9, 0xCF, 255);
        public static readonly Color32 Recording = new Color32(0xF2, 0x96, 0x7D, 255);

        public static ColorBlock ButtonColors(ColorBlock colors)
        {
            colors.normalColor = Color.clear;
            colors.highlightedColor = new Color32(255, 255, 255, 0x0B);
            colors.pressedColor = new Color32(0, 0, 0, 0x14);
            Color selected = Amber;
            selected.a = .12f;
            colors.selectedColor = selected;
            colors.disabledColor = new Color32(255, 255, 255, 0x08);
            colors.colorMultiplier = 1;
            return colors;
        }
    }
}
