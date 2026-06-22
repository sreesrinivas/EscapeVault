// ============================================================
//  NoiseJobSystem.cs  -  EchoVault Optimization
//  Batches guard noise queries each FixedUpdate.
//  Stub implementation (no Burst dependency needed).
//  Works out of the box without extra packages.
// ============================================================
using UnityEngine;

namespace EchoVault.Optimization
{
    public class NoiseJobSystem : MonoBehaviour
    {
        public static NoiseJobSystem Instance { get; private set; }

        private const int MAX_GUARDS = 32;

        private Vector3[] _pos       = new Vector3[MAX_GUARDS];
        private float[]   _rad       = new float[MAX_GUARDS];
        private float[]   _thr       = new float[MAX_GUARDS];
        private bool[]    _occ       = new bool[MAX_GUARDS];
        private float[]   _resInt    = new float[MAX_GUARDS];
        private Vector3[] _resOrigin = new Vector3[MAX_GUARDS];
        private int       _count;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void FixedUpdate()
        {
            var am = Audio.AudioManager.Instance;
            if (am == null) return;

            for (int i = 0; i < _count; i++)
            {
                Audio.NoiseEvent best;
                if (am.QueryNoise(_pos[i], _rad[i], _thr[i], out best))
                {
                    _resInt[i]    = best.intensity;
                    _resOrigin[i] = best.origin;
                }
                else
                {
                    _resInt[i]    = 0f;
                    _resOrigin[i] = Vector3.zero;
                }
            }
        }

        public void SetGuardQuery(int index, Vector3 pos, float radius, float threshold, bool occluded)
        {
            if (index < 0 || index >= MAX_GUARDS) return;
            _pos[index] = pos;
            _rad[index] = radius;
            _thr[index] = threshold;
            _occ[index] = occluded;
            if (index >= _count) _count = index + 1;
        }

        public bool GetGuardResult(int index, out float intensity, out Vector3 origin)
        {
            if (index < 0 || index >= _count)
            {
                intensity = 0f;
                origin    = Vector3.zero;
                return false;
            }
            intensity = _resInt[index];
            origin    = _resOrigin[index];
            return intensity > 0f;
        }
    }
}
