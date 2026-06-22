// ============================================================
//  BootstrapInitializer.cs  -  EchoVault Core
//  Optional manual bootstrap. AutoStart.cs handles auto-boot.
//  Attach to Bootstrap scene root if you want manual control.
// ============================================================
using UnityEngine;

namespace EchoVault.Core
{
    public class BootstrapInitializer : MonoBehaviour
    {
        private void Awake()
        {
            // AutoStart.cs [RuntimeInitializeOnLoadMethod] already handles boot.
            // This script is kept for Inspector-based prefab wiring if needed.
            if (GameManager.Instance != null)
            {
                UnityEngine.Debug.Log("[Bootstrap] Managers already running via AutoStart.");
                return;
            }
            UnityEngine.Debug.Log("[Bootstrap] Use AutoStart.cs for automatic initialization.");
        }
    }
}
