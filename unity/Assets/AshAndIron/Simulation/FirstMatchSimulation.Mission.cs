using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-522: starting a mission and running its triggers. Missions exist only in this simulation (offline); Step calls
    // MissionStep instead of the headquarters rule when the match has a mission block.
    public static partial class FirstMatchSimulation
    {
        const int MissionCellSearch = 12, MissionGuardLeash = 5, MissionGuardChaseTicks = 80;

        // Sorted once by the original distance, y, x order. A free requested cell needs one probe.
        // det-ok: Fixed, sorted spawn offsets built once and read only.
        static readonly Cell[] MissionSpawnOffsets = BuildMissionSpawnOffsets();

        static Cell[] BuildMissionSpawnOffsets()
        {
            var cells = new List<Cell>();
            for (int y = -MissionCellSearch; y <= MissionCellSearch; y++)
            for (int x = -MissionCellSearch; x <= MissionCellSearch; x++)
                cells.Add(new Cell(x, y));
            cells.Sort((a, b) =>
            {
                int distance = (a.x * a.x + a.y * a.y).CompareTo(b.x * b.x + b.y * b.y);
                if (distance != 0) return distance;
                return a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
            });
            return cells.ToArray();
        }

        // Derived once after the simulation has moved, removed and produced actors. Spawn actions
        // update the index immediately, so later actions and triggers see the new actors.
        internal sealed class MissionActors
        {
            readonly Dictionary<int, (MatchUnit actor, bool cargo)> byId = new Dictionary<int, (MatchUnit, bool)>();
            readonly Dictionary<(int, string), List<MatchUnit>> reach = new Dictionary<(int, string), List<MatchUnit>>();
            readonly Dictionary<(int, string), int> stands = new Dictionary<(int, string), int>();
            readonly Dictionary<string, List<MissionUnit>> tags = new Dictionary<string, List<MissionUnit>>();
            readonly HashSet<int> countedDeposits = new HashSet<int>();
            int indexedTags;

            internal MissionActors(MissionDef d)
            {
                foreach (var trigger in d.triggers)
                {
                    var c = trigger.when;
                    if (c.when == MissionWhen.Reach && !reach.ContainsKey((c.team, c.who)))
                        reach.Add((c.team, c.who), new List<MatchUnit>());
                }
            }

            internal void Refresh(MatchState s)
            {
                byId.Clear();
                stands.Clear();
                // det-ok: Clear every bucket independently before indexing actors in list order.
                foreach (var group in reach.Values) group.Clear();
                AddTags(s.mission);
                foreach (var u in s.units) AddUnit(s.mission, u);
                foreach (var b in s.buildings) AddBuilding(b);
                if (s.ferry?.cargo != null)
                    foreach (var u in s.ferry.cargo) AddCargo(u);
            }

            internal void AddTags(MatchMission mission)
            {
                while (indexedTags < mission.tagged.Count)
                {
                    var entry = mission.tagged[indexedTags++];
                    if (entry.tag == null) continue;
                    if (!tags.TryGetValue(entry.tag, out var group))
                        tags.Add(entry.tag, group = new List<MissionUnit>());
                    group.Add(entry);
                }
            }

            internal void AddUnit(MatchMission mission, MatchUnit u)
            {
                byId[u.id] = (u, false);
                if (u.hp <= 0) return;
                if (reach.Count != 0)
                {
                    string tag = mission.Entry(u.id)?.tag;
                    if (reach.TryGetValue((u.team, u.kind), out var kindGroup)) kindGroup.Add(u);
                    if (tag != null && tag != u.kind && tag != MissionScript.Hero &&
                        reach.TryGetValue((u.team, tag), out var tagGroup)) tagGroup.Add(u);
                    if (FirstMatchRaces.IsHero(u.kind) && reach.TryGetValue((u.team, MissionScript.Hero), out var heroGroup))
                        heroGroup.Add(u);
                }
                if (IsHeadquarters(u)) CountStructure(u);
            }

            internal void AddBuilding(MatchUnit b)
            {
                byId[b.id] = (b, false);
                if (b.hp > 0 && b.order == "Ready") CountStructure(b);
            }

            internal void AddCargo(MatchUnit u) => byId[u.id] = (u, true);

            void CountStructure(MatchUnit u)
            {
                var key = (u.team, u.kind);
                stands.TryGetValue(key, out int count);
                stands[key] = count + 1;
            }

            internal MatchUnit FindActor(int id, bool includeCargo = false) =>
                byId.TryGetValue(id, out var entry) && (includeCargo || !entry.cargo) ? entry.actor : null;

            internal bool Alive(int id) => FindActor(id, includeCargo: true)?.hp > 0;
            internal bool Stands(MissionCondition c) =>
                (stands.TryGetValue((c.team, c.who), out int count) ? count : 0) >= c.count;

            internal bool Reaches(MissionCondition c, MissionArea area)
            {
                if (reach.TryGetValue((c.team, c.who), out var group))
                    foreach (var u in group)
                        if (area.Contains(u.x, u.y)) return true;
                return false;
            }

            internal int ResourceAvailable(MatchState s, int resource, int needed)
            {
                int stock = FirstMatchDeposits.Stock(s, resource);
                if (stock == 0) return needed;
                var map = FirstMatchTerrain.Of(s)?.Map;
                if (map == null) return 0;
                var tile = resource == 0 ? MapTile.Mine : resource == 1 ? MapTile.Forest : MapTile.Quarry;
                long remaining = (long)map.Count(tile) * stock;
                var deposits = s.deposits;
                countedDeposits.Clear();
                for (int i = 0; i < deposits.keys.Length; i++)
                {
                    int key = deposits.keys[i], x = key % FirstMatchDeposits.Stride, y = key / FirstMatchDeposits.Stride;
                    if (!map.InBounds(x, y) || map.TileAt(x, y) != tile || !countedDeposits.Add(key)) continue;
                    remaining += (long)Math.Max(0, stock - deposits.taken[i]) - stock;
                }
                return (int)Math.Min(remaining, needed);
            }

            internal List<MissionUnit> Tagged(string tag) =>
                tag != null && tags.TryGetValue(tag, out var group) ? group : null;
        }

        internal static bool UsesMatchPopulation(MatchState s, MatchUnit u) =>
            FirstMatchCombat.UsesPopulation(u.kind) && !FirstMatchMissions.ScriptedEnemy(s, u);

        // Null for an unknown mission or a map that does not load. `heroXp` is the XP carried over ([0] Vanguard, [1] Pathfinder),
        // held between the mission's hero level and limit. `learned` and `picks` are kit skill ids (AI-528): learned before, and
        // chosen on the start page (null = the mission's default). Triggers already true at tick 0 (opening lines) have fired.
        public static MatchState NewMission(string id, int[] heroXp = null, int[] learned = null, int[] picks = null, string difficulty = null, CampaignChoice earlierChoices = CampaignChoice.None, int campaignKeepsakes = 0)
        {
            var d = FirstMatchMissions.Get(id);
            var terrain = d == null ? null : FirstMatchMaps.Get(d.map);
            if (terrain == null) return null;

            var s = new MatchState(); s.units.Clear(); s.buildings.Clear();
            s.seats = FirstMatchRaces.SeatsFor(new MatchSetup { playerRace = FirstMatchCampaigns.PlayerRace(d), opponentRace = FirstMatchCampaigns.OpponentRace(d), difficulty = difficulty ?? d.difficulty, computerSeat1 = d.computer });
            bool tiers = d.hall0 > 0 || d.hall1 > 0;
            s.settings = FirstMatchSettings.Defaults(); s.settings.map = d.map; s.settings.progression = tiers;
            s.settings.starting = (int[])d.bank0.Clone();
            s.bank = new[] { d.bank0[0], d.bank0[1], d.bank0[2], d.bank1[0], d.bank1[1], d.bank1[2] };
            s.used = new[] { 0, 0 };
            FirstMatchProgression.Start(s);
            if (tiers) s.progression.hall = new[] { Math.Max(1, d.hall0), Math.Max(1, d.hall1) };
            for (int slot = 0; slot < 2; slot++)
            {
                int carried = heroXp != null && slot < heroXp.Length ? heroXp[slot] : 0;
                int xp = Math.Min(Math.Max(carried, FirstMatchHeroes.XpFor(d.heroLevel[slot])), d.heroLimit[slot] > 0 ? FirstMatchHeroes.XpFor(d.heroLimit[slot]) : FirstMatchHeroes.MaxXp);
                if (xp > 0) { s.heroes.version = FirstMatchHeroes.Version; s.heroes.xp[slot] = xp; }
            }

            var m = s.mission = new MatchMission { version = FirstMatchMissions.Version, id = d.id, revision = d.revision };
            if (CampaignKeepsakes.Enabled && campaignKeepsakes != 0)
                s.campaignKeepsakes = campaignKeepsakes & CampaignKeepsakes.Allowed(id);
            m.fired = new int[d.triggers.Length]; m.goals = new int[d.goals.Length]; m.props = new int[d.areas.Length];
            for (int i = 0; i < m.fired.Length; i++) m.fired[i] = -1;
            s.nextId = 1;
            foreach (var p in d.place)
                if (FirstMatchMissions.There(s, p.from)) MissionPut(s, d, p.team, p.kind, p.x, p.y, p.tag, p.order, p.area, p.name, p.portrait, p.health);
            if (s.nextId < 12) s.nextId = 12; // MatchSaveStore.IsValid
            FirstMatchMissions.GiveKit(s, d, learned, picks);

            s.humanVisibility = FirstMatchTerrain.EnsureFog(s);
            if (d.computer) FirstMatchComputer.InitializeStrategy(s); else FirstMatchTwoSeats.Enable(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s);
            FirstMatchDeposits.Ensure(s);
            FirstMatchTerrain.RecomputeFog(s);
            MissionStep(s, earlierChoices);
            return s;
        }

        // The wanted cell, else the nearest free open one (ties by y then x); no free cell near: the unit is not placed.
        static void MissionPut(MatchState s, MissionDef d, int team, string kind, int wx, int wy, string tag, MissionOrder order, string area,
            string name, string portrait, int health, MatchUnit transport = null, MissionActors actors = null)
        {
            int x = wx, y = wy;
            var stats = FirstMatchRaces.Of(kind);
            if (transport == null)
            {
                bool placed = false;
                bool ship = FirstMatchRaces.IsShip(kind);
                foreach (var offset in MissionSpawnOffsets)
                {
                    x = wx + offset.x; y = wy + offset.y;
                    if ((ship ? FirstMatchTerrain.IsWater(s, x, y) : FirstMatchTerrain.IsPassable(s, x, y)) && !Occupied(s, x, y))
                    {
                        placed = true;
                        break;
                    }
                }
                if (!placed) return;
            }
            else { x = transport.x; y = transport.y; }
            int id = s.nextId++;
            if (team == FirstMatchRaces.PlayerTeam && s.seats.difficulty == MatchSetup.Easy && FirstMatchRaces.Of(kind).IsUnit) health += d.easyHealth; // AI-526
            var unit = new MatchUnit { id = id, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, hp = FirstMatchRaces.SpawnHp(kind) };
            bool hero = team == FirstMatchRaces.PlayerTeam && FirstMatchRaces.IsHero(kind);
            bool scriptedEnemy = team == FirstMatchRaces.ComputerTeam && stats.IsUnit && order != MissionOrder.Free;
            if (stats.IsBuilding) { unit.order = "Ready"; s.buildings.Add(unit); }
            else
            {
                unit.order = scriptedEnemy && order == MissionOrder.Hold ? "Guard" : "Idle";
                unit.hp += FirstMatchHeroes.HpBonus(s, team, kind) + FirstMatchRaces.SpawnHp(kind) * health / 100; s.units.Add(unit);
                if (!scriptedEnemy && FirstMatchRaces.UsesPopulation(kind)) s.used[team] += FirstMatchTroops.Pop(kind);
            }
            if (transport != null) FirstMatchFerry.Embark(s, unit, transport);
            if (tag != null || (order != MissionOrder.Hold && order != MissionOrder.Free) || hero || scriptedEnemy || name != null || portrait != null || health != 0)
            {
                var target = d.Area(area);
                s.mission.AddEntry(new MissionUnit { id = id, tag = tag, name = name, portrait = portrait, health = health, hero = hero, order = (int)order, ax = x, ay = y, bx = target?.CentreX ?? x, by = target?.CentreY ?? y });
                actors?.AddTags(s.mission);
            }
            if (actors == null) return;
            if (transport != null) actors.AddCargo(unit);
            else if (stats.IsBuilding) actors.AddBuilding(unit);
            else actors.AddUnit(s.mission, unit);
        }

        static void MissionGuardTick(MatchState s, MatchUnit u, MissionUnit post, Action<int, int> strike)
        {
            bool atPost = u.x == post.ax && u.y == post.ay;
            if (u.fightTarget == 0 && atPost && IsCombat(u) && (s.tick + u.id) % AcquireEvery == 0)
            {
                var nearby = PickAcquire(s, u);
                if (nearby != null)
                {
                    u.fightTarget = nearby.id;
                    u.fightHome = HomeOf(s, u);
                    u.fightUntil = s.tick + MissionGuardChaseTicks;
                }
            }
            var target = u.fightTarget == 0 ? null : Find(s, u.fightTarget);
            if (s.tick < u.fightUntil && CanSee(s, u, target))
            {
                int dx = target.x - post.ax, dy = target.y - post.ay;
                if (CanFight(u) && (Reaches(s, u, u.x, u.y, target) ||
                    (dx * dx + dy * dy <= MissionGuardLeash * MissionGuardLeash &&
                     (u.x - post.ax) * (u.x - post.ax) + (u.y - post.ay) * (u.y - post.ay) < MissionGuardLeash * MissionGuardLeash)))
                {
                    u.order = "Attack"; u.work = target.id;
                    AttackTick(s, u, strike);
                    u.order = "Guard"; u.work = 0;
                    return;
                }
            }
            u.fightTarget = 0; u.fightUntil = 0; u.fightHome = 0;
            if (atPost) { u.order = "Guard"; StrikeInReach(s, u, strike); return; }
            u.order = "Move"; u.targetX = post.ax; u.targetY = post.ay;
            StrikeInReach(s, u, strike);
            Walk(s, u);
        }

        // Fixed order: a fallen hero, the triggers in list order (later ones see what earlier ones did this tick), then the standing orders.
        static void MissionStep(MatchState s, CampaignChoice earlierChoices = CampaignChoice.None)
        {
            var m = s.mission; var d = FirstMatchMissions.Get(m.id);
            if (d == null || s.outcome.Length > 0) return;
            var actors = m.actors ??= new MissionActors(d);
            actors.Refresh(s);
            if (!d.heroMayReturn)
                foreach (var e in m.tagged)
                    if (e.hero && !actors.Alive(e.id)) { MissionEnd(s, d, "Defeat", MissionGoalState.Failed); return; }
            bool redraw = false;
            for (int i = 0; i < d.triggers.Length && s.outcome.Length == 0; i++)
            {
                var t = d.triggers[i];
                if (m.fired[i] >= 0 || (t.after >= 0 && m.fired[t.after] < 0) ||
                    (t.requires >= 0 && m.fired[t.requires] < 0) ||
                    MissionExcluded(m, t) || !MissionHolds(s, d, t.when, t.after, earlierChoices, actors) ||
                    (t.whileTrue != null && !MissionHolds(s, d, t.whileTrue, t.after, earlierChoices, actors))) continue;
                m.fired[i] = s.tick;
                for (int j = 0; j < t.actions.Length && s.outcome.Length == 0; j++)
                    redraw |= MissionAct(s, d, t.actions[j], i * FirstMatchMissions.ActionStride + j, actors);
            }
            if (s.outcome.Length == 0)
            {
                if (d.heroMayReturn && (d.recoveryUntil < 0 || m.fired[d.recoveryUntil] < 0))
                {
                    string reason = MissionRecoveryFailure(s, d, actors);
                    if (reason != "")
                    {
                        // Mission 8 already has a recovery trigger in its save layout.
                        int legacyTrigger = Array.FindIndex(d.triggers, t => t.when.when == MissionWhen.NoRecovery);
                        if (legacyTrigger >= 0) m.fired[legacyTrigger] = s.tick;
                        MissionEnd(s, d, "Defeat", MissionGoalState.Failed);
                        s.outcomeReason = reason;
                    }
                }
                if (s.outcome.Length == 0) redraw |= MissionOrders(s, actors);
            }
            if (redraw) FirstMatchTerrain.RecomputeFog(s);
        }

        static bool MissionExcluded(MatchMission m, MissionTrigger trigger)
        {
            if (trigger.unless != null)
                foreach (int i in trigger.unless)
                    if (m.fired[i] >= 0) return true;
            return false;
        }

        static string MissionRecoveryFailure(MatchState s, MissionDef d, MissionActors actors)
        {
            const int player = FirstMatchRaces.PlayerTeam;
            bool needsHero = d.heroNeededUntil >= 0 && s.mission.fired[d.heroNeededUntil] < 0;
            bool worker = false, army = false;
            int dismissible = 0, carriedGold = 0, carriedWood = 0, carriedStone = 0;
            foreach (var u in s.units)
            {
                if (u.team != player || u.hp <= 0) continue;
                if (FirstMatchRaces.IsHero(u.kind)) return "";
                if (IsWorker(u))
                {
                    if (u.cargoType == 0) carriedGold += u.cargo;
                    if (u.cargoType == 1) carriedWood += u.cargo;
                    if (u.cargoType == 2) carriedStone += u.cargo;
                    worker = true;
                }
                army |= IsCombat(u);
                if (IsWorker(u) || FirstMatchScout.IsScout(u)) dismissible += FirstMatchTroops.Pop(u.kind);
            }
            if (s.ferry?.cargo != null)
                foreach (var u in s.ferry.cargo)
                    if (u.team == player && u.hp > 0 && (needsHero ? FirstMatchRaces.IsHero(u.kind) : IsWorker(u) || IsCombat(u))) return "";

            if (!needsHero && (worker || army || MissionDefencesCanWin(s, d, actors))) return "";

            int gold = s.bank[0], wood = s.bank[1], stone = s.bank[2];
            var hall = FirstMatchScout.Hall(s, player);
            if (hall != null) MissionRecruitRefunds(s, hall, ref gold, ref wood);
            foreach (var b in s.buildings)
            {
                if (b.team != player || b.hp <= 0) continue;
                if (b.order == "Ready") MissionRecruitRefunds(s, b, ref gold, ref wood);
                if (b.order == "Building")
                {
                    int duration = FirstMatchTroops.BuildTicks(b.kind);
                    wood += FirstMatchTroops.BuildWood(b.kind) * (duration - b.work) / duration;
                    stone += FirstMatchTroops.BuildStone(b.kind) * (duration - b.work) / duration;
                }
            }

            // Refunding all queues also releases their reservations. A Scout can be dismissed for room.
            int room = PopulationLimit(s, player) - s.used[player] + dismissible;
            if (needsHero)
            {
                string hero = FirstMatchMissions.Hero(d)?.Kind;
                if (hall == null || hero == null) return FirstMatchMissions.NoRequiredHero;
                // An existing army can make room by fighting. Dismissible workers can instead gather and build housing.
                if (room <= 0 && army && (s.units.Exists(u => u.team != player && u.hp > 0) ||
                    s.buildings.Exists(b => b.team != player && b.hp > 0))) room = 1;
                if (MissionCanRecruit(s, hall, hero, room, gold, wood)) return "";

                string workerKind = FirstMatchRaces.Trained(s, player, Role.Worker);
                if (!worker && !MissionCanRecruit(s, hall, workerKind, room, gold, wood)) return FirstMatchMissions.NoRequiredHero;
                if (!worker) gold -= FirstMatchTroops.GoldCost(workerKind);
                gold += carriedGold + actors.ResourceAvailable(s, 0, FirstMatchTroops.GoldCost(hero));
                int heroWood = FirstMatchTroops.UnitWood(hero);
                if (worker && room <= 0 && PopulationLimit(s, player) < FirstMatchSettings.Cap(s))
                {
                    string farm = FirstMatchRaces.Trained(s, player, Role.Farm);
                    int farmWood = FirstMatchTroops.BuildWood(farm);
                    int farmStone = FirstMatchTroops.BuildStone(farm);
                    if (FirstMatchMissions.BuildOpen(s, player, farm) &&
                        wood + carriedWood + actors.ResourceAvailable(s, 1, farmWood + heroWood) >= farmWood + heroWood &&
                        stone + carriedStone + actors.ResourceAvailable(s, 2, farmStone) >= farmStone)
                        room = 1;
                }
                wood += carriedWood + actors.ResourceAvailable(s, 1, heroWood);
                return MissionCanRecruit(s, hall, hero, room, gold, wood) ? "" : FirstMatchMissions.NoRequiredHero;
            }

            if (hall != null && MissionCanRecruitUseful(s, hall, room, gold, wood)) return "";
            foreach (var b in s.buildings)
                if (b.team == player && b.hp > 0 && b.order == "Ready" && MissionCanRecruitUseful(s, b, room, gold, wood))
                    return "";
            return FirstMatchMissions.NoArmy;
        }

        static bool MissionDefencesCanWin(MatchState s, MissionDef d, MissionActors actors)
        {
            var tagged = actors.Tagged(d.defensiveWinTarget);
            if (tagged == null) return false;
            foreach (var entry in tagged)
            {
                var target = actors.FindActor(entry.id);
                if (target == null || target.hp <= 0) continue;
                foreach (var shot in s.missiles.list)
                    if (shot.team == FirstMatchRaces.PlayerTeam && shot.target == target.id) return true;
                foreach (var b in s.buildings)
                    if (b.team == FirstMatchRaces.PlayerTeam && b.hp > 0 && b.order == "Ready" &&
                        FirstMatchRaces.RoleOf(b.kind) == Role.Tower && Reaches(s, b, b.x, b.y, target) && CanSee(s, b, target))
                        return true;
            }
            return false;
        }

        static void MissionRecruitRefunds(MatchState s, MatchUnit producer, ref int gold, ref int wood)
        {
            for (int i = 0; i < producer.queued; i++)
            {
                string kind = FirstMatchTroops.KindAt(s, producer, i);
                gold += FirstMatchTroops.GoldCost(kind);
                wood += FirstMatchTroops.UnitWood(kind);
            }
        }

        static bool MissionCanRecruitUseful(MatchState s, MatchUnit producer, int room, int gold, int wood)
        {
            foreach (string kind in FirstMatchRaces.Kinds)
                if ((FirstMatchRaces.IsWorker(kind) || FirstMatchRaces.IsCombat(kind)) &&
                    MissionCanRecruit(s, producer, kind, room, gold, wood)) return true;
            return false;
        }

        static bool MissionCanRecruit(MatchState s, MatchUnit producer, string kind, int room, int gold, int wood) =>
            FirstMatchTroops.Trains(s, producer, kind) && FirstMatchMissions.TrainOpen(s, producer.team, kind) &&
            (!FirstMatchRaces.IsHero(kind) || FirstMatchTroops.HeroTierReached(s, producer.team, kind)) &&
            room >= FirstMatchTroops.Pop(kind) && gold >= FirstMatchTroops.GoldCost(kind) && wood >= FirstMatchTroops.UnitWood(kind);

        static bool MissionHolds(MatchState s, MissionDef d, MissionCondition c, int after, CampaignChoice earlierChoices, MissionActors actors)
        {
            switch (c.when)
            {
                case MissionWhen.Time:
                    return s.tick >= c.count + (after >= 0 ? s.mission.fired[after] : 0);
                case MissionWhen.Reach:
                    return actors.Reaches(c, d.Area(c.area));
                case MissionWhen.AllReach:
                    return FirstMatchMissions.UnitsOutside(s, d, c) == 0;
                case MissionWhen.Stands:
                    return actors.Stands(c);
                case MissionWhen.HallLevel:
                    return FirstMatchProgression.HallLevel(s, c.team) >= c.count;
                case MissionWhen.CampaignChoice:
                    return (earlierChoices & (CampaignChoice)c.count) != 0;
                case MissionWhen.NoRecovery:
                    return false; // Legacy Mission 8 slot. Recovery runs after the authored triggers.
                case MissionWhen.Hit:
                    var targets = actors.Tagged(c.who);
                    if (targets != null)
                        foreach (var e in targets)
                        {
                            var u = actors.FindActor(e.id);
                            if (u == null || u.hp < FirstMatchProgression.MaxHp(s, u)) return true;
                        }
                    return false;
                default: // Dead: all of the tag are gone; Lost: at least `count` are.
                    var group = actors.Tagged(c.who);
                    if (group == null) return false;
                    int gone = 0;
                    foreach (var e in group)
                        if (!actors.Alive(e.id)) gone++;
                    return c.when == MissionWhen.Dead ? gone == group.Count : gone >= Math.Max(1, c.count);
            }
        }

        // True when the fog must be recomputed.
        static bool MissionAct(MatchState s, MissionDef d, MissionAction a, int at, MissionActors actors)
        {
            var m = s.mission;
            switch (a.act)
            {
                case MissionDo.Spawn:
                    if (!FirstMatchMissions.There(s, a.from)) break;
                    MatchUnit transport = null;
                    if (a.transport != null)
                    {
                        var transports = actors.Tagged(a.transport);
                        transport = transports == null ? null : actors.FindActor(transports[0].id);
                        if (!FirstMatchFerry.IsTransport(transport) || transport.hp <= 0 || transport.team != a.team) break;
                        int load = FirstMatchFerry.Load(s, transport.id);
                        foreach (var kind in a.kinds) load += FirstMatchTroops.Pop(kind);
                        if (load > FirstMatchFerry.Capacity) break;
                    }
                    foreach (var kind in a.kinds) MissionPut(s, d, a.team, kind, a.x, a.y, a.tag, a.order, a.area, a.name, a.portrait, a.health, transport, actors);
                    return true;
                case MissionDo.Say:
                    var speakers = actors.Tagged(a.tag);
                    if (a.tag == null) m.said.Add(at);
                    else if (speakers != null)
                        foreach (var speaker in speakers)
                            if (actors.Alive(speaker.id)) { m.said.Add(at); break; }
                    break;
                case MissionDo.Talk: m.said.Add(at); break;
                case MissionDo.Prop:
                    for (int i = 0; i < d.areas.Length; i++) if (i < m.props.Length && d.areas[i].name == a.area) m.props[i] = (int)a.state;
                    break;
                case MissionDo.Reveal:
                    var area = d.Area(a.area); int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
                    for (int y = area.y; y < area.y + area.height; y++)
                    for (int x = area.x; x < area.x + area.width; x++)
                        if (x >= 0 && y >= 0 && x < w && y < h && s.humanVisibility[y * w + x] == 0) s.humanVisibility[y * w + x] = 1;
                    break;
                case MissionDo.Heal:
                    var glade = d.Area(a.area);
                    foreach (var u in s.units)
                        if (u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && glade.Contains(u.x, u.y)) u.hp = Math.Max(u.hp, FirstMatchProgression.MaxHp(s, u));
                    break;
                case MissionDo.LevelUp:
                    foreach (var u in s.units)
                        if (u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) { FirstMatchHeroes.RaiseTo(s, u, a.goal); break; }
                    break;
                case MissionDo.Show: if (m.goals[a.goal] == (int)MissionGoalState.Hidden) m.goals[a.goal] = (int)MissionGoalState.Active; break;
                case MissionDo.Done: m.goals[a.goal] = (int)MissionGoalState.Done; break;
                case MissionDo.Fail: m.goals[a.goal] = (int)MissionGoalState.Failed; break;
                case MissionDo.Give:
                    s.bank[a.team * 3] += a.gold; s.bank[a.team * 3 + 1] += a.wood; s.bank[a.team * 3 + 2] += a.stone;
                    break;
                case MissionDo.Open: if (!m.opened.Contains(a.text)) { m.opened.Add(a.text); FirstMatchMissions.OpenSkill(s, d, a.text); } break;
                case MissionDo.Release: MissionRedirect(s, a.tag, null, actors); break;
                case MissionDo.SendAttack:
                    if (d.Area(a.area) is MissionArea target) MissionRedirect(s, a.tag, target, actors);
                    break;
                case MissionDo.Win: MissionEnd(s, d, "Victory", MissionGoalState.Done); break;
                case MissionDo.Lose: MissionEnd(s, d, "Defeat", MissionGoalState.Failed); break;
            }
            return false;
        }

        static void MissionRedirect(MatchState s, string tag, MissionArea area, MissionActors actors)
        {
            var group = actors.Tagged(tag);
            if (group == null) return;
            foreach (var e in group)
            {
                var u = actors.FindActor(e.id);
                if (u == null || u.hp <= 0 || !FirstMatchRaces.Of(u.kind).IsUnit) continue;
                bool scripted = FirstMatchMissions.ScriptedEnemy(s, u);
                if (area == null && e.order == (int)MissionOrder.Free) continue;
                u.order = "Idle"; u.work = 0; u.fightTarget = 0; u.fightUntil = 0; u.fightHome = 0;
                ClearHold(u);
                e.order = (int)(area == null ? MissionOrder.Free : MissionOrder.Attack);
                if (area != null) { e.bx = area.CentreX; e.by = area.CentreY; }
                if (u.team == FirstMatchRaces.ComputerTeam && FirstMatchRaces.UsesPopulation(u.kind) && scripted != (area != null))
                    s.used[u.team] += area == null ? FirstMatchTroops.Pop(u.kind) : -FirstMatchTroops.Pop(u.kind);
            }
        }

        // Main goals still active follow the result; an optional goal keeps what the triggers gave it.
        static void MissionEnd(MatchState s, MissionDef d, string outcome, MissionGoalState left)
        {
            s.outcome = outcome; s.outcomeReason = "mission";
            for (int i = 0; i < d.goals.Length; i++)
                if (!d.goals[i].optional && s.mission.goals[i] == (int)MissionGoalState.Active) s.mission.goals[i] = (int)left;
        }

        // Standing orders resume when the unit is idle. A patrol heads for the farther end.
        static bool MissionOrders(MatchState s, MissionActors actors)
        {
            bool redraw = false;
            foreach (var e in s.mission.tagged)
            {
                if (e.order == (int)MissionOrder.Hold || e.order == (int)MissionOrder.Free) continue;
                var u = actors.FindActor(e.id);
                if (u == null || u.hp <= 0 || u.order != "Idle" || u.fightTarget != 0) continue;
                int x = e.bx, y = e.by;
                if (e.order == (int)MissionOrder.Patrol &&
                    (u.x - e.ax) * (u.x - e.ax) + (u.y - e.ay) * (u.y - e.ay) > (u.x - e.bx) * (u.x - e.bx) + (u.y - e.by) * (u.y - e.by)) { x = e.ax; y = e.ay; }
                if (u.x != x || u.y != y) Issue(s, u.team, u.id, IsCombat(u) ? "Advance" : "Move", x, y, 0);
                else if (e.order == (int)MissionOrder.Land)
                {
                    if (FirstMatchFerry.Aboard(s, u.id) > 0)
                    {
                        int first = s.units.Count;
                        if (Issue(s, u.team, u.id, FirstMatchFerry.UnloadOrder, x, y, 0) == "")
                        {
                            redraw = true;
                            for (int i = first; i < s.units.Count; i++) actors.AddUnit(s.mission, s.units[i]);
                        }
                    }
                    if (FirstMatchFerry.Aboard(s, u.id) == 0) e.order = (int)MissionOrder.Free;
                }
            }
            return redraw;
        }
    }
}
