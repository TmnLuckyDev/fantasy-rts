using System;

namespace AshAndIron.Game.Rules
{
    // AI-219 (Q-P6): the logical grid cell of the rules, an own integer struct so Simulation/ needs no engine type. It replaces
    // UnityEngine.Vector2Int one for one (same members, same "(x, y)" text, same equality and hash).
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x, y;
        public Cell(int x, int y) { this.x = x; this.y = y; }
        public bool Equals(Cell o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Cell c && Equals(c);
        // det-ok: This value-type override hashes only the two integer coordinates.
        public override int GetHashCode() => x * 23 ^ y;
        public override string ToString() => "(" + x + ", " + y + ")";
        public static bool operator ==(Cell a, Cell b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Cell a, Cell b) => !(a == b);
    }
}
