// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;

namespace MuseDesk
{
    internal static class TileLayout
    {
        // Number of windows in each strip, in selection order.
        static readonly int[][] Strips =
        {
            new[] { 1 }, new[] { 2 }, new[] { 1, 2 },
            new[] { 2, 2 }, new[] { 3, 2 }, new[] { 3, 3 },
            new[] { 3, 2, 2 }, new[] { 3, 3, 2 }, new[] { 3, 3, 3 }
        };

        internal static Rectangle[] Plan(Rectangle area, int count)
        {
            if (count < 1 || count > Strips.Length)
                throw new ArgumentOutOfRangeException("count");
            int[] strips = Strips[count - 1];
            // Three windows put the first one on the left, or on top in portrait.
            bool columns = (area.Height > area.Width) != (count == 3);
            int across = columns ? area.Height : area.Width;
            int down = columns ? area.Width : area.Height;
            if (down < strips.Length)
                throw new ArgumentOutOfRangeException("area");
            var result = new Rectangle[count];
            int index = 0;
            // Divide shared edges, not individual widths, to retain every pixel.
            for (int row = 0; row < strips.Length; ++row)
            {
                int top = (int)((long)down * row / strips.Length);
                int bottom = (int)((long)down * (row + 1) / strips.Length);
                int cells = strips[row];
                if (across < cells)
                    throw new ArgumentOutOfRangeException("area");
                for (int col = 0; col < cells; ++col)
                {
                    int left = (int)((long)across * col / cells);
                    int right = (int)((long)across * (col + 1) / cells);
                    result[index++] = columns ? new Rectangle(area.X + top, area.Y + left, bottom - top, right - left) : new Rectangle(area.X + left, area.Y + top, right - left, bottom - top);
                }
            }

            return result;
        }
    }
}
