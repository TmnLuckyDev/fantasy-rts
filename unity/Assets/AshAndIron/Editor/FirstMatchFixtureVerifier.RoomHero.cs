using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-515 room_hero: the room page's race and hero stay open until READY; the pick is what the offer, the agreed config and a rejoin carry; PICK FOR ME
// keeps one roll per race while the room lasts; the buttons are 48 CSS px and on the screen down to 320x568, normal and large text.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyRoomHero(System.Text.StringBuilder keys)
    {
        const string K = "room_hero: ";
        // The data: each offer carries its own race, and the agreed races reach both sides.
        var setup = new RoomSetup { Race0 = "human", Race1 = "orc" };
        var text = RoomKitStart.Offer(1, "", "undead") + "|" + RoomKitStart.Offer(0, "", "elf");
        True(RoomKitStart.TryRead(text, setup, RoomHeroKits.TryDecode, out var agreed, out _), K + "read");
        Equal("undead,elf", string.Join(",", agreed.Races), K + "races by seat");
        Equal("1,0", string.Join(",", agreed.Heroes), K + "heroes by seat");
        True(!RoomKitStart.TryRead(RoomKitStart.Offer(0, "", "giant") + "|0:", setup, RoomHeroKits.TryDecode, out _, out _), K + "unknown race refused");
        var warden = new HeroLoadout(1, new[] { 22, HeroTables.WarCry }, new[] { 1, 1 });
        True(RoomHeroKits.TryEncode(1, warden, out var code, out _), K + "a kit");
        var longest = RoomKitStart.Offer(0, code, "human") + "|" + RoomKitStart.Offer(0, code, "human");
        True(RoomKitStart.TryRead(longest, new RoomSetup { Race0 = "orc", Race1 = "orc" }, RoomHeroKits.TryDecode, out var custom, out _) && custom.Loadouts[0] != null && custom.Loadouts[1] != null, K + "a kit is read for the offer's race");
        True(!RoomSetup.TryParse(new RoomSetup().Encode().Replace(RoomSetup.Version, "b6-1"), out _, out _), K + "an older room is refused");

        // The page.
        var store = new MemorySetupStore(); var f = MakeFlow(store, false); f.Show(); int roll = 1; f.RandomHero = () => roll;
        var room = new ChoiceStubRoom { Setup = new RoomSetup { Map = FirstMatchSettings.AshfordOriginal } };
        f.OnlineVisible = true; SetRoomForTest(f, room);
        True(f.RoomChoiceOpen, K + "open before READY");
        True(f.OpenRoomRace(10f) && f.PickRows.Count == 5, K + "five races");
        True(f.PickRow(FirstMatchRaces.Undead, 11f) && room.LocalRace == FirstMatchRaces.Undead && f.Choice.playerRace == FirstMatchRaces.Undead, K + "the race is taken and kept");
        True(f.OpenRoomHero(12f) && f.HeroVisible && f.OpenKit(1, 13f) == FirstMatchKitScreen.HasChoices(FirstMatchRaces.Undead, 1), K + "hero page and HERO SKILLS over the room");
        True(f.Back(14f) && f.OnlineVisible && f.Room != null, K + "Back closes the picker, not the room");
        if (f.HeroVisible) f.Back(15f);
        roll = 1; Equal(1, f.RoomHero(FirstMatchRaces.Elf), K + "PICK FOR ME rolls");
        roll = 0; Equal(1, f.RoomHero(FirstMatchRaces.Elf), K + "one roll per race in a room");
        True(f.OpenHero(20f) && f.PickHero(0, 21f), K + "a chosen hero");
        Equal(0, f.RoomHero(FirstMatchRaces.Undead), K + "is what the room is told");
        room.LocalReady = true;
        True(!f.RoomChoiceOpen && !f.OpenRoomRace(30f) && !f.OpenRoomHero(31f), K + "READY locks");
        room.LocalReady = false; True(f.RoomChoiceOpen, K + "NOT READY opens again");
        True(FirstMatchFlow.RoomSummary(room, room.Setup).StartsWith(FirstMatchRaces.FactionName(FirstMatchRaces.Undead) + " vs your friend"), K + "nobody else yet");
        room.OpponentRace = FirstMatchRaces.Dwarf;
        True(FirstMatchFlow.RoomSummary(room, room.Setup).StartsWith(FirstMatchRaces.FactionName(FirstMatchRaces.Undead) + " vs " + FirstMatchRaces.FactionName(FirstMatchRaces.Dwarf)), K + "their race");

        // Places.
        bool large = FirstMatchComfort.LargeText;
        foreach (var c in new[] { new[] { 320, 568 }, new[] { 360, 640 }, new[] { 412, 915 }, new[] { 640, 360 } })
            foreach (var big in new[] { false, true })
            {
                FirstMatchComfort.LargeText = big;
                var h = FirstMatchHud.Compute(c[0] * 2, c[1] * 2, new Rect(0, 0, c[0] * 2, c[1] * 2), 2f); var l = FirstMatchOnlineScreen.Compute(h, OnlineStep.Room);
                var at = K + c[0] + "x" + c[1] + (big ? " large " : " ");
                var all = new List<Rect> { l.Title, l.Code, l.Copy, l.Summary, l.Status, l.Race, l.Hero, l.Primary, l.Secondary };
                for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) True(!all[i].Overlaps(all[j]), at + "overlap " + i + "," + j);
                foreach (var b in new[] { l.Race, l.Hero, l.Primary, l.Secondary }) True(b.height * h.CssScale >= 47.9f && b.width * h.CssScale >= 47.9f, at + "48 CSS px");
                True(l.Panel.y >= 0 && l.Panel.yMax <= h.Height && l.Panel.x >= 0 && l.Panel.xMax <= h.Width, at + "on the screen");
            }
        FirstMatchComfort.LargeText = large;
        keys.Append(" room_hero=1");
    }

    static void SetRoomForTest(FirstMatchFlow f, IRoomSession room)
    {
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(FirstMatchFlow).GetField("room", Hidden).SetValue(f, room);
        var step = typeof(FirstMatchFlow).GetField("onlineStep", Hidden); step.SetValue(f, OnlineStep.Room);
    }

    sealed class ChoiceStubRoom : IRoomSession, IRoomChoice
    {
        public RoomSetup Setup { get; set; }
        public string LocalRace { get; set; }
        public string OpponentRace { get; set; }
        public void SetRace(string race) { if (!LocalReady) LocalRace = race; }
        public bool LocalReady { get; set; }
        public string Name => "choice stub"; public IMatchView View => null; public IMatchCommandSink Sink => null;
        public bool Running => false; public bool Paused { get; set; } public string Status => "";
        public bool Start(MatchSessionRequest request) => true; public void Update(float deltaSeconds) { } public void Stop() { }
        public RoomPhase Phase => RoomPhase.Lobby; public string RoomCode => "HEROS"; public bool IsHost => true; public int Players => 1;
        public bool OpponentReady => false; public int Slot => -1;
        public string Error => ""; public bool OpponentLeft => false; public void SetReady(bool ready) => LocalReady = ready;
    }
}
