namespace AshAndIron.Scale.Render
{
    /// <summary>Touch picking reads the interpolated display buffer, never raw sim positions (ai-150 2.9), so the marker never leads the body.</summary>
    public static class ScalePicker
    {
        /// <summary>Nearest unit to world (x, z) within radius r on the display buffer; ties by smaller stable ID. Returns the display index or -1.</summary>
        public static int Pick(ScaleDisplayUnits d, float x, float z, float r)
        {
            var best = -1; var bestD = r * r; var bestSid = int.MaxValue;
            for (var i = 0; i < d.Count; i++)
            {
                var dx = d.X[i] - x; var dz = d.Z[i] - z; var d2 = dx * dx + dz * dz;
                if (d2 < bestD || (d2 == bestD && d.StableId[i] < bestSid)) { best = i; bestD = d2; bestSid = d.StableId[i]; }
            }
            return best;
        }
    }
}
