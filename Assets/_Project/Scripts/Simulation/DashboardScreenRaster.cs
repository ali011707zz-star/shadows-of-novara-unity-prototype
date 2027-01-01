using System;

namespace Novara.Simulation
{
    /// <summary>
    /// Pure C# rasterizer for the in-car dashboard screen. Produces an RGBA32 pixel buffer with a
    /// live speed readout, drawn inside the UV rectangle the car's screen mesh actually samples, so
    /// the same buffer works no matter which tile of the old static atlas the mesh pointed at.
    /// No UnityEngine dependency: verified by `dotnet` tests.
    /// </summary>
    public static class DashboardScreenRaster
    {
        public const int GlyphWidth = 5;
        public const int GlyphHeight = 7;

        private static readonly byte Background = 0;

        private static readonly string[] FontKeys =
        {
            "0", "1", "2", "3", "4", "5", "6", "7", "8", "9",
            "K", "M", "H", "/", "N", "R", "P", "-", " "
        };

        private static readonly string[][] FontRows =
        {
            new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
            new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
            new[] { "11111", "00010", "00100", "00010", "00001", "10001", "01110" },
            new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" },
            new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" },
            new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
            new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" },
            new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
            new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" }
        };

        public static void MapUvRectToPixels(float uMin, float uMax, float vMin, float vMax,
            int width, int height, out int x0, out int y0, out int x1, out int y1)
        {
            if (width < 1) width = 1;
            if (height < 1) height = 1;
            float loU = Math.Clamp(MathF.Min(uMin, uMax), 0f, 1f);
            float hiU = Math.Clamp(MathF.Max(uMin, uMax), 0f, 1f);
            float loV = Math.Clamp(MathF.Min(vMin, vMax), 0f, 1f);
            float hiV = Math.Clamp(MathF.Max(vMin, vMax), 0f, 1f);

            x0 = (int)MathF.Round(loU * (width - 1));
            x1 = (int)MathF.Round(hiU * (width - 1));
            y0 = (int)MathF.Round(loV * (height - 1));
            y1 = (int)MathF.Round(hiV * (height - 1));
        }

        /// <summary>Builds an RGBA32 buffer with a dark cluster and a live speed readout.</summary>
        public static byte[] RenderSpeedPanel(int speedKmh, int gear, bool reverse,
            int width, int height, float uMin, float uMax, float vMin, float vMax)
        {
            if (width < 8) width = 8;
            if (height < 8) height = 8;

            var px = new byte[width * height * 4];
            FillRect(px, width, height, 0, 0, width - 1, height - 1, 9, 13, 20, 255);

            MapUvRectToPixels(uMin, uMax, vMin, vMax, width, height, out int x0, out int y0, out int x1, out int y1);
            if (x1 - x0 < 24 || y1 - y0 < 14)
            {
                x0 = 0; y0 = 0; x1 = width - 1; y1 = height - 1;
            }

            FillRect(px, width, height, x0, y0, x1, y1, 15, 20, 28, 255);
            DrawBorder(px, width, height, x0, y0, x1, y1, 42, 88, 148, 255);

            int rectW = x1 - x0 + 1;
            int rectH = y1 - y0 + 1;
            int margin = Math.Max(2, rectH / 14);

            int speed = Math.Clamp(speedKmh, 0, 999);
            string speedText = speed.ToString();
            int digitScale = ChooseScale(speedText, rectW, rectH, 0.52f, 0.72f);
            int unitScale = Math.Max(1, digitScale / 2);
            int gearScale = Math.Max(1, digitScale);

            int speedW = TextWidth(speedText, digitScale);
            int unitW = TextWidth("KM/H", unitScale);
            int speedTop = y1 - margin;
            int speedLeft = x0 + Math.Max(margin, (rectW - Math.Max(speedW, unitW)) / 2);
            DrawText(px, width, height, speedText, speedLeft, speedTop, digitScale, 242, 247, 255, 255);

            int unitTop = speedTop - (GlyphHeight * digitScale) - margin;
            DrawText(px, width, height, "KM/H", speedLeft, unitTop, unitScale, 127, 180, 255, 255);

            string gearText = GearText(gear, reverse);
            int gearLeft = x1 - margin - TextWidth(gearText, gearScale);
            int gearTop = speedTop;
            DrawText(px, width, height, gearText, gearLeft, gearTop, gearScale, 255, 190, 90, 255);

            return px;
        }

        public static string GearText(int gear, bool reverse)
        {
            if (reverse) return "R";
            if (gear <= 0) return "N";
            return gear.ToString();
        }

        public static int TextWidth(string text, int scale)
        {
            if (string.IsNullOrEmpty(text) || scale < 1) return 0;
            return text.Length * (GlyphWidth + 1) * scale - scale;
        }

        private static int ChooseScale(string text, int rectW, int rectH, float heightFraction, float widthFraction)
        {
            int byHeight = (int)(rectH * heightFraction / GlyphHeight);
            int byWidth = (int)(rectW * widthFraction / Math.Max(1, text.Length * (GlyphWidth + 1)));
            int scale = Math.Min(byHeight, byWidth);
            return Math.Max(1, scale);
        }

        private static void DrawText(byte[] px, int width, int height, string text, int left, int topRow,
            int scale, byte r, byte g, byte b, byte a)
        {
            if (string.IsNullOrEmpty(text)) return;
            int x = left;
            for (int i = 0; i < text.Length; i++)
            {
                DrawGlyph(px, width, height, text[i], x, topRow, scale, r, g, b, a);
                x += (GlyphWidth + 1) * scale;
            }
        }

        private static void DrawGlyph(byte[] px, int width, int height, char c, int left, int topRow,
            int scale, byte r, byte g, byte b, byte a)
        {
            int idx = IndexOfKey(c);
            if (idx < 0) return;
            string[] rows = FontRows[idx];
            for (int row = 0; row < GlyphHeight; row++)
            {
                string bits = rows[row];
                for (int col = 0; col < GlyphWidth; col++)
                {
                    if (bits[col] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int x = left + col * scale + sx;
                            int y = topRow - (row + 1) * scale + sy + 1;
                            SetPixel(px, width, height, x, y, r, g, b, a);
                        }
                    }
                }
            }
        }

        private static int IndexOfKey(char c)
        {
            for (int i = 0; i < FontKeys.Length; i++)
                if (FontKeys[i].Length == 1 && FontKeys[i][0] == c) return i;
            return -1;
        }

        private static void DrawBorder(byte[] px, int width, int height, int x0, int y0, int x1, int y1,
            byte r, byte g, byte b, byte a)
        {
            for (int x = x0; x <= x1; x++)
            {
                SetPixel(px, width, height, x, y0, r, g, b, a);
                SetPixel(px, width, height, x, y1, r, g, b, a);
            }
            for (int y = y0; y <= y1; y++)
            {
                SetPixel(px, width, height, x0, y, r, g, b, a);
                SetPixel(px, width, height, x1, y, r, g, b, a);
            }
        }

        private static void FillRect(byte[] px, int width, int height, int x0, int y0, int x1, int y1,
            byte r, byte g, byte b, byte a)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    SetPixel(px, width, height, x, y, r, g, b, a);
        }

        private static void SetPixel(byte[] px, int width, int height, int x, int y,
            byte r, byte g, byte b, byte a)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int i = (y * width + x) * 4;
            px[i] = r;
            px[i + 1] = g;
            px[i + 2] = b;
            px[i + 3] = a;
        }

        /// <summary>Pixel index of the background color, exposed for tests.</summary>
        public static byte BackgroundValue => Background;
    }
}
