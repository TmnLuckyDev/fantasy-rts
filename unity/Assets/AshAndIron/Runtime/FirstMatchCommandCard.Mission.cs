using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-527: a mission's command card leaves out what the campaign has not opened. Outside missions the card is returned as it is.
    public static partial class FirstMatchCommandCard
    {
        static CommandCard MissionTrim(MatchState s, CommandCard k)
        {
            if (!FirstMatchMissions.Is(s)) return k;
            const int team = FirstMatchRaces.PlayerTeam;
            bool cut = false;
            for (int i = 0; i < k.Slots.Length; i++)
            {
                var id = k.Slots[i];
                if (id.Length == 0 || !ClosedSlot(s, team, k, id)) continue;
                k.Slots[i] = ""; cut = true;
            }
            cut |= AddHeroBuyBack(s, k);
            if (!cut || k.Producer < 0 || k.State == "build") return k;
            // The producer's price hint named closed units: the open ones and the queue instead.
            var producer = FirstMatchSimulation.Find(s, k.Producer) ?? s.buildings.Find(b => b.id == k.Producer);
            var prices = new List<string>();
            foreach (var id in k.Slots) if (IsTrainId(id)) prices.Add(Price(TrainKind(id)));
            if (producer != null) prices.Add("Queue " + System.Math.Max(0, producer.queued) + "." + QueueNow(s, producer));
            k.Hint = string.Join(" ", prices);
            return k;
        }

        static void AddFallenHeroButtons(MatchState s, CommandCard k, string race, bool upgrade)
        {
            const int team = FirstMatchRaces.PlayerTeam;
            bool vanguard = FirstMatchHeroes.Fallen(s, team, FirstMatchRaces.Kind(race, Role.Vanguard));
            bool pathfinder = FirstMatchHeroes.Fallen(s, team, FirstMatchRaces.Kind(race, Role.Pathfinder));
            if (!vanguard && !pathfinder) return;

            k.LowerCols = 4;
            k.Slots[2] = Cancel;
            k.Slots[6] = upgrade ? Upgrade : "";
            k.Slots[7] = TrainId(race, pathfinder ? Role.Pathfinder : Role.Vanguard);
            if (vanguard && pathfinder) k.Slots[upgrade ? 1 : 6] = TrainId(race, Role.Vanguard);
            k.HintSlots = vanguard && pathfinder && upgrade ? 1 : 2;
        }

        // The campaign selects its own hero and sets its own buyback rule.
        static bool AddHeroBuyBack(MatchState s, CommandCard k)
        {
            const int team = FirstMatchRaces.PlayerTeam;
            var hero = k.State == "hall" ? FirstMatchMissions.Hero(FirstMatchMissions.Of(s)) : null;
            if (hero == null || !FirstMatchMissions.HeroReturns(s, team, hero.Kind) || s.units.Exists(u => u.team == team && u.hp > 0 && u.kind == hero.Kind)) return false;
            var train = TrainId(FirstMatchRaces.RaceOf(s, team), (Role)hero.Role);
            if (k.Has(train)) return false;
            for (int i = 0; i < k.Slots.Length; i++) if (k.Slots[i] == Cancel) k.Slots[i] = "";
            k.Slots[2] = Cancel; k.Slots[7] = train; k.LowerCols = 4; k.HintSlots = System.Math.Min(k.HintSlots, 2);
            return true;
        }

        static bool ClosedSlot(MatchState s, int team, CommandCard k, string id)
        {
            if (IsTrainId(id)) return !FirstMatchMissions.TrainOpen(s, team, TrainKind(id));
            if (IsBuildId(id)) return !FirstMatchMissions.BuildOpen(s, team, KindOf(id));
            if (id == Build) return FirstMatchSheet.ShownKinds(s).Length == 0;
            if (id == Upgrade) return !FirstMatchProgression.HallUpgrade(s, team).Upgrading && !FirstMatchMissions.HallOpen(s, team, FirstMatchProgression.HallLevel(s, team) + 1);
            if (id == UpgradeOne || id == UpgradeAll) return !FirstMatchMissions.ResearchOpen(s, team, FirstMatchMissions.WallUpgrades);
            if (id == FortressBtn) return !FirstMatchMissions.ResearchOpen(s, team, FirstMatchProgression.Fortress);
            if (id == Research) return !System.Array.Exists(FirstMatchProgression.LineIds, line => FirstMatchMissions.ResearchOpen(s, team, line));
            return false;
        }
    }
}
