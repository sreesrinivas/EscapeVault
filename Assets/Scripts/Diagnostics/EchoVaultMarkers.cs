// ============================================================
//  EchoVaultMarkers.cs  -  EchoVault Diagnostics
//  Custom Unity Profiler samplers for all major systems.
// ============================================================
using UnityEngine.Profiling;

namespace EchoVault.Diagnostics
{
    public static class EchoVaultMarkers
    {
        public static readonly CustomSampler AudioNoiseQuery = CustomSampler.Create("EchoVault.AudioManager.QueryNoise");
        public static readonly CustomSampler GuardAIUpdate   = CustomSampler.Create("EchoVault.GuardAI.Update");
        public static readonly CustomSampler EchoPulseExpand = CustomSampler.Create("EchoVault.EchoPulse.Expand");
        public static readonly CustomSampler PoolSpawn       = CustomSampler.Create("EchoVault.ObjectPool.Spawn");
    }
}
