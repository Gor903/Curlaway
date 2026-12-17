using System;
using System.Collections.Generic;
using System.Globalization;

namespace Curlaway.Core
{
    // Colours as #RRGGBB strings so a style asset stays readable and diffable; the view converts once.
    [Serializable]
    public sealed class StylePalette
    {
        public string name = "";
        public string background = "#000000";
        public string[] accents = new string[0];
        // Arrowheads and the line under the finger.
        public string foreground = "#FFFFFF";
        // Arrowhead outline, so a head reads against a line of its own colour.
        public string foregroundOutline = "#000000";
        public string uiText = "#FFFFFF";
    }

    [Serializable]
    public sealed class ContrastRules
    {
        // WCAG 2.1: 3:1 for graphical objects (1.4.11), 4.5:1 for normal text (1.4.3).
        public double minGraphic;
        public double minText;
    }

    public static class Contrast
    {
        public static double Ratio(string a, string b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        // Everything a player must see stands out from the board: every line, every arrowhead, all text.
        public static List<string> Problems(StylePalette p, ContrastRules rules)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            var problems = new List<string>();
            try
            {
                if (p.accents == null || p.accents.Length == 0) problems.Add(p.name + ": no accent colours");
                else
                    for (int i = 0; i < p.accents.Length; i++)
                        Need(problems, p.name + " accent " + (i + 1), p.accents[i], p.background, rules.minGraphic);
                Need(problems, p.name + " foreground", p.foreground, p.background, rules.minGraphic);
                Need(problems, p.name + " outline", p.foregroundOutline, p.foreground, rules.minGraphic);
                Need(problems, p.name + " UI text", p.uiText, p.background, rules.minText);
            }
            catch (FormatException e)
            {
                problems.Add(p.name + ": " + e.Message);
            }
            return problems;
        }

        static void Need(List<string> problems, string what, string colour, string against, double min)
        {
            double r = Ratio(colour, against);
            if (r + 1e-9 < min)
                problems.Add(what + " " + colour + " against " + against + " is " + r.ToString("0.00", CultureInfo.InvariantCulture)
                    + ":1, needs " + min.ToString("0.0", CultureInfo.InvariantCulture) + ":1");
        }

        public static double Luminance(string hex)
        {
            int rgb = Parse(hex);
            return 0.2126 * Channel((rgb >> 16) & 0xFF) + 0.7152 * Channel((rgb >> 8) & 0xFF) + 0.0722 * Channel(rgb & 0xFF);
        }

        public static int Parse(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
                throw new FormatException("colour '" + hex + "' is not #RRGGBB");
            int value;
            if (!int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value))
                throw new FormatException("colour '" + hex + "' is not #RRGGBB");
            return value;
        }

        static double Channel(int c)
        {
            double s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
    }
}
