using System;
using System.Collections.Generic;
using System.Text;

namespace Novara.Simulation
{
    /// <summary>
    /// Zero-dependency Arabic Presentation Forms-B shaper and RTL visual ordering helper
    /// for Unity uGUI / TextMeshPro when an Arabic OpenType font (IBMPlexSansArabic) is loaded.
    /// </summary>
    public static class ArabicTextShaper
    {
        private readonly struct Forms
        {
            public readonly char Isolated, Final, Initial, Medial;
            public readonly bool RightJoinOnly;

            public Forms(char iso, char fin, char init, char med, bool rightOnly = false)
            {
                Isolated = iso;
                Final = fin;
                Initial = init;
                Medial = med;
                RightJoinOnly = rightOnly;
            }
        }

        private static readonly Dictionary<char, Forms> GlyphMap = new Dictionary<char, Forms>
        {
            ['\u0621'] = new Forms('\uFE80', '\uFE80', '\uFE80', '\uFE80', true),
            ['\u0622'] = new Forms('\uFE81', '\uFE82', '\uFE81', '\uFE82', true),
            ['\u0623'] = new Forms('\uFE83', '\uFE84', '\uFE83', '\uFE84', true),
            ['\u0624'] = new Forms('\uFE85', '\uFE86', '\uFE85', '\uFE86', true),
            ['\u0625'] = new Forms('\uFE87', '\uFE88', '\uFE87', '\uFE88', true),
            ['\u0626'] = new Forms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C'),
            ['\u0627'] = new Forms('\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E', true),
            ['\u0628'] = new Forms('\uFE8F', '\uFE90', '\uFE91', '\uFE92'),
            ['\u0629'] = new Forms('\uFE93', '\uFE94', '\uFE93', '\uFE94', true),
            ['\u062A'] = new Forms('\uFE95', '\uFE96', '\uFE97', '\uFE98'),
            ['\u062B'] = new Forms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C'),
            ['\u062C'] = new Forms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0'),
            ['\u062D'] = new Forms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4'),
            ['\u062E'] = new Forms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8'),
            ['\u062F'] = new Forms('\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA', true),
            ['\u0630'] = new Forms('\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC', true),
            ['\u0631'] = new Forms('\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE', true),
            ['\u0632'] = new Forms('\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0', true),
            ['\u0633'] = new Forms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4'),
            ['\u0634'] = new Forms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8'),
            ['\u0635'] = new Forms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC'),
            ['\u0636'] = new Forms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0'),
            ['\u0637'] = new Forms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4'),
            ['\u0638'] = new Forms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8'),
            ['\u0639'] = new Forms('\uFEC9', '\uFECA', '\uFECB', '\uFECC'),
            ['\u063A'] = new Forms('\uFECD', '\uFECE', '\uFECF', '\uFED0'),
            ['\u0641'] = new Forms('\uFED1', '\uFED2', '\uFED3', '\uFED4'),
            ['\u0642'] = new Forms('\uFED5', '\uFED6', '\uFED7', '\uFED8'),
            ['\u0643'] = new Forms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC'),
            ['\u0644'] = new Forms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0'),
            ['\u0645'] = new Forms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4'),
            ['\u0646'] = new Forms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8'),
            ['\u0647'] = new Forms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC'),
            ['\u0648'] = new Forms('\uFEED', '\uFEEE', '\uFEED', '\uFEEE', true),
            ['\u0649'] = new Forms('\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0', true),
            ['\u064A'] = new Forms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4'),
            ['\u0640'] = new Forms('\u0640', '\u0640', '\u0640', '\u0640')
        };

        public static string Fix(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var lines = input.Split('\n');
            for (int l = 0; l < lines.Length; l++)
                lines[l] = FixLine(lines[l]);
            return string.Join("\n", lines);
        }

        private static string FixLine(string line)
        {
            bool hasArabic = false;
            foreach (char c in line)
            {
                if (IsArabicLetter(c)) { hasArabic = true; break; }
            }
            if (!hasArabic) return line;

            var shaped = new StringBuilder(line.Length);
            for (int i = 0; i < line.Length; i++)
            {
                char cur = line[i];
                if (!GlyphMap.TryGetValue(cur, out Forms curF))
                {
                    shaped.Append(cur);
                    continue;
                }

                bool joinPrev = i > 0 && GlyphMap.TryGetValue(line[i - 1], out Forms prevF) && !prevF.RightJoinOnly;

                // Handle Lam-Alef ligatures
                if (cur == '\u0644' && i + 1 < line.Length)
                {
                    char next = line[i + 1];
                    char lig = next switch
                    {
                        '\u0622' => joinPrev ? '\uFEF6' : '\uFEF5',
                        '\u0623' => joinPrev ? '\uFEF8' : '\uFEF7',
                        '\u0625' => joinPrev ? '\uFEFA' : '\uFEF9',
                        '\u0627' => joinPrev ? '\uFEFC' : '\uFEFB',
                        _ => '\0'
                    };
                    if (lig != '\0')
                    {
                        shaped.Append(lig);
                        i++;
                        continue;
                    }
                }

                bool joinNext = !curF.RightJoinOnly && i + 1 < line.Length && GlyphMap.ContainsKey(line[i + 1]);
                if (joinPrev && joinNext) shaped.Append(curF.Medial);
                else if (joinPrev) shaped.Append(curF.Final);
                else if (joinNext) shaped.Append(curF.Initial);
                else shaped.Append(curF.Isolated);
            }

            // Reorder line right-to-left while keeping LTR runs (digits/Latin) intact
            var chars = shaped.ToString().ToCharArray();
            Array.Reverse(chars);
            var outBuf = new StringBuilder(chars.Length);
            int idx = 0;
            while (idx < chars.Length)
            {
                if (IsLtrRunChar(chars[idx]))
                {
                    int start = idx;
                    while (idx < chars.Length && IsLtrRunChar(chars[idx])) idx++;
                    for (int k = idx - 1; k >= start; k--)
                        outBuf.Append(chars[k]);
                }
                else
                {
                    outBuf.Append(SwapBracket(chars[idx]));
                    idx++;
                }
            }
            return outBuf.ToString();
        }

        private static bool IsArabicLetter(char c) => (c >= '\u0621' && c <= '\u064A');

        private static bool IsLtrRunChar(char c) =>
            (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')
            || c == '.' || c == ':' || c == '%' || c == '+' || c == '-' || c == '/';

        private static char SwapBracket(char c) => c switch
        {
            '(' => ')',
            ')' => '(',
            '[' => ']',
            ']' => '[',
            _ => c
        };
    }
}
