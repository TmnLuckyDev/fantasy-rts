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
                for (var i = 0; i < clips[c].Length; i++) clips[c][i] = Resources.Load<AudioClip>(FirstMatchSoundRules.Folder + FirstMatchSoundRules.Files[c] + "_" + (i + 1));
            }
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
