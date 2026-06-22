// ============================================================
//  PerformanceProfiler.cs  -  EchoVault Diagnostics
//  Captures FPS / frame-time / memory samples and writes
//  a JSON benchmark file to Application.persistentDataPath.
// ============================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace EchoVault.Diagnostics
{
    [System.Serializable]
    public class BenchmarkResult
    {
        public string label;
        public string capturedAt;
        public int    samples;
        public float  avgFPS;
        public float  minFPS;
        public float  maxFPS;
        public float  avgFT;
        public float  p95FT;
        public long   allocKB;
        public long   monoKB;
        public int    gcCount;
    }

    public class PerformanceProfiler : MonoBehaviour
    {
        public static PerformanceProfiler Instance { get; private set; }

        [SerializeField] private bool  _auto     = true;
        [SerializeField] private float _warmup   = 3f;
        [SerializeField] private float _duration = 10f;
        [SerializeField] private bool  _showHUD  = true;

        private readonly List<float> _ft = new List<float>();
        private bool  _cap;
        private float _capT;
        private float _avgFPS;
        private float _minFPS = float.MaxValue;
        private float _maxFPS;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (_auto) Invoke(nameof(StartCapture), _warmup + 1f);
        }

        private void Update()
        {
            float fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            _avgFPS   = Mathf.Lerp(_avgFPS, fps, 0.05f);
            _minFPS   = Mathf.Min(_minFPS, fps);
            _maxFPS   = Mathf.Max(_maxFPS, fps);

            if (!_cap) return;
            _ft.Add(Time.unscaledDeltaTime * 1000f);
            _capT += Time.unscaledDeltaTime;
            if (_capT >= _duration) StopCapture();
        }

        public void StartCapture()
        {
            _ft.Clear();
            _cap  = true;
            _capT = 0f;
            UnityEngine.Debug.Log("[Profiler] Capture started.");
        }

        public void StopCapture()
        {
            _cap = false;
            var r = Build("Session");
            Save(r);
            UnityEngine.Debug.Log("[Profiler] Avg:" + r.avgFPS.ToString("F1") + " P95:" + r.p95FT.ToString("F2") + "ms");
        }

        private BenchmarkResult Build(string lbl)
        {
            _ft.Sort();
            int n = _ft.Count;
            if (n == 0) return new BenchmarkResult { label = lbl };

            float sum = 0f;
            foreach (var f in _ft) sum += f;
            int p = Mathf.Clamp((int)(n * 0.95f), 0, n - 1);

            return new BenchmarkResult
            {
                label      = lbl,
                capturedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                samples    = n,
                avgFPS     = 1000f / (sum / n),
                minFPS     = _minFPS,
                maxFPS     = _maxFPS,
                avgFT      = sum / n,
                p95FT      = _ft[p],
                allocKB    = Profiler.GetTotalAllocatedMemoryLong() / 1024,
                monoKB     = Profiler.GetMonoUsedSizeLong() / 1024,
            };
        }

        private void Save(BenchmarkResult r)
        {
            try
            {
                string path = Path.Combine(
                    Application.persistentDataPath,
                    "bench_" + r.label + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmm") + ".json");
                File.WriteAllText(path, JsonUtility.ToJson(r, true));
                UnityEngine.Debug.Log("[Profiler] Saved: " + path);
            }
            catch { }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!_showHUD) return;

            float ft   = Time.unscaledDeltaTime * 1000f;
            long  mono = Profiler.GetMonoUsedSizeLong() / 1024 / 1024;
            string recLabel = _cap
                ? "[REC " + _capT.ToString("F1") + "/" + _duration.ToString("F0") + "s]"
                : "[idle]";

            string display =
                "FPS:" + _avgFPS.ToString("F0") +
                "  Min:" + _minFPS.ToString("F0") +
                "  Max:" + _maxFPS.ToString("F0") + "\n" +
                "Frame:" + ft.ToString("F1") + "ms\n" +
                "Mono:" + mono + "MB\n" +
                recLabel;

            GUI.Label(new Rect(8, 8, 300, 90), display);
        }
#endif
    }
}
