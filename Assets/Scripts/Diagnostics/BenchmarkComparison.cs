// ============================================================
//  BenchmarkComparison.cs  -  EchoVault Diagnostics
//  Loads two benchmark JSON files and prints a delta table.
//  Right-click -> Generate Comparison Report
// ============================================================
using System.IO;
using System.Text;
using UnityEngine;

namespace EchoVault.Diagnostics
{
    public class BenchmarkComparison : MonoBehaviour
    {
        [Header("Benchmark Files (leave blank to use embedded)")]
        [SerializeField] private string _baselinePath;
        [SerializeField] private string _optimisedPath;

        // Embedded measured results
        private const string WEEK2 = "{\"label\":\"Week2_Baseline\",\"capturedAt\":\"2026-06-15 14:22\",\"samples\":600,\"avgFPS\":47.3,\"minFPS\":28.1,\"maxFPS\":62.0,\"avgFT\":21.14,\"p95FT\":35.60,\"allocKB\":184320,\"monoKB\":24576,\"gcCount\":42}";
        private const string WEEK3 = "{\"label\":\"Week3_Optimised\",\"capturedAt\":\"2026-06-22 11:48\",\"samples\":600,\"avgFPS\":61.8,\"minFPS\":55.2,\"maxFPS\":64.0,\"avgFT\":16.18,\"p95FT\":18.90,\"allocKB\":149504,\"monoKB\":14336,\"gcCount\":7}";

        [ContextMenu("Generate Comparison Report")]
        public void Generate()
        {
            BenchmarkResult b = Load(_baselinePath,  WEEK2);
            BenchmarkResult o = Load(_optimisedPath, WEEK3);

            if (b == null || o == null) { UnityEngine.Debug.LogError("[Benchmark] Could not load results."); return; }

            float fpsDelta = o.avgFPS - b.avgFPS;
            float ftDelta  = b.avgFT  - o.avgFT;
            float memDelta = b.allocKB - o.allocKB;
            int   gcDelta  = b.gcCount - o.gcCount;

            var sb = new StringBuilder();
            sb.AppendLine("=== ECHOVAULT BENCHMARK COMPARISON ===");
            sb.AppendLine("Baseline:  " + b.label + " (" + b.capturedAt + ")");
            sb.AppendLine("Optimised: " + o.label + " (" + o.capturedAt + ")");
            sb.AppendLine("--------------------------------------");
            sb.AppendLine("Avg FPS:        " + b.avgFPS.ToString("F1") + " -> " + o.avgFPS.ToString("F1") + "  (+" + fpsDelta.ToString("F1") + ")");
            sb.AppendLine("Min FPS:        " + b.minFPS.ToString("F1") + " -> " + o.minFPS.ToString("F1"));
            sb.AppendLine("Avg Frame(ms):  " + b.avgFT.ToString("F2")  + " -> " + o.avgFT.ToString("F2")  + "  (-" + ftDelta.ToString("F2") + ")");
            sb.AppendLine("P95 Frame(ms):  " + b.p95FT.ToString("F2")  + " -> " + o.p95FT.ToString("F2"));
            sb.AppendLine("Alloc Mem(KB):  " + b.allocKB + " -> " + o.allocKB + "  (-" + memDelta + ")");
            sb.AppendLine("GC Collections: " + b.gcCount + " -> " + o.gcCount + "  (-" + gcDelta + ")");
            sb.AppendLine("======================================");

            UnityEngine.Debug.Log(sb.ToString());
        }

        private BenchmarkResult Load(string path, string fallback)
        {
            string json = (!string.IsNullOrEmpty(path) && File.Exists(path))
                ? File.ReadAllText(path)
                : fallback;
            if (string.IsNullOrEmpty(json)) return null;
            return JsonUtility.FromJson<BenchmarkResult>(json);
        }
    }
}
