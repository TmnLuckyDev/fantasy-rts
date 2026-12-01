using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum MatchSaveLoadResult { Current, PreviousRestored, PreviousReadOnly, Invalid }

    public static class MatchSaveStore
    {
        public static void Save(string path, MatchState state)
        {
            if (!IsValid(state)) throw new InvalidDataException("Refusing to persist an invalid match state.");
            var temp = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temp, JsonUtility.ToJson(state));
            if (File.Exists(path)) File.Replace(temp, path, path + ".previous");
            else File.Move(temp, path);
        }

        public static bool TryLoad(string path, out MatchState state, out MatchSaveLoadResult result)
        {
            state = null;
            result = MatchSaveLoadResult.Invalid;
            if (TryRead(path, out state))
            {
                result = MatchSaveLoadResult.Current;
                return true;
            }

            string previous = path + ".previous";
            if (!TryRead(previous, out var savedPrevious)) return false;
            state = savedPrevious;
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
            return state.nextId > maxId && state.used[0] >= 0 && state.used[1] >= 0 &&
                state.reserved[0] >= 0 && state.reserved[1] >= 0;
        }

        static bool TryRead(string path, out MatchState state)
        {
            state = null;
            try
            {
                if (!File.Exists(path)) return false;
                var candidate = JsonUtility.FromJson<MatchState>(File.ReadAllText(path));
                if (!IsValid(candidate)) return false;
                state = candidate;
                return true;
            }
            catch { return false; }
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
