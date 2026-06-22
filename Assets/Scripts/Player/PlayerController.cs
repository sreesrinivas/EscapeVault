// ============================================================
//  PlayerController.cs  -  EchoVault Player  (Week 4 Final)
//  FIX: Removed broken Input System callback methods
//  (OnMove/OnCrouch/OnSprint never fired - no PlayerInput
//  component was ever attached). Now uses direct keyboard +
//  mouse polling via UnityEngine.Input - works immediately,
//  zero extra setup, zero extra packages required.
//
//  Controls:
//    WASD        - Move
//    Mouse       - Look (yaw on player, pitch on camera)
//    Left Ctrl   - Crouch (hold)
//    Left Shift  - Sprint (hold)
//    Q           - Echo Pulse (handled in EchoPulse.cs)
//    Escape      - Pause (handled in GameManager.cs)
// ============================================================
using UnityEngine;
using EchoVault.Audio;

namespace EchoVault.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Speeds")]
        [SerializeField] private float _walk   = 3.5f;
        [SerializeField] private float _crouch = 1.8f;
        [SerializeField] private float _sprint = 7f;

        [Header("Crouch")]
        [SerializeField] private float _standH    = 1.8f;
        [SerializeField] private float _crouchH   = 1f;
        [SerializeField] private float _crouchLerp= 8f;

        [Header("Physics")]
        [SerializeField] private float _gravity = -18f;
        [SerializeField] private LayerMask _gndMask = -1;

        [Header("Ledge")]
        [SerializeField] private float _ledgeDist  = 0.6f;
        [SerializeField] private float _ledgeMaxH  = 2.7f;
        [SerializeField] private LayerMask _ledgeMask = -1;

        [Header("Noise")]
        [SerializeField] private float _wNoise   = 0.25f;
        [SerializeField] private float _cNoise   = 0.07f;
        [SerializeField] private float _sNoise   = 0.55f;
        [SerializeField] private float _stepInt  = 0.45f;

        [Header("Mouse Look")]
        [SerializeField] private float _mouseSensitivity = 2.5f;
        [SerializeField] private float _pitchMin = -70f;
        [SerializeField] private float _pitchMax = 80f;

        [Header("Camera")]
        [SerializeField] private Transform _cam;

        // Components
        private CharacterController _cc;

        // State
        private Vector3 _vel;
        private bool    _grounded, _crouching, _sprinting, _vaulting;
        private float   _stepT;
        private string  _surf = "";
        private float   _pitch;

        public bool IsCrouching => _crouching;
        public bool IsSprinting => _sprinting;
        public bool IsGrounded  => _grounded;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
        }

        private void Start()
        {
            LockCursor(true);
        }

        private void Update()
        {
            bool playing = Core.GameManager.Instance == null ||
                           Core.GameManager.Instance.CurrentState == Core.GameState.Playing;
            if (!playing) return;

            MouseLook();
            Ground();
            Crouch();
            Move();
            Ledge();
            Steps();
        }

        // ── Cursor lock helper (called by GameManager on pause/resume) ──
        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible    = !locked;
        }

        // ── Mouse Look ─────────────────────────────────────────
        private void MouseLook()
        {
            float mx = Input.GetAxis("Mouse X") * _mouseSensitivity;
            float my = Input.GetAxis("Mouse Y") * _mouseSensitivity;

            // Yaw: rotate the whole player body left/right
            transform.Rotate(Vector3.up * mx);

            // Pitch: rotate only the camera up/down, clamped
            _pitch -= my;
            _pitch = Mathf.Clamp(_pitch, _pitchMin, _pitchMax);
            if (_cam != null)
                _cam.localEulerAngles = new Vector3(_pitch, 0f, 0f);
        }

        // ── Ground Check ───────────────────────────────────────
        private void Ground()
        {
            _grounded = Physics.CheckSphere(transform.position + Vector3.down * 0.05f, 0.3f, _gndMask);
            if (_grounded && _vel.y < 0f) _vel.y = -2f;
            _vel.y += _gravity * Time.deltaTime;
        }

        // ── Crouch ─────────────────────────────────────────────
        private void Crouch()
        {
            bool crouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            bool sprintHeld = Input.GetKey(KeyCode.LeftShift);

            _crouching = crouchHeld;
            _sprinting = sprintHeld && !_crouching &&
                         (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f ||
                          Mathf.Abs(Input.GetAxisRaw("Vertical"))   > 0.1f);

            float targetH = _crouching ? _crouchH : _standH;

            if (!_crouching)
            {
                // Don't let player stand up inside low geometry
                if (Physics.SphereCast(transform.position, _cc.radius, Vector3.up,
                    out _, _standH - _crouchH, _gndMask))
                {
                    _crouching = true;
                    _sprinting = false;
                    return;
                }
            }

            _cc.height = Mathf.Lerp(_cc.height, targetH, _crouchLerp * Time.deltaTime);
            _cc.center = Vector3.Lerp(_cc.center, new Vector3(0f, targetH * 0.5f, 0f), _crouchLerp * Time.deltaTime);
        }

        // ── Movement ───────────────────────────────────────────
        private void Move()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            float speed = _crouching ? _crouch : _sprinting ? _sprint : _walk;

            Vector3 moveDir = (transform.right * h + transform.forward * v);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            Vector3 move = moveDir * speed;

            _cc.Move((move + _vel) * Time.deltaTime);
        }

        // ── Ledge Vault ────────────────────────────────────────
        private void Ledge()
        {
            if (_grounded || _vaulting) return;
            Vector3 origin = transform.position + Vector3.up * (_standH * 0.9f);
            if (!Physics.Raycast(origin, transform.forward, _ledgeDist, _ledgeMask)) return;

            Vector3 topCheck = origin + transform.forward * _ledgeDist + Vector3.up * 0.2f;
            if (Physics.Raycast(topCheck, Vector3.down, out RaycastHit hit, _ledgeMaxH, _ledgeMask))
                StartCoroutine(Vault(hit.point));
        }

        private System.Collections.IEnumerator Vault(Vector3 target)
        {
            _vaulting   = true;
            _cc.enabled = false;
            Vector3 start = transform.position;
            Vector3 end   = target + Vector3.up * 0.15f;

            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / 0.4f));
                yield return null;
            }

            _cc.enabled = true;
            _vaulting   = false;
            AudioManager.Instance?.EmitNoise(transform.position, 0.1f, _surf, "Footstep");
        }

        // ── Footstep Noise ─────────────────────────────────────
        private void Steps()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool moving = Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f;

            if (!_grounded || !moving || _vaulting) return;

            _stepT -= Time.deltaTime;
            if (_stepT > 0f) return;
            _stepT = _sprinting ? _stepInt * 0.5f : _stepInt;

            if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, 0.35f))
                _surf = hit.collider.tag;

            float intensity = _crouching ? _cNoise : _sprinting ? _sNoise : _wNoise;
            AudioManager.Instance?.EmitNoise(transform.position, intensity, _surf, "Footstep");
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.down * 0.05f, 0.3f);
        }
#endif
    }
}
