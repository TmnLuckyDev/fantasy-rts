using System.Text;
using AshAndIron.Game;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyRecovery(StringBuilder keys)
    {
        var logger = Debug.unityLogger;
        bool logEnabled = logger.logEnabled;
        logger.logEnabled = false; // Keep live diagnostics out of the pinned trace.
        try
        {
            using (var p = new InputProbe(CardArena()))
            {
                p.Select(5);
                p.Set("overviewOpen", true);
                p.Call("EscapeKey");
                True(!p.Get<bool>("overviewOpen"), "AI-104: Back closes the open map");
                Equal(5, p.Selected, "AI-104: and leaves the selection behind it alone");
                p.Call("EscapeKey");
                Equal(-1, p.Selected, "AI-104: the next Back clears the selection as before");

                p.Call("GraphicsLost");
                True(p.Get<bool>("graphicsLost"), "AI-406: lost graphics stop the runtime");
                int tick = p.Get<MatchState>("state").tick;
                p.Call("Update");
                Equal(tick, p.Get<MatchState>("state").tick, "AI-406: and the match clock with it");
            }
        }
        finally
        {
            logger.logEnabled = logEnabled;
        }
        Equal(FirstMatchRuntime.RecoveryOnline, FirstMatchRuntime.RecoveryKind(true, true), "AI-406: a room match is never promised back");
        Equal(FirstMatchRuntime.RecoverySavedMatch, FirstMatchRuntime.RecoveryKind(false, true), "AI-406: a saved match is");
        Equal(FirstMatchRuntime.RecoveryMenu, FirstMatchRuntime.RecoveryKind(false, false), "AI-406: no save, no promise");
        var html = System.IO.File.ReadAllText("Assets/WebGLTemplates/AshIron/index.html");
        True(html.Contains("addEventListener(\"webglcontextlost\"") && html.Contains("\"GraphicsLost\"") && html.Contains("[\"First Match Runtime Entry\"") && System.IO.File.ReadAllText("Assets/Scenes/FirstMatch.unity").Contains("m_Name: First Match Runtime Entry"), "AI-406: the Web page asks the game to save when the context is lost");
        keys.Append(" back_map=1 webgl_recovery=1");
    }
}
