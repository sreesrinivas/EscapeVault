// ============================================================
//  GuardAIOptimized.cs  -  EchoVault.AI  (Week 4 Final)
//  Single AI file - GuardState enum defined here.
//  All bugs fixed: instance buffer, LOS timer, GameOver gate.
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EchoVault.AI
{
    // ── Guard State Enum (single definition) ───────────────────
    public enum GuardState { Idle, Alert, Investigate, Chase, Search }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public class GuardAIOptimized : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private List<Transform> _waypoints = new List<Transform>();
        [SerializeField] private float _wpWait = 1.5f;

        [Header("Hearing")]
        [SerializeField] private float _hRad = 8f;
        [SerializeField] private float _hThr = 0.25f;

        [Header("Vision")]
        [SerializeField] private float     _vRange  = 12f;
        [SerializeField] private float     _vAngle  = 65f;
        [SerializeField] private LayerMask _obsMask;

        [Header("Timing")]
        [SerializeField] private float _invDur  = 10f;
        [SerializeField] private float _srchDur = 20f;
        [SerializeField] private float _losT    = 5f;
        [SerializeField] private float _react   = 0.5f;
        [SerializeField] private float _navRate = 0.2f;

        [Header("Speeds")]
        [SerializeField] private float _ptSpd = 2.2f;
        [SerializeField] private float _alSpd = 3.0f;
        [SerializeField] private float _chSpd = 5.0f;

        // Cached components (set in Awake - never in Update)
        private NavMeshAgent _ag;
        private Animator     _an;
        private Transform    _player;
        private Transform    _tf;

        // Animator hashes (pre-computed - no string lookup at runtime)
        private static readonly int _hSpeed  = Animator.StringToHash("Speed");
        private static readonly int _hAlert  = Animator.StringToHash("Alert");
        private static readonly int _hChase  = Animator.StringToHash("Chase");
        private static readonly int _hSearch = Animator.StringToHash("Search");

        // FSM state
        private GuardState _st       = GuardState.Idle;
        private int        _wi       = 0;
        private float      _stT;
        private float      _losTimer;
        private float      _reactT;
        private float      _navT;
        private Vector3    _lk;
        private Vector3    _pos;

        // Pending noise
        private bool    _pNoise;
        private Vector3 _pOrig;

        // Instance-level buffer (NOT static - fixes race condition bug #12)
        private readonly Collider[] _broadcastBuf = new Collider[32];

        // Job system index
        private int        _ji = -1;
        private static int _nj = 0;

        public GuardState CurrentState => _st;

        // ── Lifecycle ──────────────────────────────────────────
        private void Awake()
        {
            _ag = GetComponent<NavMeshAgent>();
            _an = GetComponent<Animator>();
            _tf = transform;
            _ji = _nj++;

            var pg = GameObject.FindGameObjectWithTag("Player");
            if (pg != null) _player = pg.transform;
        }

        private void Start() => SetState(GuardState.Idle);

        private void FixedUpdate()
        {
            if (!IsPlaying()) return;

            // Try Job System first, fall back to direct AudioManager query
            bool gotNoise = false;
            Vector3 noiseOrigin = Vector3.zero;

            var jobs = Optimization.NoiseJobSystem.Instance;
            if (jobs != null)
            {
                bool occ = _player != null &&
                    Physics.Linecast(_tf.position + Vector3.up, _player.position, _obsMask);
                jobs.SetGuardQuery(_ji, _tf.position, _hRad, _hThr, occ);

                float intensity;
                if (jobs.GetGuardResult(_ji, out intensity, out noiseOrigin) && intensity > 0f)
                    gotNoise = true;
            }
            else
            {
                var am = Audio.AudioManager.Instance;
                if (am != null)
                {
                    Audio.NoiseEvent evt;
                    if (am.QueryNoise(_tf.position, _hRad, _hThr, out evt))
                    {
                        gotNoise    = true;
                        noiseOrigin = evt.origin;
                    }
                }
            }

            if (gotNoise && !_pNoise)
            {
                _pNoise = true;
                _pOrig  = noiseOrigin;
                _reactT = _react;
            }
        }

        private void Update()
        {
            if (!IsPlaying()) return;

            _pos = _tf.position;

            // Grace period before reacting to noise
            if (_pNoise)
            {
                _reactT -= Time.deltaTime;
                if (_reactT <= 0f) { _pNoise = false; React(_pOrig); }
            }

            switch (_st)
            {
                case GuardState.Idle:        UpdateIdle();        break;
                case GuardState.Alert:       UpdateAlert();       break;
                case GuardState.Investigate: UpdateInvestigate(); break;
                case GuardState.Chase:       UpdateChase();       break;
                case GuardState.Search:      UpdateSearch();      break;
            }

            if (_an != null && _an.runtimeAnimatorController != null)
                _an.SetFloat(_hSpeed, _ag.velocity.magnitude);
        }

        // ── FSM Update Methods ─────────────────────────────────
        private void UpdateIdle()
        {
            if (_waypoints.Count == 0) return;
            if (!_ag.isOnNavMesh) return;   // FIX: guard against agent not placed on NavMesh yet
            if (!_ag.pathPending && _ag.remainingDistance < 0.5f)
                StartCoroutine(WaypointWait());
            if (CanSee()) { _lk = _player.position; SetState(GuardState.Chase); }
        }

        private void UpdateAlert()
        {
            _stT -= Time.deltaTime;
            if (_stT <= 0f) SetState(GuardState.Investigate);
            if (CanSee()) { _lk = _player.position; SetState(GuardState.Chase); }
        }

        private void UpdateInvestigate()
        {
            _stT -= Time.deltaTime;
            if (_stT <= 0f) SetState(GuardState.Idle);
            if (CanSee()) { _lk = _player.position; SetState(GuardState.Chase); }
        }

        private void UpdateChase()
        {
            if (_player == null) { SetState(GuardState.Search); return; }

            _navT += Time.deltaTime;
            if (_navT >= _navRate)
            {
                _navT = 0f;
                if (CanSee())
                {
                    _lk       = _player.position;
                    _losTimer = 0f;
                    _ag.SetDestination(_player.position);
                }
                else
                {
                    _losTimer += _navRate;
                    if (_losTimer >= _losT) SetState(GuardState.Search);
                }
            }

            if (Vector3.Distance(_pos, _player.position) < 1.2f)
                Core.GameManager.Instance?.TriggerGameOver();
        }

        private void UpdateSearch()
        {
            _stT -= Time.deltaTime;
            if (!_ag.isOnNavMesh) { if (_stT <= 0f) SetState(GuardState.Idle); return; }
            if (!_ag.pathPending && _ag.remainingDistance < 0.5f)
            {
                Vector3 rnd = _lk + Random.insideUnitSphere * 5f;
                rnd.y = _pos.y;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(rnd, out hit, 3f, NavMesh.AllAreas))
                    _ag.SetDestination(hit.position);
            }
            if (_stT <= 0f) SetState(GuardState.Idle);
            if (CanSee()) { _lk = _player.position; SetState(GuardState.Chase); }
        }

        // ── State Setter ───────────────────────────────────────
        private void SetState(GuardState s)
        {
            _st = s;

            if (_an != null && _an.runtimeAnimatorController != null)
            {
                _an.SetBool(_hAlert,  s == GuardState.Alert || s == GuardState.Investigate);
                _an.SetBool(_hChase,  s == GuardState.Chase);
                _an.SetBool(_hSearch, s == GuardState.Search);
            }

            switch (s)
            {
                case GuardState.Idle:
                    _ag.speed = _ptSpd;
                    GoToWaypoint();
                    break;

                case GuardState.Alert:
                    _ag.ResetPath();
                    _ag.speed = _alSpd;
                    _stT      = 1.5f;
                    Level.LevelManager.Instance?.RegisterAlert();
                    BroadcastAlert();
                    break;

                case GuardState.Investigate:
                    _ag.speed = _alSpd;
                    _ag.SetDestination(_lk);
                    _stT      = _invDur;
                    break;

                case GuardState.Chase:
                    _ag.speed = _chSpd;
                    _losTimer = 0f;
                    _navT     = 0f;
                    break;

                case GuardState.Search:
                    _ag.speed = _alSpd;
                    _stT      = _srchDur;
                    break;
            }
        }

        // ── Helpers ────────────────────────────────────────────
        private void React(Vector3 origin)
        {
            if (_st == GuardState.Chase) return;
            _lk = origin;
            if (_st == GuardState.Idle || _st == GuardState.Search)
                SetState(GuardState.Alert);
            else if (_st == GuardState.Investigate)
            {
                _ag.SetDestination(origin);
                _stT = _invDur;
            }
        }

        private bool CanSee()
        {
            if (_player == null) return false;
            Vector3 dir = (_player.position - _pos).normalized;
            if (Vector3.Angle(_tf.forward, dir) > _vAngle) return false;
            float dist = Vector3.Distance(_pos, _player.position);
            if (dist > _vRange) return false;
            return !Physics.Raycast(_pos + Vector3.up, dir, dist, _obsMask);
        }

        private void GoToWaypoint()
        {
            if (_waypoints.Count == 0) return;
            if (!_ag.isOnNavMesh) return;
            _ag.SetDestination(_waypoints[_wi].position);
            _wi = (_wi + 1) % _waypoints.Count;
        }

        private IEnumerator WaypointWait()
        {
            _ag.ResetPath();
            yield return new WaitForSeconds(_wpWait);
            GoToWaypoint();
        }

        private void BroadcastAlert()
        {
            int n = Physics.OverlapSphereNonAlloc(_pos, 15f, _broadcastBuf);
            for (int i = 0; i < n; i++)
            {
                GuardAIOptimized other;
                if (_broadcastBuf[i].TryGetComponent<GuardAIOptimized>(out other) &&
                    other != this && other._st == GuardState.Idle)
                {
                    other._lk = _lk;
                    other.SetState(GuardState.Alert);
                }
            }
        }

        private static bool IsPlaying()
        {
            var gm = Core.GameManager.Instance;
            return gm == null || gm.CurrentState == Core.GameState.Playing;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, _hRad);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position,
                Quaternion.Euler(0, -_vAngle, 0) * transform.forward * _vRange);
            Gizmos.DrawRay(transform.position,
                Quaternion.Euler(0,  _vAngle, 0) * transform.forward * _vRange);
        }
#endif
    }
}
