using System;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum InviteKind { None = 0, Good = 1, Bad = 2 }

    // AI-509: the invite link <page>#room=ABCDE. The code is in the fragment, so it is never sent to the web server.
    // The fragment is untrusted: only exactly a room code is taken from it, and nothing else of it is shown or used.
    public static class InviteLink
    {
        const string Tag = "room=";
        public static InviteKind Parse(string url, out string code)
        {
            code = "";
            int hash = url == null ? -1 : url.IndexOf('#');
            if (hash < 0 || string.CompareOrdinal(url, hash + 1, Tag, 0, Tag.Length) != 0) return InviteKind.None;
            var rest = url.Substring(hash + 1 + Tag.Length);
            if (!RoomCodes.Valid(rest)) return InviteKind.Bad;
            code = rest; return InviteKind.Good;
        }

        // This page without its query and fragment (both are this player's own), plus the code. "" = not a web page a friend could open.
        public static string Build(string page, string code)
        {
            if (page == null || !(page.StartsWith("https://", StringComparison.Ordinal) || page.StartsWith("http://", StringComparison.Ordinal)) || !RoomCodes.Valid(code)) return "";
            int cut = page.IndexOfAny(new[] { '?', '#' });
            return (cut < 0 ? page : page.Substring(0, cut)) + "#" + Tag + code;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int AshCanShare();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AshShareLink(string text, string url);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int AshShareState();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AshClearInvite();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern string AshReadInvite();
        public static bool CanShare => AshCanShare() == 1;
        public static void Share(string text, string url) => AshShareLink(text, url);
        public static int ShareState() => AshShareState();
        public static void ClearAddress() => AshClearInvite();
        public static string ReadAddress() => AshReadInvite();
#else
        public static int Cleared; // the fixture counts
        public static bool CanShare => false;
        public static void Share(string text, string url) => GUIUtility.systemCopyBuffer = url;
        public static int ShareState() => 0;
        public static void ClearAddress() => Cleared++;
        public static string ReadAddress() => null;
#endif
    }

    // AI-509: the friend's side. The link opens the join page filled in; only a tap on JOIN joins.
    public sealed partial class FirstMatchFlow
    {
        InviteKind invite;
        string inviteCode = "";
        bool fromLink; // the online page on screen (or the room joined from it) was opened by a link
        float shareNoteUntil; string shareNote = "";

        public bool LinkPage => fromLink && onlineStep == OnlineStep.Join && joinCode.Length == RoomCodes.Length;

        public void OfferInvite(string url) => invite = InviteLink.Parse(url, out inviteCode);

        void PollInviteAddress()
        {
            string fragment = InviteLink.ReadAddress();
            if (fragment != null) OfferInvite(fragment);
        }

        // Called from the menu's draw. Keep the latest invite pending while a match, room or rejoin has the seat.
        public bool TakeInvite()
        {
            if (invite == InviteKind.None || !SetupVisible || ConfirmVisible || Launching || room != null ||
                PendingRoom != null || OnlineMatch || getState()?.outcome == "" || RejoinShown) return false;
            bool good = invite == InviteKind.Good;
            invite = InviteKind.None; OnlineVisible = true; onlineStep = OnlineStep.Join; fromLink = true;
            SettingsVisible = HowVisible = false; Pick = PickKind.None; ToastText = "";
            joinCode = good ? inviteCode : "";
            onlineNote = good ? "" : "That link has no room code. Type the code.";
            if (!good) InviteLink.ClearAddress();
            Debug.Log("AI509_INVITE link=" + (good ? "good" : "bad"));
            return true;
        }

        void CloseLinkPage()
        {
            LeaveRoom(); DropInvite(); OnlineVisible = false; onlineStep = OnlineStep.Menu; joinCode = "";
            Debug.Log("AI509_INVITE action=menu");
        }

        void DropInvite() { invite = InviteKind.None; fromLink = false; InviteLink.ClearAddress(); }

        void DrawLinkPage(OnlineLayout l, float now)
        {
            GUI.Label(l.Title, FirstMatchOnlineScreen.LinkTitle, lobbyHeader);
            Frame(l.Code, brassTex, insetFill); codeStyle.fontSize = Mathf.RoundToInt(Mathf.Min(l.Code.height * .55f, 44)); GUI.Label(l.Code, FirstMatchOnlineScreen.Spaced(joinCode, RoomCodes.Length), codeStyle);
            GUI.Label(l.Info, FirstMatchOnlineScreen.LinkText, info2);
            var e = Event.current;
            if (Btn(l.Go, "JOIN", lobbyPrimary, true) || (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))) JoinRoom(now);
            else if (Btn(l.Cancel, "MAIN MENU", lobbySecondary) && Accept(now)) CloseLinkPage();
            if (onlineNote.Length > 0) GUI.Label(new Rect(l.Panel.x + 16, l.Panel.yMax - 2, l.Panel.width - 32, 40), onlineNote, errorStyle);
        }

        // The host's button beside the code, in place of COPY. A browser allows sharing and copying only shortly after a tap; Unity's click is a frame later.
        void DrawShare(Rect r, string link, string code, bool waiting)
        {
            int state = InviteLink.ShareState();
            if (state != 0) { shareNote = state == 1 ? "LINK COPIED" : "NOT COPIED"; shareNoteUntil = Time.unscaledTime + 2f; }
            var text = shareNoteUntil > Time.unscaledTime ? shareNote : InviteLink.CanShare ? "SHARE LINK" : "COPY LINK";
            var style = waiting ? lobbyPrimary : lobbySecondary; // while the host waits this is the thing to do
            int was = style.fontSize; bool wrap = style.wordWrap; style.wordWrap = true;
            int fit = ShrinkToHeight(r, text.Replace(' ', '\n'), style);
            if (Btn(r, text.Replace(' ', '\n'), style, waiting)) { InviteLink.Share("Play Ash & Iron with me. Room " + code + ".", link); Debug.Log("AI509_INVITE action=share"); }
            style.fontSize = was; style.wordWrap = wrap;
        }
    }
}
