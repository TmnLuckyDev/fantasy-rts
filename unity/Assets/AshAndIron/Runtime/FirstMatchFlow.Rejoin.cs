using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-481: the unfinished online match. Here: where its record lives.
    public sealed partial class FirstMatchFlow
    {
        const string RejoinKey = "ash.rejoin";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseRejoinStore()
        {
            RejoinStore.Load = () => PlayerPrefs.GetString(RejoinKey, "");
            RejoinStore.Save = text => { if (text.Length > 0) PlayerPrefs.SetString(RejoinKey, text); else PlayerPrefs.DeleteKey(RejoinKey); PlayerPrefs.Save(); };
        }
    }
}
