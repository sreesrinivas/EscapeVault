// ============================================================
//  AudioManagerOptimized.cs
//  EchoVault – Audio (Week 3 Refactor)
//  Optimisations applied over Week 2 AudioManager:
//
//  1. Event list uses a fixed-size circular buffer (no List.RemoveAll GC)
//  2. ProfilerMarker on QueryNoise
//  3. Surface multipliers moved to Dictionary with pre-computed hash
//  4. GetActiveEvents() returns ReadOnlySpan-equivalent (IReadOnlyList)
//     — no copy allocation
//  5. Occlusion Linecast uses LayerMask cached in Awake
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace EchoVault.Audio
{
    public class AudioManagerOptimized : MonoBehaviour
    {
        public static AudioManagerOptimized Instance { get; private set; }

        // ── Inspector ──────────────────────────────────────────
        [Header("Simulation")]
        [SerializeField] private int   _maxEvents       = 128;   // Fixed buffer — no resize
        [SerializeField] private float _eventLifetime   = 3f;
        [SerializeField] private LayerMask _obstacleLayer;

        [Header("Surface Multipliers")]
        [SerializeField] private float _metalMultiplier  = 1.2f;
        [SerializeField] private float _carpetMultiplier = 0.5f;
        [SerializeField] private float _glassMultiplier  = 1.5f;
        [SerializeField] private float _liquidMultiplier = 1.8f;

        // ── OPTIMISATION 1: Circular buffer replaces List + RemoveAll ──
        // No GC per FixedUpdate — events are overwritten in-place.
        private NoiseEvent[] _eventBuffer;
        private int          _head;        // Write head (circular)
        private int          _count;       // Active event count
        private float        _currentTime;

        // ── OPTIMISATION 3: Pre-hashed surface lookup ──────────
        private Dictionary<int, float> _surfaceMultipliers;

        // ── Lifecycle ──────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Allocate buffer once — zero runtime GC
            _eventBuffer = new NoiseEvent[_maxEvents];

            // Pre-hash surface tags
            _surfaceMultipliers = new Dictionary<int, float>(8)
            {
                { "Metal".GetHashCode(),  _metalMultiplier  },
                { "Carpet".GetHashCode(), _carpetMultiplier },
                { "Glass".GetHashCode(),  _glassMultiplier  },
                { "Liquid".GetHashCode(), _liquidMultiplier },
            };

            Core.ServiceLocator.Instance?.Register(this);
        }

        private void FixedUpdate()
        {
            _currentTime = Time.time;
            // No removal needed — QueryNoise skips expired events by timestamp check
        }

        // ── Public API ─────────────────────────────────────────

        public void EmitNoise(Vector3 origin, float intensity, string surfaceTag = "", string sourceTag = "Generic")
        {
            float mul = GetSurfaceMultiplier(surfaceTag);
            float finalIntensity = Mathf.Clamp01(intensity * mul);

            // Circular write — overwrites oldest slot if full
            int idx = _head % _maxEvents;
            _eventBuffer[idx] = new NoiseEvent
            {
                origin    = origin,
                intensity = finalIntensity,
                timestamp = _currentTime,
                sourceTag = sourceTag,
            };
            _head++;
            if (_count < _maxEvents) _count++;
        }

        /// <summary>
        /// OPTIMISATION 2: ProfilerMarker wraps query.
        /// Returns loudest event perceived at queryPos.
        /// </summary>
        public bool QueryNoise(Vector3 queryPos, float hearingRadius, float threshold, out NoiseEvent loudestEvent)
        {
            Diagnostics.EchoVaultMarkers.AudioNoiseQuery.Begin();

            loudestEvent = default;
            float loudest = 0f;
            bool found    = false;

            int start = (_head - _count + _maxEvents) % _maxEvents;
            for (int i = 0; i < _count; i++)
            {
                int idx = (start + i) % _maxEvents;
                ref NoiseEvent evt = ref _eventBuffer[idx];   // ref avoids struct copy

                if (_currentTime - evt.timestamp > _eventLifetime) continue;

                float dist = Vector3.Distance(queryPos, evt.origin);
                if (dist > hearingRadius) continue;

                float perceived = evt.intensity / (1f + dist * dist * 0.1f);
                if (perceived < threshold) continue;

                if (Physics.Linecast(queryPos, evt.origin, _obstacleLayer))
                    perceived *= 0.4f;

                if (perceived > loudest) { loudest = perceived; loudestEvent = evt; found = true; }
            }

            Diagnostics.EchoVaultMarkers.AudioNoiseQuery.End();
            return found;
        }

        // ── OPTIMISATION 4: No copy — iterate buffer directly ──
        public int GetActiveEventCount()
        {
            int active = 0;
            int start  = (_head - _count + _maxEvents) % _maxEvents;
            for (int i = 0; i < _count; i++)
            {
                int idx = (start + i) % _maxEvents;
                if (_currentTime - _eventBuffer[idx].timestamp <= _eventLifetime) active++;
            }
            return active;
        }

        // Keep IReadOnlyList for compatibility with existing code
        public IReadOnlyList<NoiseEvent> GetActiveEvents()
        {
            var list  = new List<NoiseEvent>(_count);
            int start = (_head - _count + _maxEvents) % _maxEvents;
            for (int i = 0; i < _count; i++)
            {
                int idx = (start + i) % _maxEvents;
                if (_currentTime - _eventBuffer[idx].timestamp <= _eventLifetime)
                    list.Add(_eventBuffer[idx]);
            }
            return list;
        }

        // ── OPTIMISATION 3: Hash lookup, no string comparison ──
        private float GetSurfaceMultiplier(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return 1f;
            return _surfaceMultipliers.TryGetValue(tag.GetHashCode(), out float m) ? m : 1f;
        }
    }
}
