using System;
using UnityEngine;

namespace AshAndIron.Game.Rules
{
    public static class FirstMatchPath
    {
        public static Vector2Int NextStep(int x, int y, int targetX, int targetY)
        {
            int dx = Math.Sign(targetX - x), dy = Math.Sign(targetY - y);
            if (dx == 0 && dy == 0) return new Vector2Int(x, y);
            int nextX = x + dx, nextY = y + dy;
            if ((nextX == 17 || nextX == 18) && (nextY < 11 || nextY > 14))
            {
                nextX = x;
                nextY = Math.Clamp(y, 11, 14);
            }
            return new Vector2Int(Math.Clamp(nextX, 1, 34), Math.Clamp(nextY, 1, 24));
        }
    }
}
