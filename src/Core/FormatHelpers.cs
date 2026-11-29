using System;
using System.Globalization;
using System.Text;
using System.Windows;

namespace AOToolbox.Core
{
    public static class FormatHelpers
    {
        public static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        public static string FormatAge(int mins)
        {
            if (mins < 0) return "—";
            if (mins < 1) return "agora";
            if (mins < 60) return "há " + mins + " min";
            int h = mins / 60;
            int m = mins % 60;
            return m > 0 ? string.Format("há {0}h{1}m", h, m) : string.Format("há {0}h", h);
        }

        public static long ParseLongDigits(string text, long fallback)
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            StringBuilder digits = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsDigit(text[i])) digits.Append(text[i]);
            }
            long v;
            return (digits.Length > 0 && long.TryParse(digits.ToString(), out v)) ? v : fallback;
        }

        public static void SafeSetClipboard(string text)
        {
            try { Clipboard.SetText(text ?? ""); } catch { }
        }
    }
}
