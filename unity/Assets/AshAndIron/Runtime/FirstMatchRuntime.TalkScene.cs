using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-537: a mission's talk scene on screen (the match stands still, the camera glides to what is spoken of, two dark bars,
    // portrait and words, SKIP), the names over named people, their portrait, and the props of finds.
    public sealed partial class FirstMatchRuntime
    {
        const float BarSeconds = .35f, SceneQuiet = .3f, SceneTapAfter = .25f, SceneBand = .5f;
        const float ZoomSeconds = .8f, SceneZoom = .72f; // a talk stands closer to the people than the match does

        FirstMatchTalkScenes Scenes => FirstMatchTalkScenes.Shared;
        bool SceneDue => InMission && Scenes.Pending(state);

        bool sceneUp, sceneReturning, sceneKeepsCamera;
        MatchState sceneMatch;
        float sceneHomeSize, sceneClose, sceneBars, sceneShown, sceneQuietUntil, sceneGlide = 1f, sceneGlideSeconds = 1f;
        int sceneKey = -1;
        string sceneLook; // what was last looked at: a line without a look keeps it
        Vector3 sceneHome, sceneFrom, sceneTo;
        List<string> scenePages; float scenePagesWidth, scenePagesHeight;
        int scenePagesKey = -1, scenePagesOffset, scenePagesFont;
        GUIStyle sceneNameStyle, sceneTextStyle, sceneHintStyle, unitNameStyle;
        Texture2D sceneDark, sceneEdge, sceneArrow;

        // Called by Update before anything moves. True: the match stands still and takes no order; no tick and no time is lost.
        bool SceneUpdate()
        {
            if (!InMission || session != null) { sceneUp = false; return false; }
            bool due = Scenes.Pending(state);
            if (sceneUp && !ReferenceEquals(sceneMatch, state)) sceneUp = false;
            if (!sceneUp) { if (!due) return false; BeginScene(); }
            float dt = menuOpen ? 0f : Mathf.Min(Time.unscaledDeltaTime, .1f);
            bool calm = FirstMatchComfort.Calm, over = state.outcome.Length > 0;
            if (due)
            {
                sceneReturning = false;
                if (sceneKey != Scenes.Key)
                {
                    sceneKey = Scenes.Key; sceneShown = 0;
                    sceneLook = Scenes.CurrentLook ?? sceneLook;
                    Debug.Log("AI537_TALK line=" + sceneKey + " speaker=" + Scenes.Current.speaker + " tick=" + state.tick);
                    if (LookAt(sceneLook) is { } cell) Aim(FramedAt(cell));
                    if (Scenes.Current.lightProp is { } prop && FirstMatchMissions.Of(state).Area(prop)?.prop == "bell")
                        sound?.Play(SoundCue.Built);
                }
            }
            else if (!over && sceneKeepsCamera && sceneGlide >= 1f && sceneBars <= 0f && Time.unscaledTime >= sceneQuietUntil)
            {
                sceneUp = false;
                return false;
            }
            else if (!over && !sceneKeepsCamera && !sceneReturning) { sceneReturning = true; Aim(sceneHome); }
            sceneBars = calm ? (due ? 1f : 0f) : Mathf.MoveTowards(sceneBars, due ? 1f : 0f, dt / BarSeconds);
            sceneGlide = calm ? 1f : Mathf.Clamp01(sceneGlide + dt / sceneGlideSeconds);
            sceneClose = calm ? (due || sceneKeepsCamera ? 1f : 0f) : Mathf.MoveTowards(sceneClose, due || over || sceneKeepsCamera ? 1f : 0f, dt / ZoomSeconds);
            gameCamera.orthographicSize = SceneSize(Mathf.SmoothStep(0f, 1f, sceneClose));
            gameCamera.transform.position = Vector3.Lerp(sceneFrom, sceneTo, Mathf.SmoothStep(0f, 1f, sceneGlide));
            ClampCamera();
            // left alone a line goes on by itself, after longer than it takes to read
            if (due && sceneBars >= 1f && scenePages != null && scenePages.Count > 0 &&
                scenePagesKey == sceneKey && scenePagesOffset == state.mission.sceneOffset)
            {
                sceneShown += dt;
                if (sceneShown > 4f + .07f * scenePages[0].Length) NextSceneLine();
            }
            if (!due && !over && sceneBars <= 0f && sceneClose <= 0f && sceneGlide >= 1f && Time.unscaledTime >= sceneQuietUntil) { sceneUp = false; gameCamera.orthographicSize = sceneHomeSize; Debug.Log("AI537_TALK over tick=" + state.tick); return false; }
            bool was = paused; paused = true; RenderUnits(); paused = was; // nobody marches on the spot
            presentation?.UpdateTransient();
            MissionPropsFrame();
            lastTouch = Time.unscaledTime; // the browser's mouse copy of the last tap is not a click on the land
            return true;
        }

        void BeginScene()
        {
            SyncWorld();
            sceneUp = true; sceneReturning = false; sceneMatch = state; sceneKey = scenePagesKey = -1; sceneLook = null;
            sceneKeepsCamera = Scenes.KeepsCamera;
            sceneBars = FirstMatchComfort.Calm ? 1f : 0f;
            sceneHome = sceneFrom = sceneTo = gameCamera.transform.position; sceneGlide = 1f;
            sceneHomeSize = gameCamera.orthographicSize; sceneClose = 0f;
            CloseSheet(); economyOpen = overviewOpen = false; recruitFinger = false; goalsOpen = false;
            if (placing.Active) FinishPlacement(true);
            Disarm(); CancelMouseGestures(); wallDrag.Reset(); touch?.Cancel(); ClearCardTouches(); holdHintTouches.Clear();
        }

        float SceneSize(float close) => sceneHomeSize * Mathf.Lerp(1f, SceneZoom, close);

        // A scene looks at it: the mission chose to show it and has revealed the land, so those standing there are drawn.
        // Presentation only; nobody is seen for the rules.
        bool SceneShows(MatchUnit u)
        {
            if (!sceneUp || sceneMatch != state || !Scenes.Pending(state)) return false;
            var look = sceneLook;
            if (string.IsNullOrEmpty(look) || FirstMatchTerrain.Fog(state, u.x, u.y) == 0) return false;
            var area = FirstMatchMissions.Of(state).Area(look);
            if (area != null) return area.Contains(u.x, u.y);
            return state.mission.tagged.Exists(e => e.tag == look && e.id == u.id);
        }

        // The one on the land who is speaking: the named person, or the hero the name stands for. Null for a voice from elsewhere.
        MatchUnit SpeakerUnit(string speaker)
        {
            foreach (var e in state.mission.tagged)
                if (e.name == speaker && state.units.Find(v => v.id == e.id && v.hp > 0) is { } person) return person;
            var look = FirstMatchPortraits.Of(speaker);
            if (look == null || look.Role != Role.Vanguard && look.Role != Role.Pathfinder) return null;
            var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, look.Team), look.Role);
            return state.units.Find(v => v.team == look.Team && v.kind == kind && v.hp > 0);
        }

        void DrawSpeakerMark(HudLayout h, string speaker, Rect land)
        {
            var unit = SpeakerUnit(speaker);
            if (unit == null || unit.team != FirstMatchRaces.PlayerTeam && !SceneShows(unit) && !FirstMatchSimulation.TeamSees(state, FirstMatchRaces.PlayerTeam, unit)) return;
            var at = ScreenPoint(unit) + new Vector2(0, 1.15f * Screen.height / (2f * gameCamera.orthographicSize));
            if (!land.Contains(at)) return;
            float u = h.UnitsPerCss, size = 20f * u, bob = FirstMatchComfort.Calm ? 0f : 3f * u * Mathf.Sin(Time.unscaledTime * 4f);
            if (sceneArrow == null) sceneArrow = ArrowDown();
            GUI.DrawTexture(new Rect(at.x / h.Scale - size * .5f, (Screen.height - at.y) / h.Scale - 24f * u - size + bob, size, size), sceneArrow);
        }

        static Texture2D ArrowDown()
        {
            const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) // texture rows run upward: the tip is row 0
            for (int x = 0; x < n; x++)
            {
                float half = (y + .5f) * .5f, off = Mathf.Abs(x + .5f - n / 2f);
                bool inside = off <= half, rim = inside && (off > half - 3f || y > n - 4);
                t.SetPixel(x, y, !inside ? Color.clear : rim ? new Color(.22f, .14f, .03f) : new Color(1f, .83f, .3f));
            }
            t.Apply(); return t;
        }

        void Aim(Vector3 to)
        {
            sceneFrom = gameCamera.transform.position; sceneTo = to;
            float far = Vector2.Distance(new Vector2(sceneFrom.x, sceneFrom.z), new Vector2(to.x, to.z));
            sceneGlide = far < .1f ? 1f : 0f;
            sceneGlideSeconds = Mathf.Clamp(.5f + far * .035f, .6f, 1.7f);
        }

        // Where the camera must stand for this spot of the map to sit in the middle of the picture between the bars.
        Vector3 FramedAt(Vector2 cell)
        {
            var at = gameCamera.transform.position; var keep = at; float size = gameCamera.orthographicSize;
            gameCamera.orthographicSize = SceneSize(1f); // where it will stand once it is close
            var h = Hud();
            float bottom = SceneBottomHeight(h) * h.Scale, top = SceneTopHeight(h) * h.Scale;
            float up = bottom + (Screen.height - top - bottom) * SceneBand - Screen.height * .5f;
            float ground = up * (2f * gameCamera.orthographicSize / Screen.height) / Mathf.Sin(gameCamera.transform.eulerAngles.x * Mathf.Deg2Rad);
            gameCamera.transform.position = new Vector3(cell.x, at.y, cell.y - CameraGroundForward - ground);
            ClampCamera();
            var found = gameCamera.transform.position; gameCamera.transform.position = keep; gameCamera.orthographicSize = size;
            return found;
        }

        // A unit by tag, "hero", or an area of the mission; null when there is nothing to look at.
        Vector2? LookAt(string look)
        {
            if (string.IsNullOrEmpty(look)) return null;
            if (look == MissionScript.Hero)
                return state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) is { } hero ? new Vector2(hero.x, hero.y) : (Vector2?)null;
            foreach (var e in state.mission.tagged)
                if (e.tag == look)
                {
                    var u = state.units.Find(v => v.id == e.id && v.hp > 0) ?? state.buildings.Find(v => v.id == e.id && v.hp > 0);
                    if (u != null) return new Vector2(u.x, u.y);
                }
            var area = FirstMatchMissions.Of(state).Area(look);
            return area == null ? (Vector2?)null : new Vector2(area.CentreX, area.CentreY);
        }

        void NextSceneLine()
        {
            if (scenePages != null && scenePages.Count > 1)
            {
                state.mission.sceneOffset = FirstMatchCampaignHud.AfterPage(Scenes.Current.text, state.mission.sceneOffset, scenePages[0]);
                sceneShown = 0; Save(); return;
            }
            Scenes.Advance(Time.unscaledTime); sceneShown = 0;
            Save();
            if (!Scenes.Pending(state)) sceneQuietUntil = Time.unscaledTime + SceneQuiet;
        }

        float SceneTopHeight(HudLayout h) => FirstMatchDialogueLayout.SceneTop(h);
        DialogueLayout SceneLayout(HudLayout h)
        {
            int font = Mathf.CeilToInt(FirstMatchHud.FontUnits(h.CssScale) * 1.08f);
            float two = sceneTextStyle == null ? font * 2.5f : sceneTextStyle.CalcHeight(new GUIContent("Ag\nAg"), 100 * h.UnitsPerCss) + 1;
            return FirstMatchDialogueLayout.Scene(h, font * 1.3f, two);
        }
        float SceneBottomHeight(HudLayout h) => SceneLayout(h).Panel.height;

        void SceneStyles(HudLayout h)
        {
            MissionStyles(h);
            if (sceneNameStyle == null)
            {
                sceneNameStyle = new GUIStyle(talkNameStyle) { alignment = TextAnchor.LowerLeft };
                sceneTextStyle = new GUIStyle(talkStyle);
                sceneHintStyle = new GUIStyle(talkMoreStyle) { alignment = TextAnchor.LowerRight, normal = { textColor = new Color(.66f, .64f, .58f) } };
                sceneDark = Solid(new Color(.028f, .03f, .038f, .95f));
                sceneEdge = Solid(new Color(.55f, .43f, .2f, 1f));
            }
            int font = Mathf.CeilToInt(talkStyle.fontSize * 1.08f);
            sceneNameStyle.fontSize = sceneTextStyle.fontSize = font;
            sceneHintStyle.fontSize = Mathf.CeilToInt(talkStyle.fontSize * .86f);
        }

        // Called by the HUD instead of everything else while a talk is up.
        bool DrawScene(HudLayout h)
        {
            if (!sceneUp || !InMission || sceneMatch != state || menuOpen) return false;
            SceneStyles(h);
            DrawUnitNames(h);
            if (SceneDue) DrawSpeakerMark(h, Scenes.Current.speaker, SceneLand(h));
            var layout = SceneLayout(h);
            float u = h.UnitsPerCss, b = sceneBars, topH = SceneTopHeight(h), bottomH = layout.Panel.height;
            var top = new Rect(0, topH * (b - 1f), h.Width, topH);
            var bottom = new Rect(0, h.Height - bottomH * b, h.Width, bottomH);
            GUI.DrawTexture(top, sceneDark); GUI.DrawTexture(bottom, sceneDark);
            GUI.DrawTexture(new Rect(0, top.yMax - 2 * u, h.Width, 2 * u), sceneEdge); GUI.DrawTexture(new Rect(0, bottom.y, h.Width, 2 * u), sceneEdge);
            if (!SceneDue) return true;

            layout.Menu.y += top.y; layout.Skip.y += top.y;
            float slide = bottom.y - layout.Panel.y;
            layout.Picture.y += slide; layout.Name.y += slide; layout.Text.y += slide; layout.Hint.y += slide;
            // the two buttons come first: the press they take does not also go on to the next line
            if (state.outcome.Length == 0 && GUI.Button(layout.Menu, Cased("MENU"), p2Style)) { menuOpen = true; MenuPauseUpkeep(); return true; }
            if (GUI.Button(layout.Skip, Cased("SKIP"), p2Style)) { Scenes.Skip(Time.unscaledTime); Save(); sceneQuietUntil = Time.unscaledTime + SceneQuiet; return true; }

            var said = Scenes.Current;
            float textW = layout.Text.width, two = layout.Text.height;
            if (scenePagesKey != sceneKey || scenePagesOffset != state.mission.sceneOffset || scenePagesWidth != textW ||
                scenePagesHeight != two || scenePagesFont != sceneTextStyle.fontSize)
            {
                scenePagesKey = sceneKey; scenePagesOffset = state.mission.sceneOffset; scenePagesWidth = textW;
                scenePagesHeight = two; scenePagesFont = sceneTextStyle.fontSize; sceneShown = 0;
                var unread = FirstMatchCampaignHud.UnreadText(said.text, scenePagesOffset);
                scenePages = FirstMatchCampaignHud.Pages(unread, t => sceneTextStyle.CalcHeight(new GUIContent(t), Snug(textW)) <= two);
            }
            DrawSpeaker(layout.Picture, said.speaker);
            var look = FirstMatchPortraits.Of(said.speaker);
            var name = sceneNameStyle.normal.textColor;
            sceneNameStyle.normal.textColor = look == null ? new Color(.98f, .86f, .5f) : Color.Lerp(look.Frame, Color.white, .5f);
            GUI.Label(layout.Name, said.speaker, sceneNameStyle);
            sceneNameStyle.normal.textColor = name;
            if (scenePages.Count > 0) GUI.Label(layout.Text, scenePages[0], sceneTextStyle);
            GUI.Label(layout.Hint, "TAP  >", sceneHintStyle);
            // a tap anywhere else goes on
            if (GUI.Button(new Rect(0, 0, h.Width, h.Height), GUIContent.none, GUIStyle.none) && sceneShown >= SceneTapAfter && b >= 1f) NextSceneLine();
            return true;
        }

        // A speaker's picture in the frame of their own colour; a painted portrait when there is one.
        void DrawSpeaker(Rect rect, string speaker)
        {
            var look = FirstMatchPortraits.Of(speaker);
            var painted = FirstMatchPortraits.Painted(look?.Key);
            float edge = Mathf.Max(2f, rect.width * .045f);
            if (look != null)
            {
                var old = GUI.color; GUI.color = look.Frame;
                GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
            }
            else GUI.DrawTexture(rect, sceneEdge != null ? sceneEdge : missionShade);
            var inside = new Rect(rect.x + edge, rect.y + edge, rect.width - 2 * edge, rect.height - 2 * edge);
            if (painted != null) { GUI.DrawTexture(inside, painted, ScaleMode.ScaleAndCrop); return; }
            var unit = FirstMatchPortraits.Face(state, speaker);
            var picture = unit == null || Event.current.type != EventType.Repaint ? null : presentation?.Portrait(unit);
            GUI.DrawTexture(inside, missionShade);
            if (picture != null)
            {
                // head and shoulders: the unit's picture is drawn larger than the frame and cut by it
                float wide = inside.width * 1.35f;
                GUI.BeginGroup(inside);
                GUI.DrawTexture(new Rect((inside.width - wide) * .5f, 0f, wide, wide), picture, ScaleMode.ScaleToFit, true);
                GUI.EndGroup();
            }
            else if (unit == null) GUI.Label(inside, speaker.Length > 0 ? speaker.Substring(0, 1) : "", missionGoalStyle);
        }

        // Screen pixels between the two bars.
        Rect SceneLand(HudLayout h) => new Rect(0, SceneBottomHeight(h) * h.Scale, Screen.width, Screen.height - (SceneBottomHeight(h) + SceneTopHeight(h)) * h.Scale);

        // ---- named people ----
        void DrawUnitNames(HudLayout h)
        {
            if (gameCamera == null || Event.current.type != EventType.Repaint) return;
            unitNameStyle ??= new GUIStyle(missionGoalStyle) { wordWrap = false };
            unitNameStyle.fontSize = Mathf.CeilToInt(missionGoalStyle.fontSize * .86f);
            var land = sceneUp ? SceneLand(h) : LandPixels();
            float head = 1.15f * Screen.height / (2f * gameCamera.orthographicSize), u = h.UnitsPerCss;
            foreach (var e in state.mission.tagged)
            {
                if (string.IsNullOrEmpty(e.name)) continue;
                var unit = state.units.Find(v => v.id == e.id && v.hp > 0);
                if (unit == null || unit.team != FirstMatchRaces.PlayerTeam && !SceneShows(unit) && !FirstMatchSimulation.TeamSees(state, FirstMatchRaces.PlayerTeam, unit)) continue;
                var at = ScreenPoint(unit) + new Vector2(0, head);
                if (!land.Contains(at)) continue;
                var words = new GUIContent(e.name);
                float width = unitNameStyle.CalcSize(words).x + 8 * u, high = unitNameStyle.fontSize + 6 * u;
                var r = new Rect(at.x / h.Scale - width * .5f, (Screen.height - at.y) / h.Scale - high, width, high);
                if (!sceneUp && (goalRect.width > 0 && r.Overlaps(goalRect) || talkRect.width > 0 && r.Overlaps(talkRect) || BigMinimapShown(h) && r.Overlaps(h.MiniBig))) continue;
                GUI.DrawTexture(r, missionShade);
                var colour = unitNameStyle.normal.textColor;
                unitNameStyle.normal.textColor = unit.team == FirstMatchRaces.PlayerTeam ? new Color(.95f, .93f, .84f) : new Color(1f, .62f, .5f);
                GUI.Label(r, words, unitNameStyle);
                unitNameStyle.normal.textColor = colour;
            }
        }

        // The selection panel's first line for a named person, else null.
        string PersonName(MatchUnit unit)
        {
            var name = FirstMatchMissions.Person(state, unit.id)?.name;
            return string.IsNullOrEmpty(name) ? null : Cased(name.ToUpperInvariant());
        }

        // A named person's own picture in the selection panel. False: the usual portrait.
        bool DrawPersonPortrait(Rect rect, MatchUnit unit)
        {
            var person = FirstMatchMissions.Person(state, unit.id);
            if (person == null) return false;
            var painted = FirstMatchPortraits.Painted(FirstMatchPortraits.Of(person.portrait ?? person.name)?.Key);
            if (painted == null) return false;
            GUI.DrawTexture(rect, painted, ScaleMode.ScaleAndCrop);
            return true;
        }
    }
}
