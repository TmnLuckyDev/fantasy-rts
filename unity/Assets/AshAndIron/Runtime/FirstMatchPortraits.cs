using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-537: who looks like what. A painted portrait at Resources/portraits/<key>.png replaces the stand-in, which is the
    // portrait of a unit of the given kind (hero art for Aldren and Nera) in a frame of the person's own colour.
    public static class FirstMatchPortraits
    {
        public sealed class Look
        {
            public readonly string Key;
            public readonly Role Role;
            public readonly int Team;
            public readonly Color Frame;
            public Look(string key, Role role, int team, int rgb)
            { Key = key; Role = role; Team = team; Frame = new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f); }
        }

        static readonly Look[] All =
        {
            new Look("aldren", Role.Vanguard, 0, 0x3D6CC4),
            new Look("nera", Role.Pathfinder, 0, 0x4C9A62),
            new Look("oda", Role.Worker, 0, 0xB07A45),
            new Look("hob", Role.Blade, 0, 0x8E9BA8),
            new Look("tam", Role.Worker, 0, 0x3FA3A0),
            new Look("wat", Role.Worker, 0, 0xD6CBB0),
            new Look("jory", Role.Blade, 0, 0x7E8C52),
            new Look("bess", Role.Worker, 0, 0xC8705A),
            new Look("oll", Role.Ranged, 0, 0x4F7F99),
            new Look("villager", Role.Worker, 0, 0x8C7B66),
            new Look("pikeman", Role.Polearm, 0, 0x6F7E99),
            new Look("corven", Role.Heavy, 0, 0x8457A8),
            new Look("gorak", Role.Vanguard, 1, 0xB23A2B),
        };
        static readonly Dictionary<string, Texture2D> painted = new Dictionary<string, Texture2D>();

        // By key, or by any word of the speaker's name ("Gammer Oll", "Aldren the Warden"). Null for a stranger.
        public static Look Of(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var word in name.ToLowerInvariant().Split(' '))
                foreach (var look in All)
                    if (look.Key == word) return look;
            return null;
        }

        // The unit that stands for a speaker: the named person if the mission has one alive, else one of the table's kind.
        public static MatchUnit Face(MatchState s, string speaker)
        {
            if (FirstMatchMissions.Is(s))
                foreach (var e in s.mission.tagged)
                    if (e.name == speaker && s.units.Find(u => u.id == e.id && u.hp > 0) is { } person) return person;
            var look = Of(speaker);
            return look == null ? null : new MatchUnit { kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, look.Team), look.Role), team = look.Team };
        }

        public static Texture2D Painted(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!painted.TryGetValue(key, out var t)) painted[key] = t = Resources.Load<Texture2D>("portraits/" + key);
            return t;
        }
    }
}
