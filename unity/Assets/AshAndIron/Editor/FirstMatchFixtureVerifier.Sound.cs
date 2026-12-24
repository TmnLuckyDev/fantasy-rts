using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-054 sound: every cue has its clips; the combat effects and the match's own appearances raise the right cue, and nothing the fog
// hides; the rate limits and the voice pool hold; volume falls with the distance; the chosen level is saved.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunSound() { var k = new StringBuilder(); VerifySound(k); Debug.Log("AI054_SOUND_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifySound(StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try { SoundFiles(); SoundLimits(); SoundEvents(); SoundFog(); SoundSetting(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" sound=1");
    }

    static void SoundFiles()
    {
        int cues = Enum.GetValues(typeof(SoundCue)).Length, files = 0;
        foreach (var n in new[] { FirstMatchSoundRules.Files.Length, FirstMatchSoundRules.Variants.Length, FirstMatchSoundRules.Gap.Length, FirstMatchSoundRules.Priority.Length }) Equal(cues, n, "sound: a row per cue");
        for (int c = 0; c < cues; c++)
            for (int i = 1; i <= FirstMatchSoundRules.Variants[c]; i++, files++)
            {
                var name = FirstMatchSoundRules.Files[c] + "_" + i;
                var raw = Resources.Load<TextAsset>(FirstMatchSoundRules.Folder + name);
                True(raw != null, "sound: data " + name);
                var bytes = raw.bytes; int filePeak = 0;
                for (int k = 44; k + 1 < bytes.Length; k += 2) filePeak = Math.Max(filePeak, Math.Abs((int)BitConverter.ToInt16(bytes, k)));
                var clip = FirstMatchAudio.Load(name);
                True(clip != null && clip.channels == 1 && clip.frequency == 24000 && clip.samples == (bytes.Length - 44) / 2 && clip.length < 2.6f, "sound: clip " + name);
                var data = new float[clip.samples]; True(clip.GetData(data, 0), "sound: samples of " + name);
                float peak = 0f; foreach (var v in data) peak = Math.Max(peak, Math.Abs(v));
                True(peak <= 1f && filePeak > 0 && Math.Abs(peak * 32767f - filePeak) < 1f, "sound: the clip holds the file's level, " + name + " " + peak);
                True(data[0] == 0f && data[data.Length - 1] == 0f, "sound: " + name + " starts and ends at zero");
                UnityEngine.Object.DestroyImmediate(clip);
            }
        Equal(files, Resources.LoadAll<TextAsset>("AshAndIron/Sound").Length, "sound: no data in the folder is unused");
        // AI-426: an imported AudioClip would go through the platform's lossy codec again
        Equal(0, Resources.LoadAll<AudioClip>("AshAndIron/Sound").Length, "sound: no imported audio clip in the folder");
    }

    static void SoundLimits()
    {
        var gate = new SoundGate();
        True(gate.Take(SoundCue.Sword, 0f, .16f) >= 0, "sound: first sword");
        True(gate.Take(SoundCue.Sword, .05f, .16f) < 0, "sound: a second sword inside its gap is dropped");
        gate.Reset();
        int started = 0; // a hundred fighters for one second: 100 sword, arrow and death requests
        for (int i = 0; i < 100; i++) foreach (var c in new[] { SoundCue.Sword, SoundCue.ArrowShot, SoundCue.Death }) if (gate.Take(c, i * .01f, .2f) >= 0) started++;
        Equal(SoundGate.BattlePerSecond, started, "sound: the battle cap per second");
        True(gate.Take(SoundCue.OrderOk, .99f, .18f) >= 0, "sound: an interface sound is not held by the battle cap");
        gate.Reset();
        for (int i = 0; i < SoundGate.Voices; i++) True(gate.Take(i < 3 ? (SoundCue)((int)SoundCue.Sword + i) : (SoundCue)((int)SoundCue.OrderOk + i - 3), 0f, 5f) >= 0, "sound: voice " + i);
        True(gate.Take(SoundCue.Gold, .5f, .1f) < 0, "sound: a full pool drops the quiet delivery");
        True(gate.Take(SoundCue.Alarm, .5f, .8f) >= 0, "sound: the alarm takes a voice from a lesser sound");
        Equal(1f, FirstMatchSoundRules.DistanceGain(0f, 6f), "sound: full volume at the centre");
        Equal(1f, FirstMatchSoundRules.DistanceGain(6f, 6f), "sound: full volume one camera size out");
        float mid = FirstMatchSoundRules.DistanceGain(9.6f, 6f);
        True(mid > .45f && mid < .55f, "sound: half way out is half as loud (" + mid + ")");
        Equal(0f, FirstMatchSoundRules.DistanceGain(13.3f, 6f), "sound: silent far away");
    }

    static List<SoundCue> Heard(FirstMatchCombatFx fx) { var list = new List<SoundCue>(); fx.Sound = (c, x, y) => list.Add(c); return list; }

    static void SoundEvents()
    {
        var fx = NewFx();
        try
        {
            var s = FxDuel(); var heard = Heard(fx); int strikes = 0; fx.Observe(s, 0);
            Equal(0, heard.Count, "sound: a first look at a match is silent");
            for (int i = 0; i < 600 && s.units.Exists(u => u.id == 41); i++) FxStep(s, fx, ref strikes);
            True(heard.Contains(SoundCue.Sword), "sound: a melee strike");
            True(heard.Contains(SoundCue.Death), "sound: a killed unit");
        }
        finally { DropFx(fx); }
        fx = NewFx();
        try
        {
            var s = Arena(); Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); Unit(s, 41, 1, "Grunt", 14, 13, "Stop");
            var heard = Heard(fx); int strikes = 0; fx.Observe(s, 0);
            for (int i = 0; i < 12; i++) FxStep(s, fx, ref strikes);
            True(heard.Contains(SoundCue.ArrowShot) && heard.Contains(SoundCue.ArrowHit), "sound: an arrow is heard leaving and landing");
        }
        finally { DropFx(fx); }
        fx = NewFx();
        try
        {
            var s = Arena(); var heard = Heard(fx); fx.Observe(s, 0);
            var farm = new MatchUnit { id = 90, team = 0, kind = "Farm", x = 5, y = 5, hp = 100, order = "Building" };
            System.Action step = () => { s.tick++; var before = JsonUtility.ToJson(s); fx.Observe(s, FxNow(s)); Equal(before, JsonUtility.ToJson(s), "sound: listening never writes the match"); };
            s.buildings.Add(farm); step();
            farm.order = "Ready"; step();
            Unit(s, 91, 0, "Footman", 6, 6); step();
            Unit(s, 92, 1, "Grunt", 30, 20, "Stop"); step();
            Equal("Place,Built,Trained", string.Join(",", heard), "sound: foundation, finished building, trained unit; nothing for the enemy");
            heard.Clear(); farm.hp = 0; s.buildings.Remove(farm); step();
            Equal("Collapse", string.Join(",", heard), "sound: a destroyed building");
            heard.Clear(); s.units.RemoveAll(u => u.id == 91); step();
            Equal(0, heard.Count, "sound: a unit that leaves with hit points (dismissed, embarked) is silent");
        }
        finally { DropFx(fx); }
    }

    static void SoundFog()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); Troop(s, 40, 0, FirstMatchTroops.Archer, 14, 13); Troop(s, 41, 1, FirstMatchTroops.Archer, 10, 13);
            var heard = Heard(fx); fx.Observe(s, 0);
            var shots = new List<int>(); fx.Sound = (c, x, y) => { heard.Add(c); shots.Add(x); };
            for (int i = 0; i < 12; i++) { FirstMatchSimulation.Step(s, NoThink); Array.Clear(s.humanVisibility, 0, s.humanVisibility.Length); fx.Observe(s, FxNow(s)); }
            True(heard.Count > 0, "sound: the player's own fighter is heard in the dark");
            True(!shots.Contains(10), "sound: nothing is heard from a cell the fog hides");
        }
        finally { DropFx(fx); }
    }

    static void SoundSetting()
    {
        bool had = PlayerPrefs.HasKey(FirstMatchSoundRules.PrefsKey); int was = PlayerPrefs.GetInt(FirstMatchSoundRules.PrefsKey);
        try
        {
            PlayerPrefs.DeleteKey(FirstMatchSoundRules.PrefsKey); FirstMatchSoundRules.Forget();
            Equal(FirstMatchSoundRules.Normal, FirstMatchSoundRules.Level, "sound: normal by default");
            foreach (var level in new[] { FirstMatchSoundRules.Off, FirstMatchSoundRules.Low, FirstMatchSoundRules.Normal })
            {
                FirstMatchSoundRules.Level = level; FirstMatchSoundRules.Forget();
                Equal(level, FirstMatchSoundRules.Level, "sound: the chosen level is saved");
            }
            Equal(FirstMatchSoundRules.Off, FirstMatchSoundRules.Next(FirstMatchSoundRules.Normal), "sound: the first tap mutes");
            Equal(FirstMatchSoundRules.Low, FirstMatchSoundRules.Next(FirstMatchSoundRules.Off), "sound: then low");
            True(FirstMatchSoundRules.Volume(FirstMatchSoundRules.Off) == 0f && FirstMatchSoundRules.Volume(FirstMatchSoundRules.Low) > 0f
                && FirstMatchSoundRules.Volume(FirstMatchSoundRules.Low) < FirstMatchSoundRules.Volume(FirstMatchSoundRules.Normal), "sound: off, low and normal volumes");
        }
        finally
        {
            if (had) PlayerPrefs.SetInt(FirstMatchSoundRules.PrefsKey, was); else PlayerPrefs.DeleteKey(FirstMatchSoundRules.PrefsKey);
            PlayerPrefs.Save(); FirstMatchSoundRules.Forget();
        }
    }
}
