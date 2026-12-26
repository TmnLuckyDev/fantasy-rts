using UnityEngine;

namespace AshAndIron.Game
{
    // AI-054: the cues. SelectHuman..SelectUndead follow FirstMatchRaces.RaceIndex.
    public enum SoundCue { UiTap, OrderOk, OrderNo, SelectHuman, SelectOrc, SelectDwarf, SelectElf, SelectUndead, Place, Hammer, Built, Trained, Sword, ArrowShot, ArrowHit, Siege, Death, Collapse, Alarm, Victory, Defeat, Gold }

    // AI-054: what the sounds may do, without an AudioSource, so the fixtures can check it. Presentation only; the rules never see any of it.
    public static class FirstMatchSoundRules
    {
        public const string Folder = "AshAndIron/Sound/", PrefsKey = "ai.sound";
        public const int Off = 0, Low = 1, Normal = 2;
        public static readonly string[] LevelNames = { "OFF", "LOW", "NORMAL" };
        // File names and variant counts, as unity/Tools/sound/make_sounds.py writes them.
        public static readonly string[] Files = { "ui_tap", "order_ok", "order_no", "select_human", "select_orc", "select_dwarf", "select_elf", "select_undead", "place", "hammer", "built", "trained", "sword", "arrow_shot", "arrow_hit", "siege", "death", "collapse", "alarm", "victory", "defeat", "gold" };
        public static readonly int[] Variants = { 2, 2, 1, 1, 1, 1, 1, 1, 1, 3, 1, 1, 3, 2, 2, 2, 3, 2, 1, 1, 1, 1 };
        // Shortest time between two starts of one cue, in seconds: a hundred fighters give a steady clatter, not noise.
        public static readonly float[] Gap = { .05f, .12f, .25f, .12f, .12f, .12f, .12f, .12f, .15f, .45f, .5f, .4f, .11f, .12f, .12f, .3f, .18f, .4f, 6f, 1f, 1f, 2f };
        // A busy pool keeps the higher number.
        public static readonly int[] Priority = { 3, 3, 3, 3, 3, 3, 3, 3, 3, 0, 4, 4, 1, 1, 1, 2, 2, 3, 5, 6, 6, 0 };

        public static bool IsBattle(SoundCue c) => c >= SoundCue.Sword && c <= SoundCue.Collapse;
        // One button cycles the levels; from the default the first tap mutes.
        public static int Next(int level) => (level + 1) % LevelNames.Length;
        public static string ButtonLabel => "SOUND\n" + LevelNames[Level];
        public static float Volume(int level) => level <= Off ? 0f : level == Low ? .4f : 1f;

        // The player's saved choice; a device setting, not part of a match or its save.
        static int level = -1;
        public static int Level
        {
            get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, Normal), Off, Normal); return level; }
            set { level = Mathf.Clamp(value, Off, Normal); PlayerPrefs.SetInt(PrefsKey, level); PlayerPrefs.Save(); }
        }
        public static void Forget() => level = -1;

        // AI-457: the in-match MENU switches sound off and back to the level it had (NORMAL after a restart with sound off).
        static int audible = Normal;
        public static string SwitchLabel => Level == Off ? "SOUND: OFF" : "SOUND: ON";
        public static void Toggle() { if (Level == Off) Level = audible; else { audible = Level; Level = Off; } }

        // Full volume within one camera size (orthographic half height, in cells) of the screen centre, silent from 2.2 sizes on.
        public static float DistanceGain(float cells, float cameraSize) => cameraSize <= 0f ? 1f : Mathf.Clamp01((2.2f * cameraSize - cells) / (1.2f * cameraSize));
    }

    // The fixed voice pool and the rate limits. Pure and allocation free: the caller passes the clock and the clip length.
    public sealed class SoundGate
    {
        public const int Voices = 10, BattlePerSecond = 8;
        readonly float[] ends = new float[Voices], started = new float[Voices], last = new float[FirstMatchSoundRules.Files.Length], battle = new float[BattlePerSecond];
        readonly int[] priority = new int[Voices];
        int battleHead;

        public SoundGate() { Reset(); }
        public void Reset()
        {
            for (var i = 0; i < Voices; i++) { ends[i] = -999f; started[i] = -999f; }
            for (var i = 0; i < last.Length; i++) last[i] = -999f;
            for (var i = 0; i < battle.Length; i++) battle[i] = -999f;
        }

        // The voice for a new sound, or -1 when it has to stay silent.
        public int Take(SoundCue cue, float now, float length)
        {
            int c = (int)cue, p = FirstMatchSoundRules.Priority[c];
            if (now - last[c] < FirstMatchSoundRules.Gap[c]) return -1;
            if (FirstMatchSoundRules.IsBattle(cue) && now - battle[battleHead] < 1f) return -1;
            var at = -1;
            for (var i = 0; i < Voices && at < 0; i++) if (ends[i] <= now) at = i;
            if (at < 0)
            {
                for (var i = 0; i < Voices; i++) if (priority[i] < p && (at < 0 || priority[i] < priority[at] || (priority[i] == priority[at] && started[i] < started[at]))) at = i;
                if (at < 0) return -1;
            }
            ends[at] = now + length; started[at] = now; priority[at] = p; last[c] = now;
            if (FirstMatchSoundRules.IsBattle(cue)) { battle[battleHead] = now; battleHead = (battleHead + 1) % BattlePerSecond; }
            return at;
        }
    }
}
