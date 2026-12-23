using System.Collections.Generic;
using System.Runtime.InteropServices;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-054: decides when a sound plays, from what the screen already shows: order counters, the selection, the combat effects, the
    // attack alert and the outcome. It only reads the match. Battle sounds come from FirstMatchCombatFx, which applies the fog.
    public sealed partial class FirstMatchRuntime
    {
        public const float HammerSeconds = .55f;
        FirstMatchAudio sound;
        System.Action<SoundCue, int, int> worldCue;
        MatchState soundState;
        int heardOrders, heardRejects, heardAlarm, heardGold, heardSite;
        bool heardOutcome;
        float nextHammer;
        readonly List<int> heardSelection = new List<int>();

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void AshAndIronUnlockAudio();
#endif

        void StartSound()
        {
            sound = new FirstMatchAudio(); worldCue = PlayWorld;
            if (gameCamera != null && FindAnyObjectByType<AudioListener>() == null) gameCamera.gameObject.AddComponent<AudioListener>();
#if UNITY_WEBGL && !UNITY_EDITOR
            AshAndIronUnlockAudio(); // browsers start audio only after a touch: the first one resumes the context
#endif
        }

        // Every HUD and menu button takes its press with Event.Use(); that press is the tap sound.
        void OnGUI()
        {
            bool press = Event.current.type == EventType.MouseDown && Event.current.button == FirstMatchPointer.Left;
            DrawGui();
            if (press && Event.current.type == EventType.Used) sound?.Play(SoundCue.UiTap);
        }

        // A sound at a map cell: quieter the farther it is from the middle of the screen. The caller has already applied the fog.
        void PlayWorld(SoundCue cue, int x, int y)
        {
            if (sound == null || gameCamera == null) return;
            var p = gameCamera.transform.position;
            float dx = x - p.x, dz = y - (p.z + CameraGroundForward);
            sound.Play(cue, FirstMatchSoundRules.DistanceGain(Mathf.Sqrt(dx * dx + dz * dz), gameCamera.orthographicSize));
        }

        void SoundFrame()
        {
            if (sound == null || state == null) return;
            if (presentation != null) presentation.CombatFx.Sound = worldCue;
            if (!ReferenceEquals(soundState, state)) // a new or loaded match makes no noise about what it already holds
            {
                soundState = state; heardOrders = orderSeq; heardRejects = rejectSeq; heardOutcome = state.outcome.Length > 0;
                heardGold = state.stats.gathered.Length > 0 ? state.stats.gathered[0] : 0; heardAlarm = NewestAlarm(); heardSelection.Clear(); heardSite = -1;
                return;
            }
            if (orderSeq != heardOrders) { heardOrders = orderSeq; sound.Play(SoundCue.OrderOk); }
            if (rejectSeq != heardRejects) { heardRejects = rejectSeq; sound.Play(SoundCue.OrderNo); }
            HearSelection();
            if (!heardOutcome && state.outcome.Length > 0) { heardOutcome = true; if (state.outcome != "Draw") sound.Play(state.outcome == "Victory" ? SoundCue.Victory : SoundCue.Defeat); }
            var gold = state.stats.gathered.Length > 0 ? state.stats.gathered[0] : 0;
            if (gold != heardGold) { if (gold > heardGold) sound.Play(SoundCue.Gold); heardGold = gold; }
            HearAlarm();
            if (!paused && state.outcome.Length == 0 && Time.unscaledTime >= nextHammer && (flow == null || !flow.Blocking)) { nextHammer = Time.unscaledTime + HammerSeconds; HearHammer(); }
        }

        // A tone when a unit or building that was not selected before becomes selected; losing units from a group stays silent.
        void HearSelection()
        {
            int primary = selectedGroup.Count > 0 ? selectedGroup[0] : selected;
            bool fresh = siteSel > 0 && siteSel != heardSite;
            if (primary > 0 && !heardSelection.Contains(primary)) { var u = state.units.Find(v => v.id == primary); fresh |= u != null && u.team == FirstMatchRaces.PlayerTeam; }
            heardSite = siteSel;
            if (selectedGroup.Count > 0) { if (!SameSelection()) { heardSelection.Clear(); heardSelection.AddRange(selectedGroup); } }
            else if (heardSelection.Count != 1 || heardSelection[0] != selected) { heardSelection.Clear(); heardSelection.Add(selected); }
            if (fresh) sound.Play((SoundCue)((int)SoundCue.SelectHuman + Mathf.Clamp(FirstMatchRaces.RaceIndex(FirstMatchRaces.RaceOf(state, FirstMatchRaces.PlayerTeam)), 0, 4)));
        }

        bool SameSelection()
        {
            if (heardSelection.Count != selectedGroup.Count) return false;
            for (var i = 0; i < selectedGroup.Count; i++) if (heardSelection[i] != selectedGroup[i]) return false;
            return true;
        }

        int NewestAlarm()
        {
            var live = attackAlert.Visible; var newest = heardAlarm;
            for (var i = 0; i < live.Count; i++) if (live[i].Id > newest) newest = live[i].Id;
            return newest;
        }

        // The horn sounds for a new attack alert whose spot is not on the screen.
        void HearAlarm()
        {
            var live = attackAlert.Visible;
            if (live.Count == 0 || gameCamera == null) return;
            var h = Hud(); var away = false; var newest = heardAlarm;
            for (var i = 0; i < live.Count; i++)
            {
                var a = live[i];
                if (a.Id <= heardAlarm) continue;
                if (a.Id > newest) newest = a.Id;
                var at = gameCamera.WorldToScreenPoint(new Vector3(a.X, 0, a.Y));
                away |= !FirstMatchAttackAlert.InLand(at.x, at.y, Screen.width, Screen.height, h.BottomPixels, h.TopPixels);
            }
            heardAlarm = newest;
            if (away) sound.Play(SoundCue.Alarm);
        }

        // One hammer blow for the worker at its site that is nearest to the screen centre and that the fog shows.
        void HearHammer()
        {
            if (gameCamera == null) return;
            var p = gameCamera.transform.position; float cx = p.x, cz = p.z + CameraGroundForward, best = float.MaxValue; int bx = 0, by = 0;
            for (var i = 0; i < state.units.Count; i++)
            {
                var u = state.units[i];
                if (u.hp <= 0 || (u.order != "Build" && u.order != FirstMatchSimulation.RepairOrder)) continue;
                float d = (u.x - cx) * (u.x - cx) + (u.y - cz) * (u.y - cz);
                if (d >= best || FirstMatchBuilderView.Site(state, u, new Vector2(u.x, u.y)) == null) continue;
                if (u.team != FirstMatchRaces.PlayerTeam && !FirstMatchSimulation.TeamSees(state, FirstMatchRaces.PlayerTeam, u)) continue;
                best = d; bx = u.x; by = u.y;
            }
            if (best < float.MaxValue) PlayWorld(SoundCue.Hammer, bx, by);
        }
    }
}
