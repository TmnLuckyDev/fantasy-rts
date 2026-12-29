using System;
using System.IO;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public static class FirstMatchEconomyInfo
    {
        public const int TicksPerSecond = 20;
        public const int WindowTicks = 60 * TicksPerSecond;
        const int PanelRows = 6;

        public static Rect ResourceTarget(HudLayout hud, int resource)
        {
            var target = hud.Resources[resource];
            target.y = hud.InsetT;
            target.height = Mathf.Min(hud.ControlH, hud.Notice.y - hud.InsetT); // AI-451: wide layouts put the top line beside the badges
            return target;
        }

        public static Rect Panel(HudLayout hud, bool online)
        {
            float left = hud.InsetL + FirstMatchHud.Margin;
            float top = FirstMatchGoal.SlotTop(hud, online) + FirstMatchHud.Gap;
            float width = Mathf.Min(288f, hud.Width - hud.InsetR - FirstMatchHud.Margin - left);
            float height = PanelRows * LineHeight(hud) + 12;
            float bottom = Mathf.Min(hud.Deselect.y, hud.Stop.y);
            if (hud.MiniBig.width > 0 && hud.MiniBig.Overlaps(new Rect(left, top, width, height)))
            {
                float besideMap = hud.MiniBig.x - left - FirstMatchHud.Gap;
                float belowMap = hud.MiniBig.yMax + FirstMatchHud.Gap;
                if (besideMap >= 250f) width = besideMap;
                else if (belowMap + height <= bottom - FirstMatchHud.Gap) top = belowMap;
            }
            return new Rect(left, top, width, Mathf.Max(0, Mathf.Min(height, bottom - top - FirstMatchHud.Gap)));
        }

        public static float LineHeight(HudLayout hud) => FirstMatchHud.FontUnits(hud.CssScale) * 1.18f + 1;
        public static float ContentHeight(HudLayout hud) => PanelRows * LineHeight(hud) + 12;

        public struct Workers
        {
            public int Gold, Wood, Stone, Building, Repairing, Idle;
        }

        public static Workers CountWorkers(MatchState state)
        {
            var count = new Workers();
            foreach (var unit in state.units)
            {
                if (unit.team != FirstMatchRaces.PlayerTeam || unit.hp <= 0 || !FirstMatchSimulation.IsWorker(unit)) continue;
                switch (unit.order)
                {
                    case "Gather":
                    case FirstMatchSimulation.ReturnOrder:
                        int resource = unit.order == "Gather" ? unit.resource : unit.cargoType;
                        if (resource == 0) count.Gold++;
                        else if (resource == 1) count.Wood++;
                        else if (resource == 2) count.Stone++;
                        break;
                    case "Build": count.Building++; break;
                    case FirstMatchSimulation.RepairOrder: count.Repairing++; break;
                    case "Idle":
                    case "Stop": count.Idle++; break;
                }
            }
            return count;
        }

        public readonly struct Repair
        {
            public readonly int Wood, Stone, Ticks, MaxHp;
            public Repair(int wood, int stone, int ticks, int maxHp)
            {
                Wood = wood; Stone = stone; Ticks = ticks; MaxHp = maxHp;
            }
        }

        public static Repair EstimateRepair(MatchState state, MatchUnit building)
        {
            if (building == null || building.team != FirstMatchRaces.PlayerTeam || building.hp <= 0 ||
                building.order == "Building" || !FirstMatchRaces.Of(building.kind).IsStructure) return default;
            int maxHp = FirstMatchSimulation.RepairMaxHp(state, building);
            if (building.hp >= maxHp) return default;

            int pulse = FirstMatchWalls.RepairPulse(state, building);
            int missing = maxHp - building.hp;
            int pulses = (missing + pulse - 1) / pulse;
            int ticks = pulses * FirstMatchSimulation.RepairTicks;
            foreach (var worker in state.units)
                if (worker.team == building.team && worker.hp > 0 && worker.order == FirstMatchSimulation.RepairOrder && worker.work == building.id)
                {
                    ticks -= Math.Min(worker.cooldown, FirstMatchSimulation.RepairTicks - 1);
                    break;
                }
            int wood = FirstMatchWalls.IsWall(building.kind) ? 0 : FirstMatchSimulation.RepairWoodCost;
            return new Repair(pulses * wood, pulses * FirstMatchSimulation.RepairStoneCost, ticks, maxHp);
        }

        public readonly struct Deliveries : IEquatable<Deliveries>
        {
            public readonly int Gold, Wood, Stone;
            public Deliveries(int gold, int wood, int stone) { Gold = gold; Wood = wood; Stone = stone; }
            public bool Equals(Deliveries other) => Gold == other.Gold && Wood == other.Wood && Stone == other.Stone;
            public static Deliveries From(MatchState state) => new Deliveries(state.stats.gathered[0], state.stats.gathered[1], state.stats.gathered[2]);
            public static Deliveries From(IMatchStatsView view)
            {
                var totals = view.Stats(FirstMatchRaces.PlayerTeam);
                return new Deliveries(totals.Gold, totals.Wood, totals.Stone);
            }
        }

        // Cumulative delivery totals sampled by match tick. A frame gap uses the last available totals
        // until the next observation. Offline every tick is observed, including between render frames.
        public sealed class IncomeWindow
        {
            readonly Deliveries[] samples = new Deliveries[WindowTicks + 1];
            int first = -1, latest = -1;

            public void Reset() { first = latest = -1; }

            public void Observe(int tick, Deliveries totals)
            {
                if (tick < 0) return;
                if (latest < 0 || tick < latest) first = latest = tick;
                else
                {
                    var previous = At(latest);
                    for (int i = Math.Max(latest + 1, tick - WindowTicks); i < tick; i++)
                        samples[i % samples.Length] = previous;
                }
                samples[tick % samples.Length] = totals;
                latest = tick;
            }

            Deliveries At(int tick) => samples[tick % samples.Length];

            public bool TryIncome(out Deliveries income)
            {
                income = default;
                if (latest < 0 || first > Math.Max(0, latest - WindowTicks)) return false;
                var now = At(latest);
                var old = At(Math.Max(0, latest - WindowTicks));
                income = new Deliveries(Math.Max(0, now.Gold - old.Gold), Math.Max(0, now.Wood - old.Wood), Math.Max(0, now.Stone - old.Stone));
                return true;
            }

            // Store only changes plus the baseline in the local HUD cache.
            public string ToCache(long stamp)
            {
                if (latest < 0 || stamp == 0) return "";
                using var stream = new MemoryStream();
                using var writer = new BinaryWriter(stream);
                writer.Write(stamp);
                writer.Write(latest);
                var previous = default(Deliveries);
                int start = Math.Max(first, latest - WindowTicks);
                for (int tick = start; tick <= latest; tick++)
                {
                    var sample = At(tick);
                    if (tick != start && sample.Equals(previous)) continue;
                    writer.Write(tick); writer.Write(sample.Gold); writer.Write(sample.Wood); writer.Write(sample.Stone);
                    previous = sample;
                }
                return Convert.ToBase64String(stream.ToArray());
            }

            public bool RestoreCache(string cache, long stamp, int tick, Deliveries totals)
            {
                Reset();
                if (stamp == 0 || string.IsNullOrEmpty(cache)) return false;
                try
                {
                    using var stream = new MemoryStream(Convert.FromBase64String(cache));
                    using var reader = new BinaryReader(stream);
                    if (reader.ReadInt64() != stamp || reader.ReadInt32() != tick) return false;
                    while (stream.Position < stream.Length)
                    {
                        int sampleTick = reader.ReadInt32();
                        var sample = new Deliveries(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
                        if (sampleTick < Math.Max(0, tick - WindowTicks) || sampleTick <= latest || sampleTick > tick)
                        {
                            Reset();
                            return false;
                        }
                        Observe(sampleTick, sample);
                    }
                    if (stream.Position == stream.Length && latest >= 0 && At(latest).Equals(totals))
                    {
                        Observe(tick, totals);
                        return true;
                    }
                }
                catch (Exception e) when (e is FormatException || e is EndOfStreamException) { }
                Reset();
                return false;
            }
        }
    }
}
