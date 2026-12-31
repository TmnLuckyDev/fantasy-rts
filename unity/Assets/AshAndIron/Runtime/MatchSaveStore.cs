using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum MatchSaveLoadResult { Current, PreviousRestored, PreviousReadOnly, Invalid }

    public static partial class MatchSaveStore
    {
        const string WebCurrentKey = "AshAndIron.FirstMatch.Save.Current";
        const string WebPreviousKey = "AshAndIron.FirstMatch.Save.Previous";
        const string WebSavedAtKey = "AshAndIron.FirstMatch.Save.At"; // AI-092: UTC ticks of the last write, for the menu

        // AI-523: a path ending in ".mission" is the mission's slot, with its own web keys. Each slot holds only its own kind of match.
        public const string MissionSuffix = ".mission";
        static bool MissionSlot(string path) => path != null && path.EndsWith(MissionSuffix, StringComparison.Ordinal);
        static string Web(string path, string key) => MissionSlot(path) ? key.Replace(".FirstMatch.", ".Mission.") : key;

        public static bool HasAny(string path)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return PlayerPrefs.HasKey(Web(path, WebCurrentKey)) || PlayerPrefs.HasKey(Web(path, WebPreviousKey)); }
            catch { return true; }
#else
            return File.Exists(path) || File.Exists(path + ".previous");
#endif
        }

        // AI-092: UTC ticks of the last save, 0 when unknown.
        public static long SavedAtTicks(string path)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return long.TryParse(PlayerPrefs.GetString(Web(path, WebSavedAtKey), ""), out var t) ? t : 0; } catch { return 0; }
#else
            try { return File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0; } catch { return 0; }
#endif
        }

        // AI-451: `beforeFlush` writes the PlayerPrefs that belong to this save, so one autosave flushes them once.
        public static void Save(string path, MatchState state, Action beforeFlush = null)
        {
            if (!IsValid(state)) throw new InvalidDataException("Refusing to persist an invalid match state.");
            if (FirstMatchMissions.Is(state) != MissionSlot(path)) throw new InvalidDataException("A mission and a skirmish have their own save slots.");
#if UNITY_WEBGL && !UNITY_EDITOR
            var current = PlayerPrefs.GetString(Web(path, WebCurrentKey), "");
            if (TryParse(current, out _)) PlayerPrefs.SetString(Web(path, WebPreviousKey), current);
            PlayerPrefs.SetString(Web(path, WebCurrentKey), Text(state));
            PlayerPrefs.SetString(Web(path, WebSavedAtKey), DateTime.UtcNow.Ticks.ToString());
            beforeFlush?.Invoke();
            PlayerPrefs.Save();
#else
            var temp = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temp, Text(state));
            if (File.Exists(path)) File.Replace(temp, path, path + ".previous");
            else File.Move(temp, path);
            if (beforeFlush != null) { beforeFlush(); PlayerPrefs.Save(); }
#endif
        }

        public static bool TryLoad(string path, out MatchState state, out MatchSaveLoadResult result) =>
            TryLoad(path, out state, out result, restorePrevious: true);

        internal static bool TryLoad(string path, out MatchState state, out MatchSaveLoadResult result, bool restorePrevious)
        {
            state = null;
            result = MatchSaveLoadResult.Invalid;
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                var current = PlayerPrefs.GetString(Web(path, WebCurrentKey), "");
                if (TryParse(current, out state) && FirstMatchMissions.Is(state) == MissionSlot(path))
                {
                    result = MatchSaveLoadResult.Current;
                    return true;
                }

                state = null;
                var previous = PlayerPrefs.GetString(Web(path, WebPreviousKey), "");
                if (!TryParse(previous, out var savedPrevious) || FirstMatchMissions.Is(savedPrevious) != MissionSlot(path)) return false;
                state = savedPrevious;
                if (!restorePrevious) { result = MatchSaveLoadResult.PreviousReadOnly; return true; }
                if (!string.IsNullOrEmpty(current)) ArchiveWebValue(current);
                PlayerPrefs.SetString(Web(path, WebCurrentKey), previous);
                PlayerPrefs.Save();
                result = MatchSaveLoadResult.PreviousRestored;
                return true;
            }
            catch
            {
                result = MatchSaveLoadResult.PreviousReadOnly;
                return state != null;
            }
