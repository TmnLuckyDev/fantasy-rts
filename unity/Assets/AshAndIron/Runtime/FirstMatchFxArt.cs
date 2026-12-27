using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-400f: the painted projectiles, impacts, fire, smoke, dust, carried loads and ability marks (Art/Wave2/Fx, art/effects/paint_fx.py).
    // One small atlas, all sprites cut at load so drawing allocates nothing. Presentation only; on only with the painted art, so ?art=classic
    // keeps the old effects.
    public enum FxId
    {
        arrow, arrow_bone, arrow_leaf, quarrel, spear, throwing_axe, shot, cannonball, rock, tower_stone, tower_iron, tower_thorn, tower_skull, skull_shot, thorn_bolt,
        bolt_human, bolt_orc, bolt_dwarf, bolt_elf, bolt_undead,
        hit_spark, hit_arrow, hit_stone, hit_shell, hit_magic_human, hit_magic_orc, hit_magic_dwarf, hit_magic_elf, hit_magic_undead,
        muzzle, fire_small, smoke, collapse_dust, corpse_bones, carry_gold, carry_wood, carry_stone,
        ability_ring, mark_shield, mark_rage, mark_aim, mark_speed, heal, raise, chill
    }

    public static class FirstMatchFxArt
    {
        [Serializable] class FrameData { public int x, y, w, h, ox, oy; }
        [Serializable] class Variant { public string name; public FrameData[] frames; public int[] ms; public bool loop; }
        [Serializable] class Data { public float draw_scale; public int[] pivot_px; public Variant[] variants; }

        sealed class Clip { public Sprite[] sprites; public int[] ms; public int total; public bool loop, seat; }

        static Clip[] clips;
        static Texture2D colour, mask;
        static bool tried;
        static float scale = 1f;
        static readonly Material[] seatMats = new Material[FirstMatchSeatColour.Slots];
        static Material neutral;

        // Spark size against the painted 20x22 art. ?fxspark=<percent> overrides it for a side by side judgement.
        public const float SparkDefault = .8f, TowerStoneScale = 1.9f, ShaftHitScale = 1.3f, SiegeStoneScale = 1.2f;
        // AI-444: a siege stone is about 14 CSS px across at the closest zoom.
        public static float ShotScale(FxId id) => IsTowerShot(id) ? TowerStoneScale : id == FxId.rock || id == FxId.skull_shot ? SiegeStoneScale : 1f;
        static float spark = -1f;
        public static float SparkScale
        {
            get
            {
                if (spark >= 0f) return spark;
                spark = SparkDefault;
                var url = Application.absoluteURL ?? ""; var at = url.IndexOf("fxspark=", StringComparison.Ordinal);
                if (at >= 0) { var n = 0; var i = at + 8; while (i < url.Length && url[i] >= '0' && url[i] <= '9' && n < 1000) n = n * 10 + (url[i++] - '0'); if (n > 0) spark = n / 100f; }
                return spark;
            }
        }

        public static bool On => FirstMatchAtlasArt.Enabled && Load();
        // World scale of one sprite: the sprites are cut at 40 px per unit, drawn like the painted units.
        public static float Scale => scale;

        static bool Load()
        {
            if (tried) return clips != null;
            tried = true;
            colour = Resources.Load<Texture2D>("fx_atlas"); mask = Resources.Load<Texture2D>("fx_atlas_mask"); var json = Resources.Load<TextAsset>("fx_atlas");
            if (colour == null || mask == null || json == null) { Debug.LogWarning("Painted effects atlas unavailable; keeping the classic effects."); return false; }
            var data = JsonUtility.FromJson<Data>(json.text);
            scale = FirstMatchAtlasArt.Scale * (data.draw_scale > 0f ? data.draw_scale : 1f);
            var names = Enum.GetNames(typeof(FxId));
            var built = new Clip[names.Length];
            foreach (var v in data.variants)
            {
                var id = Array.IndexOf(names, v.name); if (id < 0) continue;
                var c = new Clip { sprites = new Sprite[v.frames.Length], ms = v.ms, loop = v.loop };
                for (var f = 0; f < v.frames.Length; f++)
                {
                    var fr = v.frames[f]; var p = data.pivot_px; c.total += v.ms[f];
                    var rect = new Rect(fr.x, colour.height - fr.y - fr.h, fr.w, fr.h); // JSON y counts from the top
                    c.sprites[f] = Sprite.Create(colour, rect, new Vector2((p[0] - fr.ox) / (float)fr.w, (fr.h - (p[1] - fr.oy)) / (float)fr.h), FirstMatchAtlasArt.Ppu, 0, SpriteMeshType.FullRect);
                    c.sprites[f].name = v.name;
                }
                built[id] = c;
            }
            for (var i = 0; i < built.Length; i++) if (built[i] == null) { Debug.LogWarning("Painted effects atlas lacks " + names[i] + "; keeping the classic effects."); return false; }
            // AI-442: every projectile carries a trail in the shooter's seat colour.
            for (var i = (int)FxId.arrow; i <= (int)FxId.bolt_undead; i++) built[i].seat = true;
            built[(int)FxId.corpse_bones].seat = built[(int)FxId.mark_shield].seat = true;
            clips = built;
            return true;
        }

        public static int Frames(FxId id) => clips[(int)id].sprites.Length;
        public static float Seconds(FxId id) => clips[(int)id].total / 1000f;
        public static bool Loops(FxId id) => clips[(int)id].loop;
        public static bool HasSeat(FxId id) => clips[(int)id].seat;
        public static Sprite Still(FxId id) => clips[(int)id].sprites[0];

        public static Sprite Frame(FxId id, float age)
        {
            var c = clips[(int)id];
            if (c.total <= 0) return c.sprites[0];
            var t = (int)(Mathf.Max(0f, age) * 1000f);
            if (c.loop) t %= c.total; else if (t >= c.total) return c.sprites[c.sprites.Length - 1];
            var f = 0; while (f < c.ms.Length - 1 && t >= c.ms[f]) { t -= c.ms[f]; f++; }
            return c.sprites[f];
        }

        // The seat-coloured material of the variants that have a team mask. It writes no occlusion stencil (effects neither hide nor reveal a unit).
        public static Material SeatMaterial(int team)
        {
            var s = FirstMatchSeatColour.Of(team);
            if (seatMats[s] != null) return seatMats[s];
            var m = Make("TeamSprite fx seat " + s); if (m == null) return null;
            m.SetColor("_Shadow", FirstMatchAtlasArt.SeatStep(s, 0)); m.SetColor("_Base", FirstMatchAtlasArt.SeatStep(s, 1)); m.SetColor("_Light", FirstMatchAtlasArt.SeatStep(s, 2));
            m.SetFloat("_Dark", FirstMatchAtlasArt.DarkSeat(s) ? 1f : 0f);
            return seatMats[s] = m;
        }

        // Corpses carry no team: one grey rag for all.
        public static Material NeutralMaterial
        {
            get
            {
                if (neutral != null) return neutral;
                var m = Make("TeamSprite fx neutral"); if (m == null) return null;
                m.SetColor("_Shadow", new Color(.20f, .18f, .16f)); m.SetColor("_Base", new Color(.42f, .38f, .33f)); m.SetColor("_Light", new Color(.62f, .58f, .50f));
                m.SetFloat("_Dark", 1f);
                return neutral = m;
            }
        }

        static Material Make(string name)
        {
            var shader = FirstMatchAtlasArt.ShaderSource(); if (shader == null) return null;
            var m = new Material(shader) { name = name };
            m.SetTexture("_MainTex", colour); m.SetTexture("_MaskTex", mask); m.SetFloat("_StencilPass", 0f);
            return m;
        }

        // What each shooter throws. No painted tower has archers standing on top, so towers lob one heavy shot each: a stone (Human, Orc), hot iron
        // (Dwarf), a thorn seed (Elf) or a ghost-lit skull (Undead).
        public static FxId Projectile(string kind)
        {
            switch (kind)
            {
                case FirstMatchRaces.Spearman: return FxId.spear;
                case FirstMatchRaces.Thunderer: return FxId.shot;
                case FirstMatchRaces.SylvanArcher:
                case FirstMatchRaces.ForestSentinel:
                case FirstMatchRaces.AelindraMoonwhisper: return FxId.arrow_leaf;
                case FirstMatchRaces.BoneArcher:
                case FirstMatchRaces.GraveMarksman: return FxId.arrow_bone;
                case FirstMatchRaces.Crossbowman: return FxId.quarrel;
                case FirstMatchRaces.AxeThrower: return FxId.throwing_axe;
                case FirstMatchRaces.RuneboltGunner:
                case FirstMatchRaces.BrommThunderforge: return FxId.bolt_dwarf;
                case FirstMatchRaces.VeshaEmberbow: return FxId.bolt_orc;
                case FirstMatchRaces.Malachar: return FxId.bolt_undead;
                case FirstMatchRaces.SiegeCannon: return FxId.cannonball;
                case FirstMatchRaces.ThornBallista:
                case FirstMatchRaces.GroveWarship: return FxId.thorn_bolt;
                case FirstMatchRaces.BoneCatapult: return FxId.skull_shot;
                case FirstMatchRaces.StoneBastion: return FxId.tower_iron;
                case FirstMatchRaces.LivingWatchtower: return FxId.tower_thorn;
                case FirstMatchRaces.BoneSpire: return FxId.tower_skull;
            }
            switch (FirstMatchRaces.RoleOf(kind))
            {
                case Role.Headquarters: return FxId.arrow;
                case Role.Tower: return FxId.tower_stone;
                case Role.Warship: return FxId.cannonball;
                case Role.Siege: return FxId.rock;
                default: return FxId.arrow;
            }
        }

        public static FxId Impact(FxId projectile)
        {
            switch (projectile)
            {
                case FxId.rock:
                case FxId.tower_stone:
                case FxId.skull_shot: return FxId.hit_stone;
                case FxId.tower_iron:
                case FxId.cannonball:
                case FxId.shot: return FxId.hit_shell;
                case FxId.bolt_human: return FxId.hit_magic_human;
                case FxId.bolt_orc: return FxId.hit_magic_orc;
                case FxId.bolt_dwarf: return FxId.hit_magic_dwarf;
                case FxId.tower_thorn:
                case FxId.bolt_elf: return FxId.hit_magic_elf;
                case FxId.tower_skull:
                case FxId.bolt_undead: return FxId.hit_magic_undead;
                default: return FxId.hit_arrow;
            }
        }

        public static bool IsTowerShot(FxId id) => id >= FxId.tower_stone && id <= FxId.tower_skull;

        public static FxId Magic(string race) => race == FirstMatchRaces.Orc ? FxId.hit_magic_orc : race == FirstMatchRaces.Dwarf ? FxId.hit_magic_dwarf
            : race == FirstMatchRaces.Elf ? FxId.hit_magic_elf : race == FirstMatchRaces.Undead ? FxId.hit_magic_undead : FxId.hit_magic_human;
    }
}
