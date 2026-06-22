// ============================================================
//  RuntimeNavMeshBaker.cs  -  EchoVault Optimization
//  Bakes NavMesh at runtime using built-in Unity APIs only.
//  FIX: NavMeshBuildSource.sourceObject (not .component) must
//  hold the actual Mesh reference, or sources are "missing".
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EchoVault.Optimization
{
    public class RuntimeNavMeshBaker : MonoBehaviour
    {
        public static RuntimeNavMeshBaker Instance { get; private set; }

        [SerializeField] private float _agentRadius = 0.4f;
        [SerializeField] private float _agentHeight = 1.8f;
        [SerializeField] private float _maxSlope    = 45f;
        [SerializeField] private float _stepHeight  = 0.4f;

        private NavMeshData         _data;
        private NavMeshDataInstance _dataInstance;
        private bool                _baked;

        public bool IsBaked => _baked;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_baked) NavMesh.RemoveNavMeshData(_dataInstance);
        }

        public void BakeForCurrentLevel(System.Action onComplete = null)
        {
            StartCoroutine(BakeRoutine(onComplete));
        }

        private IEnumerator BakeRoutine(System.Action onComplete)
        {
            if (_baked)
            {
                NavMesh.RemoveNavMeshData(_dataInstance);
                _baked = false;
            }

            yield return null;  // let scene geometry settle one frame

            var settings = new NavMeshBuildSettings
            {
                agentTypeID   = 0,
                agentRadius   = _agentRadius,
                agentHeight   = _agentHeight,
                agentSlope    = _maxSlope,
                agentClimb    = _stepHeight,
                minRegionArea = 2f
            };

            var sources = new List<NavMeshBuildSource>();

            foreach (var mf in FindObjectsOfType<MeshFilter>())
            {
                if (mf == null || mf.sharedMesh == null) continue;
                var rend = mf.GetComponent<Renderer>();
                if (rend == null || !rend.enabled) continue;

                var src = new NavMeshBuildSource
                {
                    shape        = NavMeshBuildSourceShape.Mesh,
                    sourceObject = mf.sharedMesh,   // <-- THE FIX: actual mesh data goes here
                    component    = mf,
                    transform    = mf.transform.localToWorldMatrix,
                    area         = 0
                };
                sources.Add(src);
            }

            if (sources.Count == 0)
            {
                UnityEngine.Debug.LogWarning("[NavMeshBaker] No mesh sources found.");
                onComplete?.Invoke();
                yield break;
            }

            var bounds = new Bounds(Vector3.zero, new Vector3(200f, 30f, 200f));

            _data = new NavMeshData();
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(_data, settings, sources, bounds);
            while (!op.isDone) yield return null;

            _dataInstance = NavMesh.AddNavMeshData(_data);
            _baked        = true;
            UnityEngine.Debug.Log("[NavMeshBaker] Baked OK. Sources: " + sources.Count);

            onComplete?.Invoke();
        }
    }
}
