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
        readonly FirstMatchSkills.Button[] skillButtons = new FirstMatchSkills.Button[FirstMatchKits.Slots + 1];
        readonly Vector2Int[] caltropCells = new Vector2Int[4];
        int skillCount;
        GUIStyle skillName, skillNote;
        static Texture2D skillDot;
        public static readonly Color LockedSkillFill = new Color(.075f, .083f, .086f);
        public static readonly Color LockedSkillInk = new Color(.62f, .64f, .65f);
        static readonly Color ReadySkillEdge = new Color(1f, .82f, .37f);

        public static void DrawSkillIcon(Rect rect, int skill, bool grey)
        {
            var key = SkillIcon(skill);
            var icon = grey ? FirstMatchHudIcons.GreySkill(key) : FirstMatchHudIcons.Get(key);
            if (icon != null) GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
        }

        public static void DrawSkillPadlock(Rect rect) => GUI.DrawTexture(rect, FirstMatchFlow.CampaignPadlock(), ScaleMode.ScaleToFit);

        static void SkillFill(Rect rect, Color tint)
        {
            var old = GUI.color;
            GUI.color *= tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void ReadyEdge(Rect r)
        {
            const float edge = 2f;
            SkillFill(new Rect(r.x, r.y, r.width, edge), ReadySkillEdge);
            SkillFill(new Rect(r.x, r.yMax - edge, r.width, edge), ReadySkillEdge);
            SkillFill(new Rect(r.x, r.y, edge, r.height), ReadySkillEdge);
            SkillFill(new Rect(r.xMax - edge, r.y, edge, r.height), ReadySkillEdge);
        }

        MatchUnit SkillHero()
        {
            if (card == null || card.Hero <= 0 || state == null) return null;
            var u = Find(card.Hero); return FirstMatchSkills.KitHero(state, u) ? u : null;
        }

        bool SkillStripShown => DeselectShown && !paused && !selectMode && confirm.Length == 0 && (flow == null || !flow.Blocking) && SkillHero() != null;

        HudLayout WithSkills(HudLayout h)
        {
            if (SkillStripShown) h.Deselect = FirstMatchSkills.Deselect(h, ReadSkills(), ArmyShortcutCount() > 0);
            return MissionLayout(h); // AI-525
        }

        Rect SkillRect(HudLayout h, int i, int n) => FirstMatchSkills.ButtonRect(h, i, n, ArmyShortcutCount() > 0);

        int ReadSkills() => skillCount = SkillStripShown ? FirstMatchSkills.Row(state, SkillHero(), skillButtons) : 0;

        bool SkillHit(Vector2 pixel)
        {
            int n = ReadSkills(); var h = Hud();
            for (int i = 0; i < n; i++) if (skillButtons[i].Face != FirstMatchSkills.Face.Empty && h.ToPixels(SkillRect(h, i, n)).Contains(pixel)) return true;
            return false;
        }

        public static string SkillIcon(int id)
        {
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return FirstMatchHudIcons.Army;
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
            skillName.fontSize = skillNote.fontSize = FirstMatchHud.FontUnits(h.CssScale);
            int armedSkill = FirstMatchSkills.Arm(armed);
            for (int i = 0; i < n; i++)
            {
                var b = skillButtons[i]; var r = SkillRect(h, i, n);
                if (b.Face == FirstMatchSkills.Face.Empty) continue;
                if (b.Face == FirstMatchSkills.Face.Spend) // AI-535: the one way to spend a point; it never casts
                {
                    Btn(r, "", modeOnStyle, "skill-spend", OpenSkillSheet);
                    if (Event.current.type == EventType.Repaint) DrawSpendFace(r, b.Seconds);
                    continue;
                }
                bool dim = b.Face == FirstMatchSkills.Face.Locked || b.Face == FirstMatchSkills.Face.Cooling;
                var style = armedSkill == b.Skill ? armedStyle : dim ? systemButtonStyle : b.Face == FirstMatchSkills.Face.Passive ? p2Style : buttonStyle;
                int heroId = card.Hero;
                Btn(r, "", style, "skill:" + b.Skill, () => TapCapturedSkill(heroId, b));
                if (Event.current.type == EventType.Repaint) DrawSkillFace(r, b);
            }
        }

        void TapCapturedSkill(int heroId, FirstMatchSkills.Button pressed)
        {
            if (card?.Hero != heroId) return;
            if (pressed.Face == FirstMatchSkills.Face.Locked) { SkillTap(pressed); return; }
            int n = ReadSkills();
            for (int i = 0; i < n; i++)
                if (skillButtons[i].Skill == pressed.Skill) { SkillTap(skillButtons[i]); return; }
        }

        // A gold disc with the number of points over the words, like the other buttons' picture over their name.
        void DrawSpendFace(Rect r, int points)
        {
            float nameH = skillName.fontSize * 1.25f, side = Mathf.Min(30f, r.height - nameH - 4f);
            var disc = new Rect(r.center.x - side * .5f, r.y + Mathf.Max(2f, (r.height - side - nameH) * .5f), side, side);
            SkillDot(disc, new Color(.12f, .08f, .02f)); SkillDot(new Rect(disc.x + 2, disc.y + 2, disc.width - 4, disc.height - 4), new Color(1f, .82f, .3f));
            var keep = GUI.color; var ink = skillNote.normal.textColor; skillNote.normal.textColor = new Color(.2f, .12f, .02f);
            GUI.Label(new Rect(disc.x - 8f, disc.y, disc.width + 16f, disc.height), points.ToString(), skillNote);
            skillNote.normal.textColor = ink; GUI.color = keep;
            FitLabel(new Rect(r.x + 1f, disc.yMax, r.width - 2f, nameH), "SKILL +", skillName);
        }

        void OpenSkillSheet()
        {
            var hero = SkillHero(); if (hero == null || !SelectGate()) return;
            OpenSheet(SheetKind.Skills, hero.id);
            skillSheetGuard = Time.unscaledTime + SkillSheetGrace;
        }

        // AI-535: the sheet. A tap takes one thing; it closes by itself when no point can be used any more. The short guard stops a double tap
        // from buying rank 2 where LEARN just stood.
        const float SkillSheetGrace = .35f;
        float skillSheetGuard;
        readonly FirstMatchSkills.Button[] sheetSkills = new FirstMatchSkills.Button[FirstMatchKits.Slots];
        GUIStyle sheetName, sheetText;

        void DrawSkillSheet(HudLayout h, SheetLayout l)
        {
            var hero = Find(sheetSite);
            if (hero == null || !FirstMatchSkills.CanSpend(state, hero)) { CloseSheet(); return; }
            if (sheetName == null || sheetName.font != buttonStyle.font)
            {
                sheetName = new GUIStyle(statusStyle) { alignment = TextAnchor.UpperLeft, wordWrap = false, fontStyle = FontStyle.Bold, padding = new RectOffset() };
                sheetText = new GUIStyle(statusStyle) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontStyle = FontStyle.Normal, padding = new RectOffset() };
            }
            int font = FirstMatchHud.FontUnits(h.CssScale), floor = FirstMatchHud.NormalFont(h.CssScale), points = FirstMatchKits.Points(state, hero.team);
            DrawFrame(l.Panel);
            GUI.Label(l.Title, "SKILLS  \u00b7  " + points + (points == 1 ? " POINT" : " POINTS"), titleStyle);
            int n = FirstMatchSkills.Buttons(state, hero, sheetSkills);
            for (int i = 0; i < n; i++)
            {
                var b = sheetSkills[i]; var row = l.Rows[i]; var take = l.Starts[i];
                bool lockedSkill = b.Face == FirstMatchSkills.Face.Locked;
                var ink = sheetName.normal.textColor;
                var bodyInk = sheetText.normal.textColor;
                if (lockedSkill)
                {
                    SkillFill(row, LockedSkillFill);
                    sheetName.normal.textColor = sheetText.normal.textColor = LockedSkillInk;
                }
                else DrawPiece(row);
                float icon = Mathf.Min(32f, row.height - 8f);
                DrawSkillIcon(new Rect(row.x + 6f, row.y + (row.height - icon) * .5f, icon, icon), b.Skill, lockedSkill);
                float x = row.x + icon + 12f, w = take.x - x - 6f;
                // the largest size from the page's own down to 13.7 CSS px at which name and text stand in the row
                var words = new GUIContent(FirstMatchSkills.SheetText(b));
                sheetName.fontSize = sheetText.fontSize = font;
                float nameH = font * 1.25f, textH = sheetText.CalcHeight(words, w);
                for (int size = font - 1; size >= floor && nameH + textH > row.height - 4f; size--)
                {
                    sheetName.fontSize = sheetText.fontSize = size;
                    nameH = size * 1.25f;
                    textH = sheetText.CalcHeight(words, w);
                }
                float top = row.y + Mathf.Max(2f, (row.height - nameH - textH) * .5f);
                FitLabel(new Rect(x, top, w, nameH), FirstMatchSkills.Name(b.Skill), sheetName, FirstMatchSkills.Short(b.Skill));
                GUI.Label(new Rect(x, top + nameH, w, row.yMax - top - nameH), words, sheetText);
                if (FirstMatchSkills.SheetTakes(b))
                {
                    if (Btn(take, FirstMatchSkills.SheetWord(b), modeOnStyle) && !paused && Time.unscaledTime >= skillSheetGuard) SheetTake(b);
                }
                else if (lockedSkill)
                {
                    float lockSize = Mathf.Min(18 * h.UnitsPerCss, take.height * .44f);
                    DrawSkillPadlock(new Rect(take.center.x - lockSize * .5f, take.y, lockSize, lockSize));
                    FitLabel(new Rect(take.x, take.y + lockSize, take.width, take.height - lockSize), FirstMatchSkills.FaceNote(b), skillNote);
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none)) toast.Info(FirstMatchSkills.Reason(b), Time.unscaledTime);
                }
                else FitLabel(take, FirstMatchSkills.SheetWord(b), skillName);
                sheetName.normal.textColor = ink;
                sheetText.normal.textColor = bodyInk;
            }
            if (Btn(l.Close, "CLOSE", stopButtonStyle)) CloseSheet();
        }

        void SheetTake(FirstMatchSkills.Button b)
        {
            if (Rejoining || !SelectGate()) return;
            skillSheetGuard = Time.unscaledTime + SkillSheetGrace;
            Learn(b.Skill, b.CanRank);
        }

        void DrawSkillFace(Rect r, FirstMatchSkills.Button b)
        {
            float nameH = skillName.fontSize * 1.25f, side = Mathf.Min(30f, r.height - nameH - 4f);
            var icon = new Rect(r.center.x - side * .5f, r.y + Mathf.Max(2f, (r.height - side - nameH) * .5f), side, side);
            var colour = GUI.color;
            string note = FirstMatchSkills.FaceNote(b);
            if (b.Face == FirstMatchSkills.Face.Locked)
            {
                float textH = Mathf.Min(nameH, r.height * .30f);
                float art = Mathf.Min(Mathf.Min(r.width * .40f, r.height - 2 * textH - 5f), side);
                var artRow = new Rect(r.center.x - art, r.y + 3f, art, art);
                if (lowerPress.Id != "skill:" + b.Skill) SkillFill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), LockedSkillFill);
                DrawSkillIcon(artRow, b.Skill, true);
                DrawSkillPadlock(new Rect(artRow.xMax, artRow.y, art, art));
                var ink = skillName.normal.textColor;
                skillName.normal.textColor = LockedSkillInk;
                FitLabel(new Rect(r.x + 1, r.yMax - 2 * textH - 1, r.width - 2, textH), Cased(FirstMatchSkills.Short(b.Skill)), skillName);
                skillName.normal.textColor = ink;
                FitLabel(new Rect(r.x + 1, r.yMax - textH - 1, r.width - 2, textH), note, skillNote);
                return;
            }

            var labelInk = skillName.normal.textColor;
            if (b.Face == FirstMatchSkills.Face.Cooling)
            {
                GUI.color = colour * new Color(1f, 1f, 1f, .35f);
                skillName.normal.textColor = LockedSkillInk;
            }
            DrawSkillIcon(icon, b.Skill, false);
            GUI.color = colour;
            FitLabel(new Rect(r.x + 1f, icon.yMax, r.width - 2f, nameH), Cased(FirstMatchSkills.Short(b.Skill)), skillName);
            skillName.normal.textColor = labelInk;
            if (FirstMatchSkills.CanCast(b)) ReadyEdge(r);
            if (note.Length > 0) Outlined(icon, note, b.Face == FirstMatchSkills.Face.Passive ? new Color(.65f, .95f, .55f) : Color.white);
            if (b.Rank == 2) // AI-535: the rank as a number in the corner; a gold "II" read as a pause sign
            {
                var badge = new Rect(r.x + 3f, r.y + 3f, nameH, nameH);
                var gold = new Color(1f, .82f, .3f);
                GUI.color = gold * colour; GUI.DrawTexture(badge, Texture2D.whiteTexture);
                GUI.color = new Color(.1f, .09f, .06f) * colour; GUI.DrawTexture(new Rect(badge.x + 1.5f, badge.y + 1.5f, badge.width - 3f, badge.height - 3f), Texture2D.whiteTexture);
                GUI.color = colour; Outlined(badge, "2", gold);
            }
        }

        void Outlined(Rect r, string text, Color colour)
        {
            var keep = GUI.color; var box = new Rect(r.x - 12f, r.y, r.width + 24f, r.height);
            GUI.color = new Color(0f, 0f, 0f, keep.a);
            for (int k = 0; k < 4; k++) { var s = box; s.position += new Vector2(k < 2 ? k * 2 - 1 : 0, k < 2 ? 0 : k * 2 - 5); GUI.Label(s, text, skillNote); }
            GUI.color = colour; GUI.Label(box, text, skillNote); GUI.color = keep;
        }

        void TapCapturedSkill(int heroId, FirstMatchSkills.Button pressed)
        {
            if (card?.Hero != heroId) return;
            if (pressed.Face == FirstMatchSkills.Face.Locked) { SkillTap(pressed); return; }
            int n = ReadSkills();
            for (int i = 0; i < n; i++)
                if (skillButtons[i].Skill == pressed.Skill) { SkillTap(skillButtons[i]); return; }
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
            MatchUnit hero = null; foreach (var u in state.units) if (FirstMatchSkills.KitHero(state, u)) { hero = u; break; }
            if (hero == null || !FirstMatchSkills.CanSpend(state, hero)) return; // AI-535: only for a point that can be used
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
            var why = FirstMatchSkills.Reason(b);
            if (why.Length > 0)
            {
                Disarm();
                if (b.Face == FirstMatchSkills.Face.Locked) toast.Info(why, now);
                else ShowNotice(why, now + SkillLineSeconds);
                return;
            }
            if (!FirstMatchSkills.CanCast(b)) return;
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
            notice = FirstMatchSkills.Name(skill) + "!";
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
