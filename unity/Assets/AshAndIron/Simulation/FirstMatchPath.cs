using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-036 (R17-U01): grid routing over the static first-land terrain. One cell per step, 8-connected, no rock
    // corner cutting. A cached breadth-first distance field per goal makes every step optimal; the direct diagonal
    // step is preferred on ties, so open-ground movement is unchanged. Only static, publicly known terrain is used.
    public static class FirstMatchPath
    {
        public const int Width = 36, Height = 26;
        // det-ok: Fixed X offsets for the First Land neighbor order.
        static readonly int[] DirX = { 0, -1, 1, 0, -1, 1, -1, 1 };
        // det-ok: Fixed Y offsets for the First Land neighbor order.
        static readonly int[] DirY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        // det-ok: Locked memo of pure distance fields keyed by goal on the fixed First Land grid.
        static readonly Dictionary<int, int[]> Fields = new Dictionary<int, int[]>();

        public static bool IsDeposit(int x, int y) =>
            (x == 2 && (y == 9 || y == 17)) || (x == 9 && y == 18) || (x == 33 && (y == 9 || y == 17)) || (x == 26 && y == 18);

        public static bool IsPassable(int x, int y)
        {
            if (x < 1 || y < 1 || x > Width - 2 || y > Height - 2) return false;
            if ((x == 17 || x == 18) && (y < 11 || y > 14)) return false;
            return !IsDeposit(x, y);
        }

        // Legal single-cell step onto a passable cell; a diagonal also needs both orthogonal corner cells open.
        public static bool CanStep(int x, int y, int dx, int dy) =>
            IsPassable(x + dx, y + dy) && (dx == 0 || dy == 0 || (IsPassable(x + dx, y) && IsPassable(x, y + dy)));

        public static int Distance(int x, int y, int targetX, int targetY)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return -1;
            return Field(targetX, targetY)[y * Width + x];
        }

        public static Cell NextStep(int x, int y, int targetX, int targetY) => NextStep(x, y, targetX, targetY, null);

        public static Cell NextStep(int x, int y, int targetX, int targetY, Func<int, int, bool> blocked)
        {
            if (x == targetX && y == targetY) return new Cell(x, y);
            var field = Field(targetX, targetY);
            int current = x >= 0 && y >= 0 && x < Width && y < Height ? field[y * Width + x] : -1;
            int best = -1, bestX = x, bestY = y;
            int gx = Math.Sign(targetX - x), gy = Math.Sign(targetY - y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gx : DirX[i], dy = i < 0 ? gy : DirY[i];
                if ((dx == 0 && dy == 0) || !CanStep(x, y, dx, dy)) continue;
                int nx = x + dx, ny = y + dy, d = field[ny * Width + nx];
                if (d < 0 || (blocked != null && blocked(nx, ny))) continue;
                if (best < 0 || d < best) { best = d; bestX = nx; bestY = ny; }
            }
            if (best < 0 || (current >= 0 && best >= current)) return new Cell(x, y);
            return new Cell(bestX, bestY);
        }

        static int[] Field(int targetX, int targetY)
        {
            targetX = Math.Clamp(targetX, 0, Width - 1); targetY = Math.Clamp(targetY, 0, Height - 1);
            int key = targetY * Width + targetX;
            // AI-219 (Q-P7): a field is a pure function of the fixed first-land board and its goal, so this process-wide cache is immutable-by-goal; the lock makes the fill safe.
            lock (Fields) return Field(key);
        }

        static int[] Field(int key)
        {
            if (Fields.TryGetValue(key, out var field)) return field;
            field = new int[Width * Height];
            for (int i = 0; i < field.Length; i++) field[i] = -1;
            var queue = new Queue<int>();
            field[key] = 0; queue.Enqueue(key);
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(), cx = cell % Width, cy = cell / Width;
                for (int i = 0; i < 8; i++)
                {
                    int nx = cx - DirX[i], ny = cy - DirY[i];
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || field[ny * Width + nx] >= 0) continue;
                    // A step from (nx,ny) by (DirX,DirY) lands on the cell; the goal itself may be an impassable deposit.
                    if (!IsPassable(nx, ny)) continue;
                    if (cell != key && !IsPassable(cx, cy)) continue;
                    if (DirX[i] != 0 && DirY[i] != 0 && (!IsPassable(nx + DirX[i], ny) || !IsPassable(nx, ny + DirY[i]))) continue;
                    field[ny * Width + nx] = field[cell] + 1;
                    queue.Enqueue(ny * Width + nx);
                }
            }
            Fields[key] = field;
            return field;
        }
    }
}