#else
            if (TryRead(path, out state) && FirstMatchMissions.Is(state) == MissionSlot(path))
            {
                result = MatchSaveLoadResult.Current;
                return true;
            }

            state = null;
            string previous = path + ".previous";
            if (!TryRead(previous, out var savedPrevious) || FirstMatchMissions.Is(savedPrevious) != MissionSlot(path)) return false;
            state = savedPrevious;
            if (!restorePrevious) { result = MatchSaveLoadResult.PreviousReadOnly; return true; }
            try
            {
                Quarantine(path);
                File.Copy(previous, path, true);
                result = MatchSaveLoadResult.PreviousRestored;
            }
            catch
            {
                result = MatchSaveLoadResult.PreviousReadOnly;
            }
            return true;
#endif
        }

        public static bool PreserveRecovery(string path)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                if (PlayerPrefs.HasKey(Web(path, WebCurrentKey))) ArchiveWebValue(PlayerPrefs.GetString(Web(path, WebCurrentKey)));
                if (PlayerPrefs.HasKey(Web(path, WebPreviousKey))) ArchiveWebValue(PlayerPrefs.GetString(Web(path, WebPreviousKey)));
                PlayerPrefs.DeleteKey(Web(path, WebCurrentKey));
                PlayerPrefs.DeleteKey(Web(path, WebPreviousKey));
                PlayerPrefs.Save();
                return true;
            }
            catch { return false; }
#else
            try
            {
                PreserveFile(path);
                PreserveFile(path + ".previous");
                return true;
            }
            catch { return false; }
#endif
        }

        // AI-523: the stored text of one generation, "" when there is none.
        internal static string Stored(string path, bool previous)
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return PlayerPrefs.GetString(Web(path, previous ? WebPreviousKey : WebCurrentKey), "");
#else
                var file = previous ? path + ".previous" : path;
                return File.Exists(file) ? File.ReadAllText(file) : "";
