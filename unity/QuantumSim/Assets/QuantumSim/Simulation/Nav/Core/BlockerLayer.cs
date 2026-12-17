namespace AshAndIron.NavCore
{
    // Blocker layer: one byte per cell, bit c set = movement class c may stand on the cell (static terrain and dynamic
    // blockers write the same layer). NavHash is a content hash: the sum (mod 2^64) of a mix of (cell, mask) over all cells,
    // updated incrementally, so it depends only on the current content, never on the order or number of changes. Setting a
    // cell back to an earlier mask restores the earlier hash exactly (a field cached for that content is valid again).
    public sealed class BlockerLayer
    {
        public readonly int Width, Height;
        readonly byte[] pass;
        ulong hash;

        public BlockerLayer(int width, int height)
        {
            Width = width; Height = height; pass = new byte[width * height];
            ulong h = Mix(0xFFFFFFFFUL, (ulong)(((long)width << 20) | (long)height));
            for (int i = 0; i < pass.Length; i++) h += Mix((ulong)i, 0);
            hash = h;
        }

        public ulong NavHash => hash;
        internal byte[] Raw => pass;

        static ulong Mix(ulong cell, ulong mask)
        {
            unchecked
            {
                ulong z = (cell << 9 | mask) + 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public bool InRange(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;
        public byte MaskAt(int x, int y) => pass[y * Width + x];
        public bool Passable(int x, int y, int cls) => (uint)x < (uint)Width && (uint)y < (uint)Height && ((pass[y * Width + x] >> cls) & 1) != 0;

        public void SetMask(int x, int y, byte mask)
        {
            if (!InRange(x, y)) return;
            int i = y * Width + x; byte old = pass[i];
            if (old == mask) return;
            unchecked { hash += Mix((ulong)i, mask) - Mix((ulong)i, old); }
            pass[i] = mask;
        }

        public void SetPassable(int x, int y, int cls, bool value)
        {
            if (!InRange(x, y)) return;
            byte m = pass[y * Width + x];
            SetMask(x, y, value ? (byte)(m | (1 << cls)) : (byte)(m & ~(1 << cls)));
        }

        // Legal single-cell step for class `cls`: the target cell is passable and a diagonal also needs both corner cells passable.
        public bool CanStep(int x, int y, int dx, int dy, int cls) =>
            Passable(x + dx, y + dy, cls) && (dx == 0 || dy == 0 || (Passable(x + dx, y, cls) && Passable(x, y + dy, cls)));
    }
}
