using System;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height)
        { this.x = x; this.y = y; this.width = width; this.height = height; }
        public float xMin { get => x; set { float right = xMax; x = value; width = right - x; } }
        public float yMin { get => y; set { float bottom = yMax; y = value; height = bottom - y; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public static Rect zero => default;
        public static Rect MinMaxRect(float l, float t, float r, float b) => new Rect(l, t, r - l, b - t);
    }

    public static class Mathf
    {
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
        public static float Ceil(float v) => MathF.Ceiling(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static float Round(float v) => MathF.Round(v);
    }

    public static class PlayerPrefs
    {
        public static int GetInt(string key, int fallback) => fallback;
        public static void SetInt(string key, int value) { }
        public static void Save() { }
    }
}

namespace AshAndIron.Game.Rules
{
    public static class MatchSetup
    {
        public const string Orc = "orc", Easy = "Easy", Normal = "Normal", Hard = "Hard";
    }
    public enum Role { Pathfinder, Vanguard }
    public static class FirstMatchRaces
    {
        public const string Dwarf = "dwarf", Elf = "elf", Undead = "undead";
        public static readonly string[] AllRaceIds = new string[5];
        public const string MountainHall = "", AncientGrove = "", Necropolis = "";
        public static string Kind(string race, Role role) => throw new NotSupportedException();
    }
    public static class FirstMatchSettings { public const string FirstLand = "First Land"; }
}

namespace AshAndIron.Game.View
{
    public static class RoomCodes { public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; }
    public enum RematchStatus { Unavailable, Ready, Waiting, Requested, Starting, Failed, OpponentLeft, ConnectionLost }
}

namespace AshAndIron.Game
{
    public static class FirstMatchGesture
    {
        public static float ControlHeight(float scale) => Math.Max(48, 48 / Math.Max(scale, .1f));
    }
    public static class FirstMatchKits { public const int Slots = 3; }
    public static class FirstMatchCombatFx { public static bool ReducedMotion; }
    public static class FirstMatchSoundRules { public static int Level; public static string[] LevelNames; }
    public static class FirstMatchGoal { public const string HowLine = ""; }
    public static class FirstMatchHudIcons { public const string Workers = "", Build = "", Recruit = "", Attack = ""; }
    public static class MatchSettingsForm { public const int Rows = 6; }
    public struct SaveInfo { public int Tick; public long SavedAtTicks; public string Map; }
}
