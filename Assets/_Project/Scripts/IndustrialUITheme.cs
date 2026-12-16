using UnityEngine;
using UnityEngine.UI;

namespace CNC.DigitalTwin
{
    /// <summary>场景九宫格、教学界面和遥测控件共用的工业配色。</summary>
    public static class IndustrialUITheme
    {
        public const int Radius = 5, Gap = 8, Label = 16, Heading = 19, Metric = 29;
        public static readonly Color Background = Hex(0x151B23), Surface = Hex(0x202832),
            Rule = Hex(0x354250), Accent = Hex(0x26B8D9), Normal = Hex(0x38C98B),
            Warning = Hex(0xF5AD42), Fault = Hex(0xEF6262), Text = Hex(0xF0F5FA),
            Secondary = Hex(0xBDCBD9), Raised = Hex(0x2B3643), Selected = Hex(0x12566A),
            SuccessSurface = Hex(0x164738), DangerSurface = Hex(0x582C36);

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static void ButtonFeedback(Button button)
        {
            var c = button.colors;
            c.normalColor = c.selectedColor = Color.white;
            c.highlightedColor = Color.white * 1.18f;
            c.pressedColor = new Color(.78f,.87f,.92f);
            c.disabledColor = new Color(.68f,.72f,.78f,.85f);
            c.fadeDuration = .09f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = c;
        }
    }
}
