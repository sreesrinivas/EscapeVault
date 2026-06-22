// ============================================================
//  AccessibilityManager.cs  -  EchoVault Core
//  Runtime accessibility: volume, colour-blind, subtitles.
// ============================================================
using UnityEngine;

namespace EchoVault.Core
{
    public class AccessibilityManager : MonoBehaviour
    {
        public static AccessibilityManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetColourBlindMode(int mode)
        {
            UnityEngine.Debug.Log("[Accessibility] ColourBlind mode: " + mode);
        }

        public void SetMasterVolume(float v)
        {
            AudioListener.volume = Mathf.Clamp01(v);
        }

        public void SetSubtitles(bool on)
        {
            UnityEngine.Debug.Log("[Accessibility] Subtitles: " + on);
        }
    }
}
