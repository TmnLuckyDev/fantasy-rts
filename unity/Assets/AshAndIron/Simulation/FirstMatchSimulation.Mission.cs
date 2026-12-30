using System;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-522: starting a mission and running its triggers. Missions exist only in this simulation (offline); Step calls
    // MissionStep instead of the headquarters rule when the match has a mission block.
    public static partial class FirstMatchSimulation
    {
        const int MissionCellSearch = 12, MissionGuardLeash = 5, MissionGuardChaseTicks = 80;

        internal static bool UsesMatchPopulation(MatchState s, MatchUnit u) =>
            FirstMatchCombat.UsesPopulation(u.kind) && !FirstMatchMissions.ScriptedEnemy(s, u);

        // Null for an unknown mission or a map that does not load. `heroXp` is the XP carried over ([0] Vanguard, [1] Pathfinder),
        // held between the mission's hero level and limit. `learned` and `picks` are kit skill ids (AI-528): learned before, and
        // chosen on the start page (null = the mission's default). Triggers already true at tick 0 (opening lines) have fired.
        public static MatchState NewMission(string id, int[] heroXp = null, int[] learned = null, int[] picks = null, string difficulty = null, CampaignChoice earlierChoices = CampaignChoice.None)
        {
            var d = FirstMatchMissions.Get(id);
            var terrain = d == null ? null : FirstMatchMaps.Get(d.map);
            if (terrain == null) return null;

            var s = new MatchState(); s.units.Clear(); s.buildings.Clear();
            s.seats = FirstMatchRaces.SeatsFor(new MatchSetup { playerRace = d.race0, opponentRace = d.race1, difficulty = difficulty ?? d.difficulty, computerSeat1 = d.computer });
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
            string name, string portrait, int health, MatchUnit transport = null)
        {
            int x = wx, y = wy, best = int.MaxValue;
            bool ship = FirstMatchRaces.IsShip(kind);
            if (transport == null)
            {
                for (int cy = wy - MissionCellSearch; cy <= wy + MissionCellSearch; cy++)
                for (int cx = wx - MissionCellSearch; cx <= wx + MissionCellSearch; cx++)
                {
                    int dist = (cx - wx) * (cx - wx) + (cy - wy) * (cy - wy);
                    if (dist >= best || Occupied(s, cx, cy)) continue;
                    if (ship ? !FirstMatchTerrain.IsWater(s, cx, cy) : !FirstMatchTerrain.IsPassable(s, cx, cy)) continue;
                    best = dist; x = cx; y = cy;
                }
                if (best == int.MaxValue) return;
            }
            else { x = transport.x; y = transport.y; }
            int id = s.nextId++;
            if (team == FirstMatchRaces.PlayerTeam && s.seats.difficulty == MatchSetup.Easy && FirstMatchRaces.Of(kind).IsUnit) health += d.easyHealth; // AI-526
            var unit = new MatchUnit { id = id, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, hp = FirstMatchRaces.SpawnHp(kind) };
            bool hero = team == FirstMatchRaces.PlayerTeam && FirstMatchRaces.IsHero(kind);
            var stats = FirstMatchRaces.Of(kind);
            bool scriptedEnemy = team == FirstMatchRaces.ComputerTeam && stats.IsUnit && order != MissionOrder.Free;
            if (stats.IsBuilding) { unit.order = "Ready"; s.buildings.Add(unit); }
            else
            {
                unit.order = scriptedEnemy && order == MissionOrder.Hold ? "Guard" : "Idle";
                unit.hp += FirstMatchHeroes.HpBonus(s, team, kind) + FirstMatchRaces.SpawnHp(kind) * health / 100; s.units.Add(unit);
                if (!scriptedEnemy && FirstMatchRaces.UsesPopulation(kind)) s.used[team] += FirstMatchTroops.Pop(kind);
            }
            if (transport != null) FirstMatchFerry.Embark(s, unit, transport);
            if (tag == null && (order == MissionOrder.Hold || order == MissionOrder.Free) && !hero && !scriptedEnemy && name == null && portrait == null && health == 0) return;
            var target = d.Area(area);
            s.mission.tagged.Add(new MissionUnit { id = id, tag = tag, name = name, portrait = portrait, health = health, hero = hero, order = (int)order, ax = x, ay = y, bx = target?.CentreX ?? x, by = target?.CentreY ?? y });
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
            if (!d.heroMayReturn)
                foreach (var e in m.tagged)
                    if (e.hero && !MissionAlive(s, e.id)) { MissionEnd(s, d, "Defeat", MissionGoalState.Failed); return; }
            bool redraw = false;
            for (int i = 0; i < d.triggers.Length && s.outcome.Length == 0; i++)
            {
                var t = d.triggers[i];
                if (m.fired[i] >= 0 || (t.after >= 0 && m.fired[t.after] < 0) ||
                    (t.unless != null && Array.Exists(t.unless, u => m.fired[u] >= 0)) || !MissionHolds(s, d, t, earlierChoices)) continue;
                m.fired[i] = s.tick;
                for (int j = 0; j < t.actions.Length && s.outcome.Length == 0; j++)
                    redraw |= MissionAct(s, d, t.actions[j], i * FirstMatchMissions.ActionStride + j);
            }
            if (s.outcome.Length == 0) redraw |= MissionOrders(s);
            if (redraw) FirstMatchTerrain.RecomputeFog(s);
        }

        static bool MissionHolds(MatchState s, MissionDef d, MissionTrigger t, CampaignChoice earlierChoices)
        {
            var c = t.when;
            switch (c.when)
            {
                case MissionWhen.Time:
                    return s.tick >= c.count + (t.after >= 0 ? s.mission.fired[t.after] : 0);
                case MissionWhen.Reach:
                    var area = d.Area(c.area);
                    foreach (var u in s.units)
                        if (u.team == c.team && u.hp > 0 && area.Contains(u.x, u.y) &&
                            (c.who == MissionScript.Hero ? FirstMatchRaces.IsHero(u.kind) : u.kind == c.who || MissionTagged(s, u.id, c.who))) return true;
                    return false;
                case MissionWhen.Stands:
                    int n = 0;
                    foreach (var b in s.buildings) if (b.team == c.team && b.hp > 0 && b.order == "Ready" && b.kind == c.who) n++;
                    foreach (var u in s.units) if (u.team == c.team && u.hp > 0 && u.kind == c.who && IsHeadquarters(u)) n++;
                    return n >= c.count;
                case MissionWhen.HallLevel:
                    return FirstMatchProgression.HallLevel(s, c.team) >= c.count;
                case MissionWhen.CampaignChoice:
                    return (earlierChoices & (CampaignChoice)c.count) != 0;
                case MissionWhen.NoRecovery:
                    return d.id == Mission08.Def.id && !Mission08.CanRecover(s);
                case MissionWhen.Hit:
                    foreach (var e in s.mission.tagged)
                    {
                        if (e.tag != c.who) continue;
                        var u = Find(s, e.id) ?? FindById(s.buildings, e.id);
                        if (u == null || u.hp < FirstMatchProgression.MaxHp(s, u)) return true;
                    }
                    return false;
                default: // Dead: all of the tag are gone; Lost: at least `count` are
                    int all = 0, gone = 0;
                    foreach (var e in s.mission.tagged)
                    {
                        if (e.tag == null || e.tag != c.who) continue;
                        all++; if (!MissionAlive(s, e.id)) gone++;
                    }
                    return c.when == MissionWhen.Dead ? all > 0 && gone == all : gone >= Math.Max(1, c.count);
            }
        }

        static bool MissionTagged(MatchState s, int id, string tag)
        {
            foreach (var e in s.mission.tagged) if (e.id == id && e.tag == tag) return true;
            return false;
        }

        // Units, buildings and walls. A unit aboard a Transport is out of the units list but alive.
        static bool MissionAlive(MatchState s, int id)
        {
            var u = Find(s, id) ?? FindById(s.buildings, id);
            if (u == null && s.ferry?.cargo != null) u = FindById(s.ferry.cargo, id);
            return u != null && u.hp > 0;
        }

        // True when the fog must be recomputed.
        static bool MissionAct(MatchState s, MissionDef d, MissionAction a, int at)
        {
            var m = s.mission;
            switch (a.act)
            {
                case MissionDo.Spawn:
                    if (!FirstMatchMissions.There(s, a.from)) break;
                    MatchUnit transport = null;
                    if (a.transport != null)
                    {
                        transport = Find(s, m.tagged.Find(e => e.tag == a.transport)?.id ?? 0);
                        if (!FirstMatchFerry.IsTransport(transport) || transport.hp <= 0 || transport.team != a.team) break;
                        int load = FirstMatchFerry.Load(s, transport.id);
                        foreach (var kind in a.kinds) load += FirstMatchTroops.Pop(kind);
                        if (load > FirstMatchFerry.Capacity) break;
                    }
                    foreach (var kind in a.kinds) MissionPut(s, d, a.team, kind, a.x, a.y, a.tag, a.order, a.area, a.name, a.portrait, a.health, transport);
                    return true;
                case MissionDo.Say: case MissionDo.Talk: m.said.Add(at); break;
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
                case MissionDo.Release: MissionRedirect(s, a.tag, null); break;
                case MissionDo.SendAttack:
                    if (d.Area(a.area) is MissionArea target) MissionRedirect(s, a.tag, target);
                    break;
                case MissionDo.Win: MissionEnd(s, d, "Victory", MissionGoalState.Done); break;
                case MissionDo.Lose: MissionEnd(s, d, "Defeat", MissionGoalState.Failed); break;
            }
            return false;
        }

        static void MissionRedirect(MatchState s, string tag, MissionArea area)
        {
            foreach (var e in s.mission.tagged)
            {
                if (e.tag != tag) continue;
                var u = Find(s, e.id);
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
        static bool MissionOrders(MatchState s)
        {
            bool redraw = false;
            foreach (var e in s.mission.tagged)
            {
                if (e.order == (int)MissionOrder.Hold || e.order == (int)MissionOrder.Free) continue;
                var u = Find(s, e.id);
                if (u == null || u.hp <= 0 || u.order != "Idle" || u.fightTarget != 0) continue;
                int x = e.bx, y = e.by;
                if (e.order == (int)MissionOrder.Patrol &&
                    (u.x - e.ax) * (u.x - e.ax) + (u.y - e.ay) * (u.y - e.ay) > (u.x - e.bx) * (u.x - e.bx) + (u.y - e.by) * (u.y - e.by)) { x = e.ax; y = e.ay; }
                if (u.x != x || u.y != y) Issue(s, u.team, u.id, IsCombat(u) ? "Advance" : "Move", x, y, 0);
                else if (e.order == (int)MissionOrder.Land)
                {
                    if (FirstMatchFerry.Aboard(s, u.id) > 0)
                        redraw |= Issue(s, u.team, u.id, FirstMatchFerry.UnloadOrder, x, y, 0) == "";
                    if (FirstMatchFerry.Aboard(s, u.id) == 0) e.order = (int)MissionOrder.Free;
                }
            }
            return redraw;
        }
    }
}
