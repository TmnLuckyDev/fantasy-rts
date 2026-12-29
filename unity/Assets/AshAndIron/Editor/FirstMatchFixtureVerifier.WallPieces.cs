using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-400g wall_pieces: the piece of every neighbour pattern (N=1, E=2, S=4, W=8), and in a real view pass the baked curtain, the cut posts, the cracks and
// the whole-piece tap area for every race.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyWallPieces(StringBuilder keys)
    {
        // curtain only between a north and a south neighbour; else the post keeps the arms that lead somewhere; a lone wall stays whole
        var curtain = "0000010000000000"; var west = "0111101100000000"; var east = "0100110000001100";
        for (var m = 0; m < 16; m++)
        {
            var wantWest = m != 0 && m != 5 && (m & FirstMatchWallPieces.West) == 0; var wantEast = m != 0 && m != 5 && (m & FirstMatchWallPieces.East) == 0;
            Equal(curtain[m] == '1', FirstMatchWallPieces.Curtain(m), "wall_pieces: curtain of " + m);
            Equal(wantWest, FirstMatchWallPieces.CutWest(m), "wall_pieces: west arm of " + m);
            Equal(wantEast, FirstMatchWallPieces.CutEast(m), "wall_pieces: east arm of " + m);
        }
        foreach (var (hp, level) in new[] { (1f, 0), (.86f, 0), (.75f, 1), (.5f, 2), (.25f, 3) }) Equal(level, FirstMatchWallPieces.DamageLevel(hp), "wall_pieces: cracks at " + hp);
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            FirstMatchAtlasArt.Force(true);
            var races = FirstMatchRaces.AllRaceIds;
            foreach (var race in races) { WallPiecesDrawn(race); WallSitesDrawn(race); }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" wall_pieces=1 wall_sites=1");
    }

    static void WallPiecesDrawn(string race)
    {
        var s = ArtMatch(race, race == "human" ? "orc" : "human"); var hall = ArtHall(s); var kind = FirstMatchRaces.Kind(race, Role.Wall);
        MatchUnit Add(int dx, int dy, int team = 0) { var u = new MatchUnit { id = s.nextId++, kind = kind, team = team, x = hall.x + dx, y = hall.y + dy, order = "Ready" }; u.hp = FirstMatchProgression.MaxHp(s, u); s.buildings.Add(u); return u; }
        // an L: a vertical run of three going north from a corner, and two going east
        var corner = Add(3, -2); var middle = Add(3, -1); var top = Add(3, 0); var east = Add(4, -2); var lone = Add(-4, 2);
        using (var stage = new TouchStage(s))
        {
            SpriteRenderer Drawn(MatchUnit u) => stage.P.Get<Dictionary<int, GameObject>>("views")[u.id].transform.Find("painted sprite").GetComponent<SpriteRenderer>();
            stage.Frame(hall, 25f);
            Equal("ns_idle-S-0", Drawn(middle).sprite.name, "wall_pieces: curtain of " + race);
            Equal("idle-S-cut1", Drawn(corner).sprite.name, "wall_pieces: corner of " + race);
            Equal("idle-S-cut3", Drawn(top).sprite.name, "wall_pieces: north end of " + race);
            Equal("idle-S-cut2", Drawn(east).sprite.name, "wall_pieces: east end of " + race);
            Equal("idle-S-0", Drawn(lone).sprite.name, "wall_pieces: lone wall of " + race);
            foreach (var u in new[] { corner, middle, top, east, lone }) Equal("idle-S-0", FirstMatchAtlasArt.PlainWall(Drawn(u).sprite).name, "wall_pieces: tap piece of " + race);
            True(Drawn(middle).transform.Find("wall cracks") == null && Drawn(middle).color == Color.white, "wall_pieces: a whole wall of " + race + " has no cracks");
            foreach (var (share, level, stageName) in new[] { (.75f, 1, "idle"), (.5f, 2, "d1"), (.25f, 3, "d2") })
            {
                middle.hp = Mathf.RoundToInt(FirstMatchProgression.MaxHp(s, middle) * share); stage.Frame(hall, 25f);
                var sr = Drawn(middle); var cracks = sr.transform.Find("wall cracks").GetComponent<SpriteRenderer>();
                Equal("ns_" + stageName + "-S-0", sr.sprite.name, "wall_pieces: damaged curtain of " + race);
                True(cracks.enabled && cracks.sprite.name == "cracks-" + level && sr.color.a == 1f && sr.color.r < 1f, "wall_pieces: level " + level + " of " + race);
            }
            middle.hp = 0; stage.Frame(hall, 25f);
            Equal("idle-S-0", Drawn(top).sprite.name, "wall_pieces: the north end of " + race + " stands alone once the middle is gone");
        }
    }

    // AI-487 wall_sites: sites join their neighbours at every stage, the lowered curtain grows, a north end of a corner reaches up, the tap piece is the stage's.
    static void WallSitesDrawn(string race)
    {
        var s = ArtMatch(race, race == "human" ? "orc" : "human"); var hall = ArtHall(s); var kind = FirstMatchRaces.Kind(race, Role.Wall);
        MatchUnit Add(int dx, int dy) { var u = new MatchUnit { id = s.nextId++, kind = kind, team = 0, x = hall.x + dx, y = hall.y + dy, order = "Building" }; u.hp = FirstMatchProgression.MaxHp(s, u); s.buildings.Add(u); return u; }
        var corner = Add(3, -2); var middle = Add(3, -1); var top = Add(3, 0); var east = Add(4, -2);
        using (var stage = new TouchStage(s))
        {
            Transform Art(MatchUnit u) => stage.P.Get<Dictionary<int, GameObject>>("views")[u.id].transform.Find("painted sprite");
            SpriteRenderer Drawn(MatchUnit u) => Art(u).GetComponent<SpriteRenderer>();
            SpriteRenderer Part(MatchUnit u, string name) { var t = Art(u).Find(FirstMatchAtlasArt.SiteName + "/" + name); return t != null && t.gameObject.activeSelf ? t.GetComponent<SpriteRenderer>() : null; }
            var faces = new List<float>();
            for (var i = 0; i < 3; i++)
            {
                foreach (var u in s.buildings) u.work = FirstMatchTroops.BuildTicks(kind) * (i * 2 + 1) / 6;
                stage.Frame(hall, 25f);
                var label = "wall_sites: " + race + " stage " + (i + 1);
                var face = Part(middle, FirstMatchAtlasArt.WallFaceName);
                True(Drawn(middle).sprite.name.StartsWith("ns_idle") && face != null && Part(middle, "outline").sprite.name == "ns_idle-S-0", label + " curtain, " + Drawn(middle).sprite.name);
                faces.Add(face.sprite.rect.height);
                True((Part(middle, FirstMatchAtlasArt.WallRailName) != null) == (i < 2) && Part(middle, FirstMatchAtlasArt.WallTieName) != null && Drawn(middle).color.r < 1f, label + " reads unfinished: tied, dim, open down the middle until the last stage");
                True(Part(corner, FirstMatchAtlasArt.WallLinkName) != null && Part(top, FirstMatchAtlasArt.WallLinkName) == null && Part(east, FirstMatchAtlasArt.WallLinkName) == null, label + " only a wall to the north is reached up to");
                Equal("idle-S-cut1", Part(corner, "outline").sprite.name, label + " corner outline");
                True(Drawn(corner).sprite.rect.width < Drawn(corner).sprite.texture.width && Drawn(corner).sprite.rect.width < 50f, label + " the corner loses its west arm, " + Drawn(corner).sprite.rect.width);
                True(FirstMatchAtlasArt.PlainWall(Drawn(corner).sprite).rect.width > 50f && FirstMatchAtlasArt.PlainWall(Drawn(middle).sprite).rect.width > 50f, label + " taps keep the stage's whole piece");
            }
            True(faces[0] < faces[1] && faces[1] < faces[2], "wall_sites: the curtain rises, " + race);
            foreach (var u in s.buildings) { u.order = "Ready"; u.work = 0; }
            stage.Frame(hall, 25f);
            True(Drawn(middle).sprite.name == "ns_idle-S-0" && Part(middle, FirstMatchAtlasArt.WallFaceName) == null && !Art(middle).Find(FirstMatchAtlasArt.SiteName).gameObject.activeSelf, "wall_sites: the finished curtain of " + race + " is bare");
        }
    }
}
