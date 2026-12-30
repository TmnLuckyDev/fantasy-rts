using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// AI-521: a small RGB canvas written as a PNG, with a 3x5 font for the labels of the preview picture.
sealed class Canvas
{
    public readonly int Width, Height;
    readonly byte[] rgb;
    public Canvas(int width, int height) { Width = width; Height = height; rgb = new byte[width * height * 3]; }

    public void Fill(int x, int y, int w, int h, int colour)
    {
        for (int j = Math.Max(0, y); j < Math.Min(Height, y + h); j++)
        for (int i = Math.Max(0, x); i < Math.Min(Width, x + w); i++)
        {
            int at = (j * Width + i) * 3;
            rgb[at] = (byte)(colour >> 16); rgb[at + 1] = (byte)(colour >> 8); rgb[at + 2] = (byte)colour;
        }
    }

    public void Frame(int x, int y, int w, int h, int colour)
    {
        Fill(x, y, w, 1, colour); Fill(x, y + h - 1, w, 1, colour); Fill(x, y, 1, h, colour); Fill(x + w - 1, y, 1, h, colour);
    }

    // Five rows of three bits, top row first.
    static readonly Dictionary<char, int> Font = new Dictionary<char, int>
    {
        {'a', 0b010_101_111_101_101}, {'b', 0b110_101_110_101_110}, {'c', 0b011_100_100_100_011}, {'d', 0b110_101_101_101_110},
        {'e', 0b111_100_110_100_111}, {'f', 0b111_100_110_100_100}, {'g', 0b011_100_101_101_011}, {'h', 0b101_101_111_101_101},
        {'i', 0b111_010_010_010_111}, {'j', 0b001_001_001_101_010}, {'k', 0b101_101_110_101_101}, {'l', 0b100_100_100_100_111},
        {'m', 0b101_111_111_101_101}, {'n', 0b110_101_101_101_101}, {'o', 0b010_101_101_101_010}, {'p', 0b110_101_110_100_100},
        {'q', 0b010_101_101_111_011}, {'r', 0b110_101_110_101_101}, {'s', 0b011_100_010_001_110}, {'t', 0b111_010_010_010_010},
        {'u', 0b101_101_101_101_111}, {'v', 0b101_101_101_101_010}, {'w', 0b101_101_111_111_101}, {'x', 0b101_101_010_101_101},
        {'y', 0b101_101_010_010_010}, {'z', 0b111_001_010_100_111}, {'0', 0b111_101_101_101_111}, {'1', 0b010_110_010_010_111},
        {'2', 0b111_001_111_100_111}, {'3', 0b111_001_111_001_111}, {'4', 0b101_101_111_001_001}, {'5', 0b111_100_111_001_111},
        {'6', 0b111_100_111_101_111}, {'7', 0b111_001_010_010_010}, {'8', 0b111_101_111_101_111}, {'9', 0b111_101_111_001_111},
        {'-', 0b000_000_111_000_000}, {'_', 0b000_000_000_000_111}
    };

    public void Text(int x, int y, string text, int scale, int colour)
    {
        Fill(x - 1, y - 1, text.Length * 4 * scale + 1, 5 * scale + 2, 0x101010);
        foreach (var c in text)
        {
            if (Font.TryGetValue(char.ToLowerInvariant(c), out var bits))
                for (int row = 0; row < 5; row++)
                for (int col = 0; col < 3; col++)
                    if ((bits >> ((4 - row) * 3 + (2 - col)) & 1) != 0) Fill(x + col * scale, y + row * scale, scale, scale, colour);
            x += 4 * scale;
        }
    }

    public void Save(string path)
    {
        var raw = new byte[(Width * 3 + 1) * Height];
        for (int y = 0; y < Height; y++) Array.Copy(rgb, y * Width * 3, raw, y * (Width * 3 + 1) + 1, Width * 3);
        var zipped = new MemoryStream();
        zipped.WriteByte(0x78); zipped.WriteByte(0x01);
        using (var deflate = new DeflateStream(zipped, CompressionLevel.Optimal, true)) deflate.Write(raw, 0, raw.Length);
        uint a = 1, b = 0;
        foreach (var v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; }
        var adler = Big(b << 16 | a); zipped.Write(adler, 0, 4);
        var header = new MemoryStream();
        header.Write(Big((uint)Width), 0, 4); header.Write(Big((uint)Height), 0, 4); header.Write(new byte[] { 8, 2, 0, 0, 0 }, 0, 5);
        using var file = File.Create(path);
        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
        Chunk(file, "IHDR", header.ToArray());
        Chunk(file, "IDAT", zipped.ToArray());
        Chunk(file, "IEND", new byte[0]);
    }

    static byte[] Big(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

    static void Chunk(Stream to, string type, byte[] data)
    {
        var body = new byte[4 + data.Length];
        Encoding.ASCII.GetBytes(type, 0, 4, body, 0); Array.Copy(data, 0, body, 4, data.Length);
        uint crc = 0xffffffff;
        foreach (var v in body) { crc ^= v; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
        to.Write(Big((uint)data.Length), 0, 4); to.Write(body, 0, body.Length); to.Write(Big(~crc), 0, 4);
    }
}
