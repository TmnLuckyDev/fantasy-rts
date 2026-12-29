using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEditor;
using UnityEngine;

// AI-407 art_release: a series of matches with changing races in one presentation, as PLAY and NEW do it (old views removed, motion and effects reset,
// next frame draws the new state). After each switch only the two races of the match hold textures, materials, sprites and portraits, and everything
// enabled in the scene still resolves, death ghosts, rubble and portraits included.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunArtRelease() { var k = new StringBuilder(); VerifyArtRelease(k); Debug.Log("AI407_ART_RELEASE_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyArtRelease(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try { ArtReleaseSeries(); }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" art_release=1");
    }

    static void ArtReleaseSeries()
    {
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var type = typeof(FirstMatchAtlasArt);
        var loaded = (IDictionary)type.GetField("loaded", hidden).GetValue(null);
        var raceOf = type.GetMethod("RaceOfPrefix", hidden);
        var prefixes = new HashSet<string>();
        foreach (string n in ((IDictionary)type.GetField("Atlases", hidden).GetValue(null)).Values) prefixes.Add(n);
        foreach (string n in ((IDictionary)type.GetField("ByRace", hidden).GetValue(null)).Values) prefixes.Add(n);
        foreach (string n in ((IDictionary)type.GetField("UnitByRace", hidden).GetValue(null)).Values) prefixes.Add(n);

        // Start clean: loaded.Clear() orphans what earlier fixtures loaded, and the tap test's alpha cache would keep their sprites (and textures) alive.
        // The game never clears it like this; ReleaseAllBut unloads each atlas and calls Forget itself.
        FirstMatchAtlasArt.Force(true); loaded.Clear(); ((IDictionary)type.GetField("faded", hidden).GetValue(null)).Clear(); ((IDictionary)type.GetField("solid", hidden).GetValue(null)).Clear(); ((IDictionary)type.GetField("plainWalls", hidden).GetValue(null)).Clear(); FirstMatchSpriteAlpha.Forget(); EditorUtility.UnloadUnusedAssetsImmediate();
        var before = new HashSet<UnityEngine.Object>();
        foreach (var o in Resources.FindObjectsOfTypeAll<Material>()) before.Add(o);
        foreach (var o in Resources.FindObjectsOfTypeAll<Sprite>()) before.Add(o);
        foreach (var o in Resources.FindObjectsOfTypeAll<RenderTexture>()) before.Add(o);

        // The atlas prefix an object was made from, or null when it is not from a race atlas.
        string Owner(UnityEngine.Object o)
        {
            var n = o.name;
            if (o is Texture2D) { foreach (var suffix in new[] { "_atlas_mask", "_atlas", "_shadow" }) if (n.EndsWith(suffix) && prefixes.Contains(n.Substring(0, n.Length - suffix.Length))) return n.Substring(0, n.Length - suffix.Length); return null; }
            if (o is Material) return n.StartsWith("TeamSprite ") ? n.Split(' ')[1] : null;
            if (o is RenderTexture) return n.StartsWith("ai302f-portrait ") ? n.Substring("ai302f-portrait ".Length) : null;
            var sprite = (Sprite)o; return sprite.texture == null ? null : Owner(sprite.texture);
        }

        const string human = MatchSetup.Human, orc = MatchSetup.Orc, elf = "elf", dwarf = "dwarf", undead = "undead";
        var series = new[] { (human, orc), (elf, human), (undead, human), (dwarf, dwarf), (human, orc), (orc, human), (human, human), (undead, elf), (human, orc) };
        var first = new Dictionary<string, string>();
        using (var stage = new TouchStage(ArtMatch(series[0].Item1, series[0].Item2)))
        {
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            var views = stage.P.Get<Dictionary<int, GameObject>>("views");
            for (var i = 0; i < series.Length; i++)
            {
                var (player, opponent) = series[i];
                var what = "art_release: match " + (i + 1) + " " + player + " vs " + opponent;
                var s = ArtMatch(player, opponent);
                foreach (var view in views.Values) UnityEngine.Object.DestroyImmediate(view);
                views.Clear(); art.ResetEntityMotion(); stage.P.Set("state", s);
                var hall = ArtHall(s);
                // A wall and a Settlement per seat, and one unit per seat next to the hall, so both races have something to draw, to kill and to portray.
                for (var team = 0; team < 2; team++)
                {
                    var race = FirstMatchRaces.RaceOf(s, team); var dy = team == 0 ? 3 : -3;
                    foreach (var (role, dx) in new[] { (Role.Wall, -3), (Role.Settlement, 1) }) s.buildings.Add(new MatchUnit { id = s.nextId++, kind = FirstMatchRaces.Kind(race, role), team = team, x = hall.x + dx, y = hall.y + dy, hp = 100, order = "Idle" });
                    s.units.Add(new MatchUnit { id = s.nextId++, kind = FirstMatchRaces.Kind(race, Role.Worker), team = team, x = hall.x + 3, y = hall.y + dy, hp = 40, order = "Idle" });
                }

                void Only(string when)
                {
                    foreach (DictionaryEntry e in loaded) { var race = (string)raceOf.Invoke(null, new[] { e.Key }); True(race == player || race == opponent, what + ", " + when + ": " + e.Key + " is still cached"); }
                    var held = new List<UnityEngine.Object>(Resources.FindObjectsOfTypeAll<Texture2D>());
                    held.AddRange(Resources.FindObjectsOfTypeAll<Material>()); held.AddRange(Resources.FindObjectsOfTypeAll<Sprite>()); held.AddRange(Resources.FindObjectsOfTypeAll<RenderTexture>());
                    foreach (var o in held)
                    {
                        if (before.Contains(o)) continue;
                        var owner = Owner(o); if (owner == null) continue;
                        var race = (string)raceOf.Invoke(null, new object[] { owner });
                        True(race == player || race == opponent, what + ", " + when + ": " + o.GetType().Name + " " + o.name + " of " + race + " was not released");
                    }
                }

                void Resolves(string when)
                {
                    int painted = 0;
                    foreach (var sr in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
                    {
                        if (!sr.enabled || !sr.gameObject.activeInHierarchy) continue;
                        True(sr.sprite != null && sr.sharedMaterial != null, what + ", " + when + ": " + sr.gameObject.name + " draws nothing");
                        var m = sr.sharedMaterial;
                        if (!m.name.StartsWith("TeamSprite ")) continue;
                        True(m.GetTexture("_MainTex") != null && m.GetTexture("_MaskTex") != null && sr.sprite.texture != null, what + ", " + when + ": " + sr.gameObject.name + " lost its atlas");
                        painted++;
                    }
                    True(painted >= 4, what + ", " + when + ": painted renderers " + painted);
                }

                stage.Frame(hall, 25f); Only("first frame"); Resolves("first frame");
                var entities = new List<MatchUnit>(s.units); entities.AddRange(s.buildings);
                foreach (var e in entities)
                {
                    if (!views.TryGetValue(e.id, out var view) || !view.activeSelf) continue;
                    var portrait = art.Portrait(e); True(portrait != null, what + ": portrait of " + e.kind);
                    var sprite = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>().sprite;
                    if (sprite.texture.name.EndsWith("_atlas")) FirstMatchSpriteAlpha.Opaque(sprite, (int)sprite.rect.x, (int)sprite.rect.y);
                }
                // A unit and a building die: the death clip and the rubble come from the atlases.
                art.ObserveCombat(s);
                var dead = s.units.FindLast(u => u.team == 0); var razed = s.buildings.FindLast(b => b.team == 0);
                s.units.Remove(dead); s.buildings.Remove(razed); s.tick++;
                art.ObserveCombat(s); art.UpdateTransient();
                foreach (var id in new[] { dead.id, razed.id }) { UnityEngine.Object.DestroyImmediate(views[id]); views.Remove(id); art.RemoveEntity(id); }
                stage.Frame(hall, 25f); art.UpdateTransient(); Only("after combat"); Resolves("after combat");

                var names = new List<string>(); foreach (DictionaryEntry e in loaded) if (e.Value != null) names.Add((string)e.Key);
                names.Sort(StringComparer.Ordinal); var set = string.Join(",", names);
                var pair = string.CompareOrdinal(player, opponent) < 0 ? player + "+" + opponent : opponent + "+" + player;
                True(names.Count > 0, what + ": atlases are loaded");
                // The same pair of races holds the same atlases whenever it comes back, in either seat order.
                if (first.TryGetValue(pair, out var want)) Equal(want, set, what + ": the atlases of a returning pair"); else first[pair] = set;
            }
        }
        FirstMatchAtlasArt.Force(true);
    }
}
