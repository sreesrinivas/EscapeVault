// ============================================================
//  AutoStart.cs  -  EchoVault Setup
//  Boots the entire game before any scene loads.
//  Press Play in Bootstrap.unity to start.
// ============================================================
using UnityEngine;

namespace EchoVault.Setup
{
    public static class AutoStart
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            var root = new GameObject("[EchoVault]");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<GameSetup>();
            UnityEngine.Debug.Log("[AutoStart] EchoVault booting...");
        }
    }
}
