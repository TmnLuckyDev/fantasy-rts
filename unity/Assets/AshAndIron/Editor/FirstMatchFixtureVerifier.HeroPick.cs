using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-459 hero_pick: a player who never chose has PICK FOR ME and PLAY NOW works at once; a tapped hero is kept per race; PICK FOR ME rolls for each new match and
// the match settings only ever hold a real hero (0 or 1). The hero card and the picker rows are at least 44 css px high on every phone size.
// hero_room: an older build and this one refuse each other's rooms, and a room match starts with both players' heroes, the local one first.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHeroPick(System.Text.StringBuilder keys)
    {
        var store = new MemorySetupStore(); MatchState current = null; FirstMatchFlow f = null; int roll = 1;
        f = MakeFlow(store, false, () => current = FirstMatchSetup.Start(f.Choice, f.LaunchSettings, out _), null, () => current);
        f.RandomHero = () => roll;
        // First start.
        Equal(FirstMatchFlow.PickForMe, f.HeroChoice(H), "hero_pick: a new player has PICK FOR ME");
        True(f.Play(10f) && current.settings.heroes.Length == 2 && current.settings.heroes[0] == 1, "hero_pick: PLAY NOW starts at once with a rolled hero");
        True(current.units.Exists(u => u.team == 0 && u.kind == FirstMatchRaces.NeraThePathfinder), "hero_pick: the rolled hero stands there");
        Equal(FirstMatchRaces.NeraThePathfinder + " leads your army. Tap a unit to select it.", FirstMatchRuntime.HeroNotice(current), "hero_pick: the match names the hero");
        // Every new match rolls again; the choice itself stays PICK FOR ME.
        f.Show(); current = null; roll = 0; True(f.Play(20f) && current.settings.heroes[0] == 0, "hero_pick: the next match rolls again");
        roll = 1; True(f.PlayAgain(30f) && current.settings.heroes[0] == 1 && f.HeroChoice(H) == FirstMatchFlow.PickForMe, "hero_pick: PLAY AGAIN rolls again");
        // A tapped hero is stored per race and wins over the dice.
        f.Show(); True(f.OpenHero(40f) && f.HeroVisible && f.PickHero(0, 41f) && !f.HeroVisible, "hero_pick: the card opens and a row chooses");
        current = null; roll = 1; True(f.Play(50f) && current.settings.heroes[0] == 0, "hero_pick: the chosen hero starts");
        Equal(FirstMatchFlow.PickForMe, f.HeroChoice(O), "hero_pick: the choice is per race");
        var again = MakeFlow(store, false); Equal(0, again.HeroChoice(H), "hero_pick: the choice is kept");
        // Back to PICK FOR ME.
        f.Show(); f.OpenHero(60f); f.PickHero(FirstMatchFlow.PickForMe, 61f);
        Equal(FirstMatchFlow.PickForMe, MakeFlow(store, false).HeroChoice(H), "hero_pick: PICK FOR ME is stored too");
        // No settings ever hold an unresolved choice, whatever the dice say.
        float tap = 100f;
        foreach (var race in FirstMatchRaces.AllRaceIds)
            foreach (var die in new[] { -1, 0, 1, 7 })
            {
                roll = die; f.Choice.playerRace = race; current = null; f.Show();
                True(f.Play(tap += 10f), "hero_pick: play " + race);
                var h = current.settings.heroes;
                True(h.Length == 2 && (h[0] == 0 || h[0] == 1) && (h[1] == 0 || h[1] == 1), "hero_pick: a real hero in the settings of " + race);
            }
        Equal(0, f.StartSettings.heroes.Length, "hero_pick: the menu settings themselves carry none");

        foreach (var c in new[] { new[] { 360, 640 }, new[] { 390, 844 }, new[] { 640, 360 }, new[] { 420, 740 }, new[] { 320, 568 } })
        {
            var h = FirstMatchHud.Compute(c[0], c[1], new Rect(0, 0, c[0], c[1])); var tag = "hero_pick " + c[0] + "x" + c[1] + " ";
            foreach (var save in new[] { false, true })
            {
                var l = FirstMatchSetupScreen.Compute(h, save, false, 5, true);
                True(l.Hero.height * h.Scale >= 44f && l.Hero.width * h.Scale >= 44f, tag + "the hero card can be tapped");
                foreach (var card in l.Cards) True(!card.Overlaps(l.Hero), tag + "the hero card has its own place");
                True(!l.Hero.Overlaps(l.Play) && l.Panel.Contains(l.Hero.min) && l.Panel.Contains(l.Hero.max), tag + "inside the panel, clear of PLAY NOW");
            }
            var p = FirstMatchSetupScreen.ComputeHero(h);
            foreach (var row in p.Rows) True(row.height * h.Scale >= 44f, tag + "picker rows can be tapped");
            True(p.Panel.y >= 0 && p.Bottom <= h.Height && p.Back.yMax <= p.Panel.yMax, tag + "the picker fits");
        }
        keys.Append(" hero_pick=1");
    }

    static void VerifyHeroRoom(System.Text.StringBuilder keys)
    {
        True(!RoomSetup.TryParse(new RoomSetup().Encode().Replace(RoomSetup.Version, "ai253a-1"), out _, out var why) && why.Contains("different version"), "hero_room: an older room is refused");
        for (int slot = 0; slot < 2; slot++)
        {
            MatchState current = null; FirstMatchFlow f = null;
            f = MakeFlow(new MemorySetupStore(), false, () => current = FirstMatchSetup.Start(f.Choice, f.LaunchSettings, out _), null, () => current);
            var room = new HeroStubRoom { Seat = slot, Setup = new RoomSetup { Map = FirstMatchSettings.AshfordOriginal, Heroes = new[] { 1, 0 } } };
            True(f.LaunchRoom(room), "hero_room: the room match starts");
            Equal(slot == 0 ? 1 : 0, current.settings.heroes[0], "hero_room: seat " + slot + " starts with its own hero");
            Equal(14, FirstMatchSimulation.PopulationLimit(current, 0), "hero_room: the room match has the hero start");
        }
        keys.Append(" hero_room=1");
    }

    sealed class HeroStubRoom : IRoomSession
    {
        public int Seat;
        public RoomSetup Setup { get; set; }
        public string Name => "hero stub"; public IMatchView View => null; public IMatchCommandSink Sink => null;
        public bool Running => true; public bool Paused { get; set; } public string Status => "running";
        public bool Start(MatchSessionRequest request) => true; public void Update(float deltaSeconds) { } public void Stop() { }
        public RoomPhase Phase => RoomPhase.Running; public string RoomCode => "HEROS"; public bool IsHost => Seat == 0; public int Players => 2;
        public bool LocalReady => true; public bool OpponentReady => true; public int Slot => Seat;
        public string Error => ""; public bool OpponentLeft => false; public void SetReady(bool ready) { }
    }
}