#endif
            }
            catch { return ""; }
        }

        // AI-523: drops a mission slot. A skirmish save is never deleted.
        internal static void DeleteMission(string path)
        {
            if (!MissionSlot(path)) return;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.DeleteKey(Web(path, WebCurrentKey));
                PlayerPrefs.DeleteKey(Web(path, WebPreviousKey));
                PlayerPrefs.DeleteKey(Web(path, WebSavedAtKey));
                PlayerPrefs.Save();
#else
                File.Delete(path);
                File.Delete(path + ".previous");
#endif
            }
            catch { }
        }

        public static bool IsValid(MatchState state)
        {
            if (state == null || state.revision != 1 || state.tick < 0 || state.nextId < 12 ||
                state.bank == null || state.bank.Length != 6 || state.used == null || state.used.Length != 2 ||
                state.reserved == null || state.reserved.Length != 2 || state.units == null || state.buildings == null)
                return false;
            var ids = new HashSet<int>();
            int maxId = 0;
            foreach (var entity in state.units)
            {
                if (!ValidEntity(entity, ids)) return false;
                maxId = Math.Max(maxId, entity.id);
            }
            foreach (var entity in state.buildings)
            {
                if (!ValidEntity(entity, ids)) return false;
                maxId = Math.Max(maxId, entity.id);
            }
            foreach (var amount in state.bank) if (amount < 0) return false;
            if (!FirstMatchMissions.Fits(state.mission)) return false; // AI-522: a changed or unknown mission is not resumed
            if (!MapSaveValid(state) || !FirstMatchComputerMemory.Valid(state)) return false;
            return state.nextId > maxId && state.used[0] >= 0 && state.used[1] >= 0 &&
                state.reserved[0] >= 0 && state.reserved[1] >= 0;
        }

        // AI-362: five display names changed; kinds are stored by name, so an older save is rewritten before it is parsed.
        public static string MigrateNames(string json) => json.Replace("Thorin Stoneheart", "Durgan Stoneheart").Replace("Aelindra Moonwhisper", "Aelindra Dawnsong").Replace("Ancient Grove", "Elder Hall").Replace("Sacred Tree", "Seed Grove").Replace("Moon Sanctuary", "Dawn Sanctuary");

        // AI-420: the saved text is the state plus, while one is set, the army rally as one more key. A save without it loads with none.
        [Serializable] sealed class ArmyRallyNote { public MatchArmyRally armyRally = new MatchArmyRally(); }
        // AI-301c: the hero kits are saved the same way; a save without the key has none.
        [Serializable] sealed class KitsNote { public MatchKits kits = new MatchKits(); }
        // AI-522: the mission block, the same way.
        [Serializable] sealed class MissionNote { public MatchMission mission = new MatchMission(); }
        [Serializable] sealed class WallMemoryNote { public List<int> rememberedWalls; }
        public static string Text(MatchState state)
        {
            var json = JsonUtility.ToJson(state);
            if (state.armyRally.on) json = json.Substring(0, json.Length - 1) + "," + JsonUtility.ToJson(new ArmyRallyNote { armyRally = state.armyRally }).Substring(1);
            if (state.kits != null && state.kits.version != 0) json = json.Substring(0, json.Length - 1) + "," + JsonUtility.ToJson(new KitsNote { kits = state.kits }).Substring(1);
            if (state.mission != null && state.mission.version != 0) json = json.Substring(0, json.Length - 1) + "," + JsonUtility.ToJson(new MissionNote { mission = state.mission }).Substring(1);
            if (state.rememberedWalls?.Count > 0) json = json.Substring(0, json.Length - 1) + "," + JsonUtility.ToJson(new WallMemoryNote { rememberedWalls = state.rememberedWalls }).Substring(1);
            return WriteArmyGroups(json, state);
        }

        public static MatchState Parse(string json)
        {
            var state = JsonUtility.FromJson<MatchState>(MigrateNames(json));
            if (state != null) state.armyRally = JsonUtility.FromJson<ArmyRallyNote>(json).armyRally ?? new MatchArmyRally();
            if (state != null) state.armyGroups = ReadArmyGroups(json, state);
            if (state != null) state.kits = FirstMatchKits.Clean(state, JsonUtility.FromJson<KitsNote>(json).kits);
            if (state != null) state.mission = JsonUtility.FromJson<MissionNote>(json).mission ?? new MatchMission();
            if (state != null)
            {
                state.rememberedWalls = JsonUtility.FromJson<WallMemoryNote>(json).rememberedWalls;
                FirstMatchWalls.RestoreLegacyWallMemory(state);
            }
            // AI-491: AI-480 briefly saved halls with up to 2250 HP. Keep saved damage in the current HP range.
            if (state?.units != null)
                foreach (var unit in state.units)
                    if (unit != null && unit.hp > FirstMatchRaces.HallHitPoints && FirstMatchSimulation.IsHeadquarters(unit))
                        unit.hp = FirstMatchRaces.HallHitPoints;
            return state;
        }

        static bool TryRead(string path, out MatchState state)
        {
            state = null;
            try
            {
                if (!File.Exists(path)) return false;
                var candidate = Parse(File.ReadAllText(path));
                if (!IsValid(candidate)) return false;
                state = candidate;
                return true;
            }
            catch { return false; }
        }

        static bool TryParse(string json, out MatchState state)
        {
            state = null;
            try
            {
                if (string.IsNullOrEmpty(json)) return false;
                var candidate = Parse(json);
                if (!IsValid(candidate)) return false;
                state = candidate;
                return true;
            }
            catch { return false; }
        }

        static void ArchiveWebValue(string value)
        {
            var key = "AshAndIron.FirstMatch.Save.Invalid." + Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key, value);
        }

        static void PreserveFile(string path)
        {
            if (File.Exists(path))
                File.Copy(path, path + ".invalid-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"), false);
        }

        // AI-144: a save that names a map must name one that loads, and every unit and building must stand inside its grid.
        // First Land (and a save without a settings block) is checked as before.
        static bool MapSaveValid(MatchState state)
        {
            var m = state.settings;
            if (m == null || m.version < FirstMatchSettings.Version || string.IsNullOrEmpty(m.map) || m.map == FirstMatchSettings.FirstLand) return true;
            var terrain = FirstMatchTerrain.Of(state);
            if (terrain == null) return false;
            foreach (var u in state.units) if (!terrain.InBounds(u.x, u.y)) return false;
            foreach (var b in state.buildings) if (!terrain.InBounds(b.x, b.y)) return false;
            return true;
        }

        static bool ValidEntity(MatchUnit entity, HashSet<int> ids)
        {
            return entity != null && entity.id > 0 && entity.team >= 0 && entity.team <= 1 &&
                entity.hp > 0 && !string.IsNullOrEmpty(entity.kind) && ids.Add(entity.id);
        }

        static void Quarantine(string path)
        {
            if (!File.Exists(path)) return;
            File.Copy(path, path + ".invalid-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"), false);
        }
    }
}
