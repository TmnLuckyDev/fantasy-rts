using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyOnlineStats(StringBuilder keys)
    {
        VerifyOnlineStatsProjection();

        // Watch the same launch and impact with and without sight of the archer.
        foreach (bool visible in new[] { false, true })
        {
            using var feed = new ShotFeed(false);
            var s = feed.State;
            var archer = new MatchUnit { id = 1, team = 1, kind = FirstMatchRaces.Archer, order = "Idle", hp = 66, x = 12, y = 19 };
            var target = new MatchUnit { id = 2, team = 0, kind = FirstMatchRaces.Footman, order = "Idle", hp = 90, x = 8, y = 19 };
            s.units.Add(archer);
            s.units.Add(target);
            if (visible) s.humanVisibility[archer.y * FirstMatchVisibility.Width + archer.x] = 2;

            int shots = 0, hits = 0;
            feed.Fx.Sound = (cue, _, _) =>
            {
                if (cue == SoundCue.ArrowShot) shots++;
                if (cue == SoundCue.ArrowHit) hits++;
            };
            feed.Fx.Observe(s, 0);
            s.tick = 1;
            archer.cooldown = FirstMatchCombat.CooldownTicks(archer.kind);
            s.missiles.list.Add(new MatchMissile { attacker = archer.id, team = archer.team, kind = archer.kind, target = target.id, arrives = 2 });
            feed.Fx.Observe(s, FirstMatchCombatFx.TickSeconds);
            Equal(visible ? 1 : 0, feed.Fx.ActiveArrows, "offline arrow follows shooter visibility");
            Equal(visible ? 1 : 0, shots, "offline launch sound keeps its existing visibility rule");

            s.tick = 2;
            target.hp -= 10;
            s.missiles.list.Clear();
            feed.Fx.Observe(s, 2 * FirstMatchCombatFx.TickSeconds);
            True(feed.Fx.ActiveFlashes > 0 && hits == 1 && target.hp == 80, "offline impact, hit sound and damage survive shooter fog");
        }

        keys.Append(" online_stats=1");
    }

    // These projection and projectile visibility checks use only managed code and can run under dotnet.
    static void VerifyOnlineStatsProjection()
    {
        var shadow = new MatchState { stats = null };
        var source = new ResultStatsView();
        var room = new RoomMatchView(source, 1, () => false);
        FirstMatchRuntime.FillShadow(shadow, room);
        var rows = FirstMatchResultScreen.Rows(shadow);
        Equal("11 12 13 14 18 19 16 17", string.Join(" ", Array.ConvertAll(rows, row => row.Human)), "online result local column follows seat 1");
        Equal("21 0 0 0 0 0 0 0", string.Join(" ", Array.ConvertAll(rows, row => row.Orc)), "online result tolerates partial and negative counts");
        var local = FirstMatchStats.Read(shadow, 0);
        Equal(0, local.SinceTick, "late view counts from match start");
        Equal(15, local.TroopsTrained, "online troops trained");
        Equal(20, local.BuildingsLost, "online buildings lost");
        Equal(1, local.Army, "online army excludes raised skeletons");
        Equal(FirstMatchStats.TrainingGold(FirstMatchRaces.Footman), local.Military, "online army gold comes from the live roster");

        FirstMatchRuntime.FillShadow(shadow, room);
        Equal(11, FirstMatchStats.Read(shadow, 0).Gold, "rereading totals does not double a delivery");
        True(!FirstMatchCombatFx.ShowProjectile(false, true, false), "offline hidden shooter");
        True(FirstMatchCombatFx.ShowProjectile(true, false, false), "offline visible shooter");
        True(!FirstMatchCombatFx.ShowProjectile(true, false, true), "online target must also be visible");
    }

    sealed class ResultStatsView : IMatchView, IMatchStatsView, IMatchBlocksView
    {
        public ViewMatchStats Stats(int seat) => seat == 1
            ? new ViewMatchStats { Gold = 11, Wood = 12, Stone = 13, UnitsTrained = 14, TroopsTrained = 15, BuildingsBuilt = 16,
                BuildingsRazed = 17, EnemiesKilled = 18, UnitsLost = 19, BuildingsLost = 20 }
            : new ViewMatchStats { Gold = 21, Wood = -1 };
        public int Tick => 90;
        public ViewOutcome Outcome => ViewOutcome.Defeat;
        public string OutcomeReason => "headquarters";
        public int Bank(int seat, int resource) => 0;
        public int Used(int seat) => 0;
        public int Reserved(int seat) => 0;
        public int UnitCount => 2;
        public int BuildingCount => 0;
        public ViewUnit Unit(int i) => new ViewUnit { Id = i + 1, Seat = 1, Hp = 50, Kind = i == 0 ? FirstMatchRaces.SkeletonWarrior : FirstMatchRaces.Footman };
        public ViewBuilding Building(int i) => default;
        public IReadOnlyList<ViewEvent> Events => Array.Empty<ViewEvent>();
        public int[] Visibility => null;
        public bool SmoothedPositions => false;
        public bool Supports(int kind, string extra = "") => false;
        public ViewBlocks Blocks { get; } = new ViewBlocks { Summons = { new ViewSummon { Unit = 1, Until = 100 } } };
    }
}
