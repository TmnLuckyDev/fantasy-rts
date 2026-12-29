using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-301i: the hero's three kit skills. A row of buttons left of DESELECT while the hero is selected (learn, cast, why not), the aim
    // of a targeted skill (range ring, footprint, snapped target) and a gold plus over a hero that has a point to spend.
    public sealed partial class FirstMatchRuntime
    {
        const float SkillLineSeconds = 4f;
        readonly FirstMatchSkills.Button[] skillButtons = new FirstMatchSkills.Button[FirstMatchKits.Slots];
        readonly Vector2Int[] caltropCells = new Vector2Int[4];
        int skillCount;
        GUIStyle skillName, skillNote;
        static Texture2D skillDot;

        MatchUnit SkillHero()
        {
            if (card == null || card.Hero <= 0 || state == null) return null;
            var u = Find(card.Hero); return FirstMatchSkills.KitHero(state, u) ? u : null;
        }

        bool SkillStripShown => DeselectShown && !paused && !selectMode && confirm.Length == 0 && (flow == null || !flow.Blocking) && SkillHero() != null;

        HudLayout WithSkills(HudLayout h)
        {
            if (SkillStripShown) h.Deselect = FirstMatchSkills.Deselect(h, ArmyShortcutCount() > 0);
            return h;
        }

        Rect SkillRect(HudLayout h, int i, int n) => FirstMatchSkills.ButtonRect(h, i, n, ArmyShortcutCount() > 0);

        int ReadSkills() => skillCount = SkillStripShown ? FirstMatchSkills.Buttons(state, SkillHero(), skillButtons) : 0;

        bool SkillHit(Vector2 pixel)
        {
            int n = ReadSkills(); var h = Hud();
            for (int i = 0; i < n; i++) if (h.ToPixels(SkillRect(h, i, n)).Contains(pixel)) return true;
            return false;
        }

        public static string SkillIcon(int id)
        {
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return FirstMatchHudIcons.Cry;
                case FirstMatchKits.ShoulderCharge: return FirstMatchHudIcons.Charge;
                case FirstMatchKits.MarkedQuarry: return FirstMatchHudIcons.Quarry;
                case FirstMatchKits.RaidersMark: return FirstMatchHudIcons.Mark;
                case FirstMatchKits.HamstringDart: return FirstMatchHudIcons.Dart;
                case FirstMatchKits.Brace: case FirstMatchKits.ThickHide: return FirstMatchHudIcons.Shield;
                case FirstMatchKits.BannerPlant: return FirstMatchHudIcons.Rally;
                case FirstMatchKits.Quickdraw: return FirstMatchHudIcons.Aim;
                case FirstMatchKits.SpottersFlare: return FirstMatchHudIcons.Explore;
                case FirstMatchKits.CaltropLine: return FirstMatchHudIcons.Caltrop;
                case FirstMatchKits.BloodRush: return FirstMatchHudIcons.Haste;
                case FirstMatchKits.HurledAxe: return FirstMatchHudIcons.Attack;
                case FirstMatchKits.FirePot: return FirstMatchHudIcons.Flame;
                case FirstMatchKits.Scavenger: return FirstMatchHudIcons.Heal;
                case FirstMatchKits.PaceBreaker: return FirstMatchHudIcons.Retreat;
                default: return FirstMatchHudIcons.Aim;
            }
        }

        void DrawSkills(HudLayout h)
        {
            DrawSkillBadge(h);
            DrawSkillAim(h);
            int n = ReadSkills(); if (n == 0) return;
            if (skillName == null || skillName.font != buttonStyle.font)
            {
                skillName = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
                skillNote = new GUIStyle(skillName) { fontStyle = FontStyle.Bold };
            }
            int armedSkill = FirstMatchSkills.Arm(armed);
            for (int i = 0; i < n; i++)
            {
                var b = skillButtons[i]; var r = SkillRect(h, i, n);
                bool dim = b.Face == FirstMatchSkills.Face.Locked || b.Face == FirstMatchSkills.Face.Cooling;
                var style = armedSkill == b.Skill ? armedStyle : b.Face == FirstMatchSkills.Face.Learn ? modeOnStyle : dim ? systemButtonStyle : b.Face == FirstMatchSkills.Face.Passive ? p2Style : buttonStyle;
                var type = Event.current.type;
                if (type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { if (b.CanRank) hold.Down(b.Skill, Time.unscaledTime); else hold = default; }
                bool tapped = Btn(r, "", style);
                if (type == EventType.Repaint) { DrawSkillFace(r, b); HoldSkill(r, b); }
                if (tapped && !hold.Swallows(b.Skill)) SkillTap(b);
            }
        }

        // AI-535: the long press that takes rank 2. It ends when the finger lifts or leaves the button.
        FirstMatchSkills.Hold hold;
        void HoldSkill(Rect r, FirstMatchSkills.Button b)
        {
            if (hold.Skill != b.Skill) return;
            bool down = Input.GetMouseButton(0) || Input.touchCount == 1;
            if (!down || !r.Contains(Event.current.mousePosition)) { if (!Input.GetMouseButtonUp(0)) hold = default; return; }
            // once the rank is taken the hold stays until the finger lifts, so that the lift does not cast
            int step = b.CanRank ? hold.Step(Time.unscaledTime) : 0;
            if (step == 1) ShowNotice(FirstMatchSkills.Rank2Line(b.Skill) + " Keep holding.", Time.unscaledTime + SkillLineSeconds);
            else if (step == 2) Learn(b.Skill, true);
        }

        void DrawSkillFace(Rect r, FirstMatchSkills.Button b)
        {
            float nameH = skillName.fontSize * 1.25f, side = Mathf.Min(30f, r.height - nameH - 4f);
            var icon = new Rect(r.center.x - side * .5f, r.y + Mathf.Max(2f, (r.height - side - nameH) * .5f), side, side);
            var tex = FirstMatchHudIcons.Get(SkillIcon(b.Skill));
            var colour = GUI.color;
            if (b.Face == FirstMatchSkills.Face.Locked || b.Face == FirstMatchSkills.Face.Cooling) GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * (b.Face == FirstMatchSkills.Face.Locked ? .6f : .35f));
            if (tex != null) GUI.DrawTexture(icon, tex, ScaleMode.ScaleToFit);
            GUI.color = colour;
            FitLabel(new Rect(r.x + 1f, icon.yMax, r.width - 2f, nameH), Cased(FirstMatchSkills.Short(b.Skill)), skillName);
            string note = b.Face == FirstMatchSkills.Face.Cooling ? b.Seconds + "s" : b.Face == FirstMatchSkills.Face.Locked ? "Lv" + b.NeedsLevel : b.Face == FirstMatchSkills.Face.Passive ? "ON" : "";
            // The level a locked skill waits for sits in the corner, so that the icon stays readable.
            var spot = b.Face == FirstMatchSkills.Face.Locked ? new Rect(r.xMax - 25f, r.y + 1f, 23f, nameH) : icon;
            if (note.Length > 0) Outlined(spot, note, b.Face == FirstMatchSkills.Face.Passive ? new Color(.65f, .95f, .55f) : Color.white);
            if (b.Face == FirstMatchSkills.Face.Learn || b.CanRank) Plus(new Rect(r.xMax - 20f, r.y + 2f, 18f, 18f));
            if (b.Rank == 2) Outlined(new Rect(r.x + 3f, r.y + 1f, 16f, nameH), "II", new Color(1f, .82f, .3f)); // AI-535
        }

        void Outlined(Rect r, string text, Color colour)
        {
            var keep = GUI.color; var box = new Rect(r.x - 12f, r.y, r.width + 24f, r.height);
            GUI.color = new Color(0f, 0f, 0f, keep.a);
            for (int k = 0; k < 4; k++) { var s = box; s.position += new Vector2(k < 2 ? k * 2 - 1 : 0, k < 2 ? 0 : k * 2 - 5); GUI.Label(s, text, skillNote); }
            GUI.color = colour; GUI.Label(box, text, skillNote); GUI.color = keep;
        }

        // A gold disc with a dark plus: "a skill can be learned".
        void Plus(Rect r)
        {
            SkillDot(r, new Color(.12f, .08f, .02f)); SkillDot(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(1f, .82f, .3f));
            var keep = GUI.color; GUI.color = new Color(.2f, .12f, .02f);
            GUI.DrawTexture(new Rect(r.center.x - r.width * .28f, r.center.y - 1.5f, r.width * .56f, 3f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.center.x - 1.5f, r.center.y - r.height * .28f, 3f, r.height * .56f), Texture2D.whiteTexture);
            GUI.color = keep;
        }

        static void SkillDot(Rect r, Color colour)
        {
            if (skillDot == null)
            {
                const int size = 32;
                skillDot = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude; skillDot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - d))); }
                skillDot.Apply(false, true);
            }
            var keep = GUI.color; GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * keep.a); GUI.DrawTexture(r, skillDot); GUI.color = keep;
        }

        // The own kit hero with an unspent point wears the plus on the land, selected or not; also on its portrait in the panel.
        void DrawSkillBadge(HudLayout h)
        {
            if (Event.current.type != EventType.Repaint || state == null || state.outcome.Length > 0 || menuOpen || sheet != SheetKind.None || overviewOpen || gameCamera == null) return;
            var kit = FirstMatchKits.HeroOfSeat(state, FirstMatchRaces.PlayerTeam); if (kit == null || FirstMatchKits.Points(state, FirstMatchRaces.PlayerTeam) <= 0) return;
            MatchUnit hero = null; foreach (var u in state.units) if (FirstMatchSkills.KitHero(state, u)) { hero = u; break; }
            if (hero == null) return;
            if (!h.Short && h.Portrait.width > 0 && selected == hero.id && !FirstMatchGroup.IsGroup(selectedGroup) && enemySel <= 0) Plus(new Rect(h.Portrait.xMax - 14f, h.Portrait.y - 4f, 18f, 18f));
            if (!ScreenSpot(new Vector2(hero.x, hero.y), hero.id, 1.9f, h, out var at) || IsHud(new Vector2(at.x * h.Scale, Screen.height - at.y * h.Scale))) return;
            Plus(new Rect(at.x - 11f, at.y - 22f, 22f, 22f));
        }

        // A point on the map in HUD layout units; `unit` > 0 follows the unit's drawn place.
        bool ScreenSpot(Vector2 cell, int unit, float height, HudLayout h, out Vector2 at)
        {
            if (unit > 0 && presentation != null && presentation.TryGetRenderedPosition(unit, out var drawn)) cell = drawn;
            var p = gameCamera.WorldToScreenPoint(new Vector3(cell.x, .08f + height, cell.y));
            at = new Vector2(p.x / h.Scale, (Screen.height - p.y) / h.Scale);
            return p.z > 0f;
        }

        void WorldDots(HudLayout h, Vector2 centre, float radius, Color colour, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                if (!ScreenSpot(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, 0, 0f, h, out var at)) continue;
                if (at.y < h.Top.yMax || at.y > (SkillStripShown ? h.Deselect.y : h.Bottom.y)) continue; // not across the buttons
                SkillDot(new Rect(at.x - size * .5f, at.y - size * .5f, size, size), colour);
            }
        }

        // The aim of the armed skill: the range round the hero, and, while a finger (or the mouse) is on the land, what a lift there would do.
        void DrawSkillAim(HudLayout h)
        {
            int skill = FirstMatchSkills.Arm(armed);
            if (skill == 0 || Event.current.type != EventType.Repaint || gameCamera == null || menuOpen || paused) return;
            var hero = SkillHero(); if (hero == null) return;
            float range = FirstMatchKits.Table.Skill(skill).Radius / (float)FirstMatchCombat.UnitsPerCell;
            var from = new Vector2(hero.x, hero.y);
            if (presentation != null && presentation.TryGetRenderedPosition(hero.id, out var drawn)) from = drawn;
            WorldDots(h, from, range, new Color(1f, .9f, .55f, .9f), Mathf.RoundToInt(range * 12f), 6f);
            Vector2 finger;
            if (Input.touchCount == 1 && touchFrame.Count == 1 && TargetPreviewContact(touch, 1, touchFrame[0], Time.unscaledTime)) finger = touchFrame[0].Pos;
            else if (Input.touchCount == 0 && desktopInput) finger = Input.mousePosition;
            else return;
            if (IsHud(finger) || !GroundHit(gameCamera.ScreenPointToRay(finger), out var hit)) return;
            int x = Mathf.RoundToInt(hit.point.x), y = Mathf.RoundToInt(hit.point.z);
            bool good = FirstMatchSkills.Snap(state, hero, skill, x, y, out int ax, out int ay, out int target).Length == 0;
            var tone = good ? new Color(.55f, 1f, .45f) : new Color(1f, .35f, .28f);
            var aim = new Vector2(ax, ay);
            if (skill == FirstMatchKits.CaltropLine)
            {
                FirstMatchSkills.Caltrops(hero, ax, ay, caltropCells, session is IRoomSession room && room.Slot == 1 ? 1 : 0);
                foreach (var c in caltropCells) WorldDots(h, c, .45f, tone, 8, 6f);
                return;
            }
            float footprint = skill == FirstMatchKits.SpottersFlare ? FirstMatchSkills.FlareCells : skill == FirstMatchKits.FirePot ? FirstMatchSkills.PotCells : .6f;
            if (target > 0 && presentation != null && presentation.TryGetRenderedPosition(target, out var at)) aim = at;
            WorldDots(h, aim, footprint, tone, Mathf.Max(12, Mathf.RoundToInt(footprint * 12f)), 7f);
            if (target > 0) WorldDots(h, aim, .35f, tone, 8, 6f);
        }

        void SkillTap(FirstMatchSkills.Button b)
        {
            if (Rejoining) return;
            var hero = SkillHero(); if (hero == null || !SelectGate()) return;
            float now = Time.unscaledTime;
            Debug.Log("AI301I_TAP skill=" + b.Skill + " face=" + b.Face + " tick=" + state.tick);
            if (b.Face == FirstMatchSkills.Face.Learn) { Learn(b.Skill); return; }
            var why = FirstMatchSkills.Reason(b);
            if (why.Length > 0) { Disarm(); ShowNotice(why, now + SkillLineSeconds); return; }
            if (FirstMatchSkills.AimOf(b.Skill) == FirstMatchSkills.Aim.None) { Disarm(); CastSkill(hero.id, b.Skill, hero.x, hero.y); return; }
            ToggleArm(FirstMatchSkills.ArmPrefix + b.Skill); // a second tap on the button cancels; nothing is used
            if (FirstMatchSkills.Arm(armed) == b.Skill) ShowNotice(FirstMatchSkills.Line(b.Skill, b.Rank), now + SkillLineSeconds);
        }

        void Learn(int skill, bool rank2 = false)
        {
            Disarm();
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.LearnSkill, null, 0, 0, rank2 ? skill + FirstMatchKits.Rank2Order : skill), (text, reason) =>
            {
                Debug.Log("AI301I_LEARN skill=" + skill + " reason=" + (text.Length > 0 ? "refused" : "ok") + " tick=" + state.tick);
                if (text.Length > 0) { Reject(text, 0, 0, false); toast.Show(text, Time.unscaledTime); return; }
                ShowNotice(FirstMatchSkills.Name(skill) + (rank2 ? " is rank 2. " : " learned. ") + FirstMatchSkills.Line(skill, rank2 ? 2 : 1), Time.unscaledTime + SkillLineSeconds);
                orderSeq++; Save();
            });
        }

        // The armed skill takes the clean tap on the land. A miss keeps it armed and costs nothing.
        void SkillAimTap(int skill, int x, int y)
        {
            var hero = SkillHero(); if (hero == null) { Disarm(); return; }
            var miss = FirstMatchSkills.Snap(state, hero, skill, x, y, out int ax, out int ay, out _);
            if (miss.Length > 0) { Reject(miss, x, y, true); toast.Show(miss, Time.unscaledTime); return; }
            CastSkill(hero.id, skill, ax, ay);
        }

        void CastSkill(int heroId, int skill, int x, int y)
        {
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.SkillCast, new[] { heroId }, x, y, skill), (text, reason) =>
            {
                Debug.Log("AI301I_CAST skill=" + skill + " x=" + x + " y=" + y + " reason=" + (text.Length > 0 ? "refused" : "ok") + " tick=" + state.tick);
                if (text.Length > 0) { Reject(text, 0, 0, false); toast.Show(text, Time.unscaledTime); return; } // the skill stays armed
                Disarm();
                if (reason != "sent") { ShowCast(skill, x, y); return; }
                pendingSkill = skill; pendingX = x; pendingY = y; pendingReady = SkillReadyAt(skill); pendingUntil = Time.unscaledTime + PendingCastSeconds;
            });
        }

        const float PendingCastSeconds = 3f;
        int pendingSkill, pendingX, pendingY, pendingReady; float pendingUntil;

        int SkillReadyAt(int skill) { int slot = state == null ? -1 : FirstMatchKits.SlotOf(state, FirstMatchRaces.PlayerTeam, skill); return slot < 0 ? 0 : state.kits.ready[FirstMatchRaces.PlayerTeam * FirstMatchKits.Slots + slot]; }

        // A session match: the order is only sent. The rules accepted when the skill's cooldown moves; a refusal is told by the session itself.
        void ConfirmSkillCast()
        {
            if (pendingSkill == 0) return;
            if (SkillReadyAt(pendingSkill) > pendingReady) { ShowCast(pendingSkill, pendingX, pendingY); pendingSkill = 0; }
            else if (Time.unscaledTime > pendingUntil) pendingSkill = 0;
        }

        void ShowCast(int skill, int x, int y)
        {
            notice = FirstMatchSkills.Name(skill) + "!" + (state != null && FirstMatchKits.CanRank2(state, FirstMatchRaces.PlayerTeam, skill) ? " Hold it for rank 2." : "");
            if (FirstMatchSkills.AimOf(skill) != FirstMatchSkills.Aim.None) presentation?.ShowMarker(x, y, MarkerKind.Cast);
            sound?.Play(SkillSound(skill)); orderSeq++; Save();
        }

        static SoundCue SkillSound(int id)
        {
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return SoundCue.Trained;
                case FirstMatchKits.Brace: return SoundCue.Built;
                case FirstMatchKits.BannerPlant: case FirstMatchKits.CaltropLine: return SoundCue.Place;
                case FirstMatchKits.Quickdraw: case FirstMatchKits.SpottersFlare: case FirstMatchKits.MarkedQuarry: case FirstMatchKits.RaidersMark: case FirstMatchKits.HamstringDart: return SoundCue.ArrowShot;
                case FirstMatchKits.HurledAxe: case FirstMatchKits.BloodRush: case FirstMatchKits.ShoulderCharge: return SoundCue.Sword;
                case FirstMatchKits.FirePot: return SoundCue.Siege;
                default: return SoundCue.SelectOrc;
            }
        }
    }
}
