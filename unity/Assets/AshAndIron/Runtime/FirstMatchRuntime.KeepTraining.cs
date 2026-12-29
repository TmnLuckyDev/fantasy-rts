using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-502: the keep training switch in RECRUIT and its line in a building's panel. The rule is FirstMatchKeepTraining / WorldKeep.
    public sealed partial class FirstMatchRuntime
    {
        static readonly Color KeepGreen = new Color(.608f, .89f, .478f);
        Texture2D keepFill;

        // Never on a hero, never in the practice match, and only where a finished building can train the kind.
        bool KeepSwitchShown(RecruitRow row) => !IsPractice && row.producers.Count > 0 && !FirstMatchRaces.IsHero(row.kind) && MatchView.Supports((int)MatchCommandKind.KeepTraining);

        void ToggleKeep(string kind)
        {
            if (!SelectGate()) return;
            bool on = !FirstMatchKeepTraining.IsOn(state, FirstMatchRaces.PlayerTeam, kind);
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.KeepTraining, null, 0, 0, on ? 1 : 0, kind), (text, reason) =>
            {
                Debug.Log("AI502_KEEP kind=" + kind.Replace(' ', '_') + " on=" + (on ? 1 : 0) + " reason=" + (reason.Length > 0 ? reason : "ok") + " tick=" + state.tick);
                if (text.Length > 0) { Reject(text, 0, 0, false); return; }
                orderSeq++; Save();
            });
        }

        // The picture with a word under it: AUTO when off, a lit green frame and ON when on.
        void DrawKeepSwitch(HudLayout h, Rect r, string kind, bool on, Color rowTone)
        {
            var tone = GUI.color; GUI.color = rowTone; // full strength on a greyed row: it still works there
            if (keepFill == null) keepFill = Solid(new Color(.19f, .36f, .12f, 1f));
            GUI.Box(r, "", buttonStyle);
            if (on) GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), keepFill);
            var style = TileCostStyle(); int size = style.fontSize; var color = style.normal.textColor; var align = style.alignment;
            float word = FirstMatchHud.FontUnits(h.CssScale) * 1.18f;
            DrawQueuePortrait(new Rect(r.x, r.y - 1, r.width, r.height - word + 8), kind);
            style.fontSize = FirstMatchHud.FontUnits(h.CssScale); style.alignment = TextAnchor.MiddleCenter; style.normal.textColor = on ? Color.white : new Color(.831f, .78f, .686f);
            FitLabel(new Rect(r.x + 1, r.yMax - word - 1, r.width - 2, word), on ? "ON" : "AUTO", style);
            style.fontSize = size; style.normal.textColor = color; style.alignment = align;
            GUI.color = tone;
        }

        // The chosen soldiers this finished building trains, or "".
        static List<string> KeptAt(MatchState s, MatchUnit producer)
        {
            var list = new List<string>();
            if (producer.team != FirstMatchRaces.PlayerTeam || producer.hp <= 0 || !(FirstMatchSimulation.IsHeadquarters(producer) || producer.order == "Ready")) return list;
            foreach (int entry in s.keep)
            {
                if (entry / 100 != producer.team) continue;
                var kind = FirstMatchRaces.Trained(s, producer.team, (Role)(entry % 100));
                if (FirstMatchTroops.Trains(s, producer, kind)) list.Add(kind);
            }
            return list;
        }

        // The right column's second row of the building's panel.
        void DrawKeepLine(HudLayout h, MatchUnit unit)
        {
            var kinds = KeptAt(state, unit);
            if (kinds.Count == 0) return;
            var color = statusStyle.normal.textColor; statusStyle.normal.textColor = KeepGreen;
            FitFixed(new Rect(h.SelLine3.x, h.SelLine2.y, h.SelLine3.width, h.SelLine2.height), statusStyle,
                "AUTO: " + string.Join(", ", kinds), "AUTO: " + kinds[0] + " +" + (kinds.Count - 1), kinds.Count == 1 ? "AUTO ON" : "AUTO ON (" + kinds.Count + ")");
            statusStyle.normal.textColor = color;
        }
    }
}
