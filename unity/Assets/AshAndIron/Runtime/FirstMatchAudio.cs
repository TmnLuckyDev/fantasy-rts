using UnityEngine;

namespace AshAndIron.Game
{
    // AI-054: plays the cues through a fixed set of 2D voices. The clips are loaded once; nothing is allocated when a sound starts.
    public sealed class FirstMatchAudio
    {
        readonly SoundGate gate = new SoundGate();
        readonly AudioSource[] voices = new AudioSource[SoundGate.Voices];
        readonly AudioClip[][] clips = new AudioClip[FirstMatchSoundRules.Files.Length][];
        readonly int[] next = new int[FirstMatchSoundRules.Files.Length];
        public int Started { get; private set; }

        public FirstMatchAudio()
        {
            var root = new GameObject("sound voices");
            for (var i = 0; i < voices.Length; i++) { var v = voices[i] = root.AddComponent<AudioSource>(); v.playOnAwake = false; v.loop = false; v.spatialBlend = 0f; }
            for (var c = 0; c < clips.Length; c++)
            {
                clips[c] = new AudioClip[FirstMatchSoundRules.Variants[c]];
                for (var i = 0; i < clips[c].Length; i++) clips[c][i] = Load(FirstMatchSoundRules.Files[c] + "_" + (i + 1));
            }
        }

        // AI-426: the cues are stored as their WAV bytes and never pass an audio importer: the Web build's AAC turned one into a
        // click eight times over full scale and took up to 7 dB off others. null when the data is missing or not 16 bit mono PCM.
        public static AudioClip Load(string name)
        {
            var asset = Resources.Load<TextAsset>(FirstMatchSoundRules.Folder + name);
            if (asset == null) return null;
            var b = asset.bytes;
            Resources.UnloadAsset(asset);
            // the 44 byte header make_sounds.py writes: format 1 (PCM), 1 channel, 16 bit, "data" chunk at 36
            if (b.Length < 46 || b[0] != 'R' || b[20] != 1 || b[22] != 1 || b[34] != 16 || b[36] != 'd') return null;
            var data = new float[(b.Length - 44) / 2];
            for (var i = 0; i < data.Length; i++) data[i] = (short)(b[44 + 2 * i] | b[45 + 2 * i] << 8) / 32767f;
            var clip = AudioClip.Create(name, data.Length, 1, b[24] | b[25] << 8 | b[26] << 16, false);
            clip.SetData(data, 0);
            return clip;
        }

        // gain = the distance factor (1 for interface sounds). True when a voice started.
        public bool Play(SoundCue cue, float gain = 1f)
        {
            float volume = FirstMatchSoundRules.Volume(FirstMatchSoundRules.Level) * gain;
            if (volume <= .02f) return false;
            var set = clips[(int)cue]; var clip = set[next[(int)cue]];
            if (clip == null) return false;
            var at = gate.Take(cue, Time.unscaledTime, clip.length);
            if (at < 0) return false;
            next[(int)cue] = (next[(int)cue] + 1) % set.Length;
            var voice = voices[at]; voice.Stop(); voice.clip = clip; voice.volume = volume; voice.Play();
            Started++;
            return true;
        }
    }
}
