using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    public enum ComputerStrategy { Balanced, Rush, Defensive, Counter, Expansion }

    // AI-136: the play style the player picks for the offline computer, saved with the match in seats.computerStyle. "" is Balanced: the
    // computer as it was before styles, on every map and difficulty. First Land runs the old fixed script, so it has no styles.
    // Every number here is private on purpose: public consts of this class are exported to rules-export.json.
    public static partial class FirstMatchComputer
    {
        public static string StyleId(ComputerStrategy style) => style == ComputerStrategy.Rush ? MatchSetup.Rush : style == ComputerStrategy.Defensive ? MatchSetup.Defensive
            : style == ComputerStrategy.Counter ? MatchSetup.Counter : style == ComputerStrategy.Expansion ? MatchSetup.Expansion : MatchSetup.Balanced;
        public static ComputerStrategy StyleFrom(string id) => id == MatchSetup.Rush ? ComputerStrategy.Rush : id == MatchSetup.Defensive ? ComputerStrategy.Defensive
            : id == MatchSetup.Counter ? ComputerStrategy.Counter : id == MatchSetup.Expansion ? ComputerStrategy.Expansion : ComputerStrategy.Balanced;

        // Which styles a match may use. Easy has Defensive only. No Rush: it killed a new player's workers and soldiers early. No Counter or
        // Expansion: with Easy's capped standing army the player would hardly notice them.
        public static bool Offers(ComputerStrategy style, string difficulty, string map) =>
            style == ComputerStrategy.Balanced || (map != FirstMatchSettings.FirstLand && (difficulty != MatchSetup.Easy || style == ComputerStrategy.Defensive));

        public static ComputerStrategy StyleOf(MatchState s)
        {
            if (s?.seats == null || s.settings == null) return ComputerStrategy.Balanced;
            var style = StyleFrom(s.seats.computerStyle);
            return Offers(style, s.seats.difficulty, s.settings.map) ? style : ComputerStrategy.Balanced;
        }

        // Before AI-136 the computer read a number 0..4 out of the map checksum and saved it on its Hall; only 3 ever did anything (the
        // Pathfinder hero). The numbers are listed here so the default plays, saves and hashes as before.
        static int MapMark(string map) => map == FirstMatchSettings.IronbreakPass || map == FirstMatchMaps.Practice ? 3
            : map == FirstMatchSettings.AshfordOriginal ? 4 : map == FirstMatchSettings.AshfordExpanded ? 1 : map == FirstMatchSettings.PinewatchVale ? 2 : 0;

        internal static void InitializeStrategy(MatchState s)
        {
            var terrain = FirstMatchTerrain.Of(s);
            if (terrain == null || Later(FirstMatchRaces.RaceOf(s, FirstMatchRaces.ComputerTeam))) return;
            var hall = Hall(s);
            if (hall != null) EnsureMark(hall, s.settings.map);
        }

        static int EnsureMark(MatchUnit hall, string map)
        {
            if (hall.cargoType < 1 || hall.cargoType > 4) hall.cargoType = MapMark(map);
            return hall.cargoType;
        }

        static Plan Styled(Plan p, ComputerStrategy style, string difficulty)
        {
            bool easy = difficulty == MatchSetup.Easy, hard = difficulty == MatchSetup.Hard;
            if (style == ComputerStrategy.Rush) // early, small and often; fewer workers; no holding for a strength margin
                return new Plan(p.Workers, hard ? 500 : 600, p.IntervalTicks / 2, 1, p.Wave - 2, p.QueueDepth, p.FarmSlack, p.AdvancedEconomy, 0, p.HoldTicks, // HoldTicks also calls a wave home, so it stays
                    (p.Workers + p.Target) / 2, p.Wave2 - 2, p.Wave3 - 3, p.Wave4 - 4, p.Second / 2, p.Third, p.Rest, p.HomeCap);
            if (style == ComputerStrategy.Defensive) // late, large attacks; a larger guard stays at home (Easy keeps its cap of 10, so its waves stay)
                return new Plan(p.Workers, p.FirstWaveTick + 1800, p.IntervalTicks + 600, p.Guard + (easy ? 2 : 4), p.Wave + (easy ? 0 : 3), p.QueueDepth, p.FarmSlack, p.AdvancedEconomy,
                    p.MarginPercent, p.HoldTicks, p.Target, p.Wave2 + (easy ? 0 : 3), p.Wave3 + (easy ? 0 : 3), p.Wave4 + (easy ? 0 : 3), p.Second, p.Third, p.Rest, p.HomeCap);
            if (style == ComputerStrategy.Counter) // waits for a clear advantage; strikes right after it has beaten an attack (StrikeBack)
                return new Plan(p.Workers, p.FirstWaveTick + 900, p.IntervalTicks + 300, p.Guard, p.Wave + 2, p.QueueDepth, p.FarmSlack, p.AdvancedEconomy,
                    p.MarginPercent + 50, p.HoldTicks, p.Target, p.Wave2 + 2, p.Wave3, p.Wave4, p.Second, p.Third, p.Rest, p.HomeCap);
            if (style == ComputerStrategy.Expansion) // workers first, a second and third production building early, then larger waves
                return new Plan(p.Workers + 2, p.FirstWaveTick + 900, p.IntervalTicks, p.Guard, p.Wave, p.QueueDepth, p.FarmSlack + 1, p.AdvancedEconomy, p.MarginPercent, p.HoldTicks,
                    p.Target + 6, p.Wave2 + 2, p.Wave3 + 4, p.Wave4 + 5, p.Second * 3 / 4, p.Third == int.MaxValue ? p.Second * 3 / 2 : p.Third * 3 / 4, p.Rest, p.HomeCap);
            return p;
        }

        // Rush raiders take any worker they see, as Hard already does.
        public static bool HuntsWorkers(MatchState s) => StyleOf(s) == ComputerStrategy.Rush;

        // The first open cell beside the player's home gold that the computer can walk to (public map data, as the start cells are). The deposit
        // cell itself is closed, and a raid sent onto it never arrives.
        static bool WorkerGround(MatchState s, MapTerrain terrain, MatchUnit hall, out Cell at)
        {
            FirstMatchSimulation.DepositFor(s, FirstMatchRaces.PlayerTeam, 0, out int gx, out int gy);
            foreach (var c in Around(gx, gy, 3))
                if (terrain.IsPassable(c.x, c.y) && FirstMatchTerrain.Distance(s, hall.x, hall.y, c.x, c.y) >= 0) { at = c; return true; }
            at = default; return false;
        }

        // Counter strikes back: while the base is attacked, the next wave is brought forward to shortly after the last attacker is gone.
        // AI-510: set again on every think of the attack, so the delay counts from the last one with an attacker still there.
        const int StrikeBackTicks = 200;
        static void StrikeBack(MatchState s, MatchUnit hall)
        {
            if (StyleOf(s) == ComputerStrategy.Counter) hall.work = s.tick + StrikeBackTicks;
        }

        static bool WatchesHeavies(MatchState s) => s.seats != null && (s.seats.difficulty == MatchSetup.Hard || StyleOf(s) == ComputerStrategy.Counter);

        // The ranged share of the army. Balanced: one in `every`. Counter answers what it remembers seeing: against mostly ranged fighters it
        // builds melee (one ranged in four), otherwise two ranged in three, to shoot down foot soldiers.
        static bool WantsRanged(MatchState s, int ranged, int army, int every)
        {
            if (StyleOf(s) != ComputerStrategy.Counter) return ranged * every < army;
            int seen = 0, shooting = 0;
            foreach (var e in s.units)
            {
                if (e.team == FirstMatchRaces.ComputerTeam || e.hp <= 0 || !FirstMatchSimulation.IsCombat(e) || !FirstMatchSimulation.TeamSees(s, FirstMatchRaces.ComputerTeam, e)) continue;
                seen++; if (FirstMatchRaces.RoleOf(e.kind) == Role.Ranged || FirstMatchRaces.RoleOf(e.kind) == Role.Marksman) shooting++;
            }
            return shooting * 2 > seen ? ranged * 4 < army : ranged * 3 < army * 2;
        }

        // det-ok: Fixed Undead recruitment mix of the Counter style, read-only.
        static readonly Role[] CounterCryptMix = { Role.Ranged, Role.Blade, Role.Ranged };

        // Counter adds a second shooting building, so its ranged share can be met.
        const int CounterRangeTick = 1500;
        static System.Collections.Generic.IEnumerable<(Role, int, int, int, int)> StyledOrder(MatchState s, System.Collections.Generic.IEnumerable<(Role, int, int, int, int)> order)
        {
            foreach (var e in order) yield return e;
            if (StyleOf(s) == ComputerStrategy.Counter) yield return (Role.Range, 6, -3, 2, CounterRangeTick);
        }

        // AI-264 / AI-459: the hero the computer fields (its starting hero and any replacement).
        internal static Role HeroRole(MatchState s)
        {
            var terrain = FirstMatchTerrain.Of(s); var hall = Hall(s);
            if (terrain == null || hall == null || Later(FirstMatchRaces.RaceOf(s, FirstMatchRaces.ComputerTeam))) return Role.Vanguard;
            var style = StyleOf(s);
            bool pathfinder = style == ComputerStrategy.Counter || (style == ComputerStrategy.Balanced && EnsureMark(hall, s.settings.map) == (int)ComputerStrategy.Counter);
            return pathfinder ? Role.Pathfinder : Role.Vanguard;
        }
    }
}
