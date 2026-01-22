using System;
using XRL;

namespace Varocity_QommandPalette {
    [HasOptionFlagUpdate(Prefix = "Option_Varocity_QommandPalette_")]
    public static class Options {
        [OptionFlag] public static bool Use_Visible_Spacer;

        public static char Command_Name_ColorVariant;
        [OptionFlag("Command_Name_Color")]
        private static string Command_Name_ColorVariantBind {
            set {
                Command_Name_ColorVariant = value[0];
            }
        }

        public static char Keybind_ColorVariant;
        [OptionFlag("Keybind_Color")]
        private static string Keybind_ColorVariantBind {
            set {
                Keybind_ColorVariant = value[0];
            }
        }

        public static char Visible_Padding_CharVariant;
        [OptionFlag("Visible_Padding_Char")]
        private static string Visible_Padding_CharBind {
            set {
                Visible_Padding_CharVariant = value[0];
            }
        }

        public static char Visible_Padding_ColorVariant;
        [OptionFlag("Visible_Padding_Color")]
        private static string Visible_Padding_ColorVariantBind {
            set {
                Visible_Padding_ColorVariant = value[0];
            }
        }
    }
}