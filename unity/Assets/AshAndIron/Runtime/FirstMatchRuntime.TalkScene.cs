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

        FirstMatchTalkScenes Scenes => FirstMatchTalkScenes.Shared;
        bool SceneDue => InMission && Scenes.Pending(state);

        bool sceneUp, sceneReturning;
        MatchState sceneMatch;
        float sceneBars, sceneShown, sceneQuietUntil, sceneGlide = 1f, sceneGlideSeconds = 1f;
        int sceneKey = -1, scenePage;
        Vector3 sceneHome, sceneFrom, sceneTo;
        List<string> scenePages; float scenePagesWidth; int scenePagesKey = -1;
        GUIStyle sceneNameStyle, sceneTextStyle, sceneHintStyle, unitNameStyle;
        Texture2D sceneDark, sceneEdge;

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
                    sceneKey = Scenes.Key; sceneShown = 0; scenePage = 0;
                    Debug.Log("AI537_TALK line=" + sceneKey + " speaker=" + Scenes.Current.speaker + " tick=" + state.tick);
                    if (LookAt(Scenes.Current.look) is { } cell) Aim(FramedAt(cell));
                }
            }
            else if (!over && !sceneReturning) { sceneReturning = true; Aim(sceneHome); }
            sceneBars = calm ? (due ? 1f : 0f) : Mathf.MoveTowards(sceneBars, due ? 1f : 0f, dt / BarSeconds);
            sceneGlide = calm ? 1f : Mathf.Clamp01(sceneGlide + dt / sceneGlideSeconds);
            gameCamera.transform.position = Vector3.Lerp(sceneFrom, sceneTo, Mathf.SmoothStep(0f, 1f, sceneGlide));
            ClampCamera();
            // left alone a line goes on by itself, after longer than it takes to read
            if (due && sceneBars >= 1f && scenePages != null && scenePagesKey == sceneKey)
            {
                sceneShown += dt;
                if (sceneShown > 4f + .07f * scenePages[Mathf.Min(scenePage, scenePages.Count - 1)].Length) NextSceneLine();
            }
            if (!due && !over && sceneBars <= 0f && sceneGlide >= 1f && Time.unscaledTime >= sceneQuietUntil) { sceneUp = false; Debug.Log("AI537_TALK over tick=" + state.tick); return false; }
            bool was = paused; paused = true; RenderUnits(); paused = was; // nobody marches on the spot
            presentation?.UpdateTransient();
            MissionPropsFrame();
            lastTouch = Time.unscaledTime; // the browser's mouse copy of the last tap is not a click on the land
            return true;
        }

        void BeginScene()
        {
            SyncWorld();
            sceneUp = true; sceneReturning = false; sceneMatch = state; sceneKey = scenePagesKey = -1;
            sceneBars = FirstMatchComfort.Calm ? 1f : 0f;
            sceneHome = sceneFrom = sceneTo = gameCamera.transform.position; sceneGlide = 1f;
            CloseSheet(); economyOpen = overviewOpen = false; recruitFinger = false; goalsOpen = false;
            if (placing.Active) FinishPlacement(true);
            Disarm(); CancelMouseGestures(); wallDrag.Reset(); touch?.Cancel(); ClearCardTouches(); holdHintTouches.Clear();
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
            var at = gameCamera.transform.position; var keep = at;
            var h = Hud();
            float bottom = SceneBottomHeight(h) * h.Scale, top = SceneTopHeight(h) * h.Scale;
            float up = bottom + (Screen.height - top - bottom) * SceneBand - Screen.height * .5f;
            float ground = up * (2f * gameCamera.orthographicSize / Screen.height) / Mathf.Sin(gameCamera.transform.eulerAngles.x * Mathf.Deg2Rad);
            gameCamera.transform.position = new Vector3(cell.x, at.y, cell.y - CameraGroundForward - ground);
            ClampCamera();
            var found = gameCamera.transform.position; gameCamera.transform.position = keep;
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
            if (scenePages != null && scenePage + 1 < scenePages.Count) { scenePage++; sceneShown = 0; return; }
            Scenes.Advance(Time.unscaledTime); sceneShown = 0;
            if (!Scenes.Pending(state)) sceneQuietUntil = Time.unscaledTime + SceneQuiet;
        }

        float SceneTopHeight(HudLayout h) => h.InsetT + 60f * h.UnitsPerCss;
        float SceneFace(HudLayout h) => (h.Width < 340f * h.UnitsPerCss ? 64f : 76f) * h.UnitsPerCss;
        float SceneBottomHeight(HudLayout h) => h.InsetB + SceneFace(h) + 44f * h.UnitsPerCss;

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
            float u = h.UnitsPerCss, b = sceneBars, topH = SceneTopHeight(h), bottomH = SceneBottomHeight(h);
            var top = new Rect(0, topH * (b - 1f), h.Width, topH);
            var bottom = new Rect(0, h.Height - bottomH * b, h.Width, bottomH);
            GUI.DrawTexture(top, sceneDark); GUI.DrawTexture(bottom, sceneDark);
            GUI.DrawTexture(new Rect(0, top.yMax - 2 * u, h.Width, 2 * u), sceneEdge); GUI.DrawTexture(new Rect(0, bottom.y, h.Width, 2 * u), sceneEdge);
            if (!SceneDue) return true;

            float left = h.InsetL + 8 * u, right = h.Width - h.InsetR - 8 * u, button = 48f * u;
            float barTop = top.y + h.InsetT + 6 * u;
            // the two buttons come first: the press they take does not also go on to the next line
            if (state.outcome.Length == 0 && GUI.Button(new Rect(left, barTop, 84 * u, button), Cased("MENU"), p2Style)) { menuOpen = true; MenuPauseUpkeep(); return true; }
            if (GUI.Button(new Rect(right - 96 * u, barTop, 96 * u, button), Cased("SKIP"), p2Style)) { Scenes.Skip(Time.unscaledTime); sceneQuietUntil = Time.unscaledTime + SceneQuiet; return true; }

            var said = Scenes.Current;
            float face = SceneFace(h), inner = Mathf.Min(right - left, 560 * u), x = left + (right - left - inner) * .5f;
            float textX = x + face + 10 * u, textW = x + inner - textX, two = sceneTextStyle.CalcHeight(new GUIContent("Ag\nAg"), textW) + 1;
            if (scenePagesKey != sceneKey || scenePagesWidth != textW)
            {
                scenePagesKey = sceneKey; scenePagesWidth = textW;
                scenePages = FirstMatchCampaignHud.Pages(said.text, t => sceneTextStyle.CalcHeight(new GUIContent(t), textW) <= two);
                scenePage = Mathf.Min(scenePage, scenePages.Count - 1);
            }
            var picture = new Rect(x, bottom.y + 14 * u, face, face);
            DrawSpeaker(picture, said.speaker);
            var look = FirstMatchPortraits.Of(said.speaker);
            float line = sceneNameStyle.fontSize * 1.3f;
            var name = sceneNameStyle.normal.textColor;
            sceneNameStyle.normal.textColor = look == null ? new Color(.98f, .86f, .5f) : Color.Lerp(look.Frame, Color.white, .5f);
            GUI.Label(new Rect(textX, picture.y - 2 * u, textW, line), said.speaker, sceneNameStyle);
            sceneNameStyle.normal.textColor = name;
            GUI.Label(new Rect(textX, picture.y + line + 2 * u, textW, Mathf.Max(two, picture.yMax - picture.y - line)), scenePages[scenePage], sceneTextStyle);
            GUI.Label(new Rect(textX, picture.yMax, textW, 22 * u), "TAP  >", sceneHintStyle);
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
            if (picture != null) GUI.DrawTexture(inside, picture, ScaleMode.ScaleToFit, true);
            else if (unit == null) GUI.Label(inside, speaker.Length > 0 ? speaker.Substring(0, 1) : "", missionGoalStyle);
        }

        // ---- named people ----
        void DrawUnitNames(HudLayout h)
        {
            if (gameCamera == null || Event.current.type != EventType.Repaint) return;
            unitNameStyle ??= new GUIStyle(missionGoalStyle) { wordWrap = false };
            unitNameStyle.fontSize = Mathf.CeilToInt(missionGoalStyle.fontSize * .86f);
            var land = sceneUp ? new Rect(0, SceneBottomHeight(h) * h.Scale, Screen.width, Screen.height - (SceneBottomHeight(h) + SceneTopHeight(h)) * h.Scale) : LandPixels();
            float head = 1.15f * Screen.height / (2f * gameCamera.orthographicSize), u = h.UnitsPerCss;
            foreach (var e in state.mission.tagged)
            {
                if (string.IsNullOrEmpty(e.name)) continue;
                var unit = state.units.Find(v => v.id == e.id && v.hp > 0);
                if (unit == null || unit.team != FirstMatchRaces.PlayerTeam && !FirstMatchSimulation.TeamSees(state, FirstMatchRaces.PlayerTeam, unit)) continue;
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
