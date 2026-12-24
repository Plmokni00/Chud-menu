using System;
using System.Collections.Generic;

namespace Chud.UI;

internal sealed class BoardScan
{
    public const int Size = 512;

    private const int Close = 28;

    public int Left, Bottom, Right, Top, Count;

    private int red, green, blue;

    public static BoardScan Find(byte[] pixels)
    {
        var scan = new BoardScan();
        const int middle = Size / 2, reach = Size / 20;
        var counts = new Dictionary<int, int>();
        int best = 0;
        for (int y = middle - reach; y < middle + reach; y++)
            for (int x = middle - reach; x < middle + reach; x++)
            {
                int at = (y * Size + x) * 4;
                int shade = pixels[at] >> 3 << 10 | pixels[at + 1] >> 3 << 5 | pixels[at + 2] >> 3;
                counts.TryGetValue(shade, out int seen);
                counts[shade] = ++seen;
                if (seen <= best) continue;
                best = seen;
                (scan.red, scan.green, scan.blue) = (pixels[at], pixels[at + 1], pixels[at + 2]);
            }

        var done = new bool[Size * Size];
        var next = new Stack<int>();
        void Add(int spot)
        {
            if (done[spot] || !scan.Matches(pixels, spot)) return;
            done[spot] = true;
            next.Push(spot);
        }

        for (int y = middle - reach; y < middle + reach; y++)
            for (int x = middle - reach; x < middle + reach; x++) Add(y * Size + x);

        scan.Left = scan.Bottom = Size;
        while (next.Count > 0)
        {
            int spot = next.Pop(), x = spot % Size, y = spot / Size;
            scan.Count++;
            scan.Left = Math.Min(scan.Left, x);
            scan.Right = Math.Max(scan.Right, x + 1);
            scan.Bottom = Math.Min(scan.Bottom, y);
            scan.Top = Math.Max(scan.Top, y + 1);
            if (x == 0 || y == 0 || x == Size - 1 || y == Size - 1) return null;
            Add(spot - 1);
            Add(spot + 1);
            Add(spot - Size);
            Add(spot + Size);
        }

        int width = scan.Right - scan.Left, height = scan.Top - scan.Bottom;
        return width < Size / 20 || height < Size / 20 || scan.Count * 2 < width * height ? null : scan;
    }

    public bool StillThere(byte[] pixels)
    {
        int seen = 0;
        for (int y = Bottom; y < Top; y++)
            for (int x = Left; x < Right; x++)
                if (Matches(pixels, y * Size + x)) seen++;
        return seen * 2 > Count;
    }

    private bool Matches(byte[] pixels, int spot) =>
        Math.Abs(pixels[spot * 4] - red) <= Close && Math.Abs(pixels[spot * 4 + 1] - green) <= Close && Math.Abs(pixels[spot * 4 + 2] - blue) <= Close;
}
