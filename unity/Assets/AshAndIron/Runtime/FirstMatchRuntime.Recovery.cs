using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-406: the Web page lost its graphics context. The page shows the message (WebGLTemplates/AshIron/index.html); here the match is saved and its clock stops
    // for good, because only a reload draws the game again.
    public sealed partial class FirstMatchRuntime
    {
        bool graphicsLost;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AshAndIronRecoveryState(int kind);
#endif
        public const int RecoveryMenu = 0, RecoverySavedMatch = 1, RecoveryOnline = 2;
        // What the page may honestly promise: an unfinished room match is gone, otherwise a readable unfinished save can be resumed.
        public static int RecoveryKind(bool roomMatch, bool resumableSave) => roomMatch ? RecoveryOnline : resumableSave ? RecoverySavedMatch : RecoveryMenu;

        // Web SendMessage target.
        [UnityEngine.Scripting.Preserve]
        void GraphicsLost()
        {
            if (graphicsLost) return;
            Save();
            graphicsLost = true;
            bool room = session is IRoomSession && state != null && state.outcome.Length == 0;
            bool resumable = !density && MatchSaveStore.TryLoad(SavePath, out var saved, out _, restorePrevious: !IsPractice) && saved.outcome.Length == 0;
            int kind = RecoveryKind(room, resumable);
            Debug.Log("AI406_GRAPHICS_LOST kind=" + kind + " tick=" + (state?.tick ?? -1));
#if UNITY_WEBGL && !UNITY_EDITOR
            AshAndIronRecoveryState(kind);
#endif
        }
    }
}
