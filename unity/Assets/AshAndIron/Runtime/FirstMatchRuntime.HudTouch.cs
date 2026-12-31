using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#endif

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        readonly Queue<CardTouch> cardTouches = new Queue<CardTouch>();
        CardTouch cardPress;
        Vector2 cardPressPoint;

        readonly struct CardTouch
        {
            public readonly string Id;
            readonly string cardState;
            readonly int producer, site;
            public readonly bool ArmyShortcut;
            public CardTouch(string id, CommandCard card, bool armyShortcut = false)
            {
                Id = id;
                ArmyShortcut = armyShortcut;
                cardState = card.State;
                producer = card.Producer;
                site = card.Site;
            }
            public bool Matches(CommandCard card) =>
                Id != null && card != null && card.State == cardState && card.Producer == producer && card.Site == site && (ArmyShortcut || card.Has(Id));
        }

        bool IsCardButton(string id) =>
            id.Length > 0 && id != FirstMatchCommandCard.Building &&
            (id != FirstMatchCommandCard.Upgrade ||
                (!hallUpgradePending && !FirstMatchProgression.HallUpgrade(state, 0).Upgrading));

        CardTouch CardTouchAt(Vector2 point)
        {
            if (state == null || card == null || (flow != null && flow.Blocking)) return default;
            var h = Hud();
            if (ArmyShortcutHit(h, point)) return new CardTouch(FirstMatchCommandCard.Army, card, armyShortcut: true);
            if (!h.ToPixels(h.UpperRow).Contains(point) && !h.ToPixels(h.LowerRow).Contains(point) && !(placing.Active && h.ToPixels(h.Stop).Contains(point))) return default;
            if (sheet != SheetKind.None)
            {
                var layout = FirstMatchSheet.Compute(h, sheet);
                if (layout.CoversCommands || h.ToPixels(layout.Panel).Contains(point)) return default;
            }
            if (menuOpen && h.ToPixels(MenuArea()).Contains(point)) return default; // the MENU sheet sits over the card
            var slots = FirstMatchCommandCard.Rects(h, card);
            for (int i = 0; i < slots.Length; i++)
                if (IsCardButton(card.Slots[i]) && !CardSlotHidden(card.Slots[i]) && h.ToPixels(slots[i]).Contains(point))
                    return new CardTouch(card.Slots[i], card);
            return default;
        }

        bool BeginCardTouch(Vector2 point)
        {
            if (flow != null && flow.Blocking) return false; // AI-441: the menu and the result page own every contact
            if (BeginEconomyPress(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; }
            if (RecruitDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-125: the recruit sheet owns its contacts
            if (GroupDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-434: a group button, tap or hold
            if (ArmyTileDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-306: a portrait of a mixed selection
            cardPress = CardTouchAt(point);
            if (cardPress.Id != null) sound?.Play(SoundCue.UiTap); // AI-054: a card touch never reaches OnGUI
            if (cardPress.Id == null) return false;
            cardPressPoint = point;
            desktopInput = false;
            lastTouch = Time.unscaledTime;
            return true;
        }

        void MoveCardTouch(Vector2 point)
        {
            MoveEconomyPress(point);
            if (economyOwned) return;
            if (recruitFinger) { RecruitMove(point); return; }
            if (groupPress > 0) { GroupMove(point); return; }
            if (tilePress) { ArmyTileMove(point); return; }
            float slop = FirstMatchGesture.TouchSlopFromDpi(Screen.dpi);
            if ((point - cardPressPoint).sqrMagnitude > slop * slop) cardPress = default;
        }

        void EndCardTouch(Vector2 point)
        {
            if (EndEconomyPress(point)) { lastTouch = Time.unscaledTime; return; }
            if (recruitFinger) { lastTouch = Time.unscaledTime; RecruitUp(point); return; }
            if (groupPress > 0) { lastTouch = Time.unscaledTime; GroupUp(point); return; }
            if (tilePress) { lastTouch = Time.unscaledTime; ArmyTileUp(point); return; }
            MoveCardTouch(point);
            var release = cardPress.Id == null ? default : CardTouchAt(point);
            if (cardPress.Id != null && cardPress.Id == release.Id && cardPress.ArmyShortcut == release.ArmyShortcut && cardPress.Matches(card))
                cardTouches.Enqueue(cardPress);
            cardPress = default;
        }

        void DrainCardTouches()
        {
            while (cardTouches.Count > 0)
            {
                var tap = cardTouches.Dequeue();
                if (state != null && (flow == null || !flow.Blocking) && tap.Matches(card) && IsCardButton(tap.Id) &&
                    (!tap.ArmyShortcut || ArmyShortcutCount() > 0))
                    CardTap(tap.Id);
            }
        }

        void ClearCardTouches()
        {
            CancelEconomyPress();
            economyNativeTouch = false;
            cardTouches.Clear();
            groupPress = groupTap = groupAdd = 0;
            tilePress = tileTapped = false;
            cardPress = default;
        }

        void StartWebCardTouch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            webCardTouchOwner = this;
            AshAndIronBindCardTouch(ReceiveWebCardTouch);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // The browser supplies each physical press/release, including multiple pairs between two Unity frames.
        static FirstMatchRuntime webCardTouchOwner;
        delegate int BrowserCardTouch(int phase, float x, float y);
        [DllImport("__Internal")] static extern void AshAndIronBindCardTouch(BrowserCardTouch callback);
        [DllImport("__Internal")] static extern void AshAndIronUnbindCardTouch();

        [MonoPInvokeCallback(typeof(BrowserCardTouch))]
        static int ReceiveWebCardTouch(int phase, float x, float y)
        {
            var runtime = webCardTouchOwner;
            if (runtime == null) return 0;
            var point = new Vector2(x * Screen.width, (1 - y) * Screen.height);
            switch (phase)
            {
                case 0: return runtime.BeginCardTouch(point) ? 1 : 0;
                case 1: runtime.MoveCardTouch(point); break;
                case 2: runtime.EndCardTouch(point); break;
                case 3: runtime.cardPress = default; runtime.recruitFinger = false; runtime.groupPress = 0; runtime.tilePress = false; runtime.CancelEconomyPress(); break;
            }
            return 0;
        }

        void OnDestroy()
        {
            if (webCardTouchOwner != this) return;
            AshAndIronUnbindCardTouch();
            webCardTouchOwner = null;
        }
#endif
    }
}
