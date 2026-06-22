// ============================================================
//  EchoPulse.cs  -  EchoVault Player  (Week 4 Final)
//  FIX: Removed broken OnEchoPulse(InputValue) callback (never
//  fired without a PlayerInput component). Now polls Q key
//  directly in Update() - works immediately, no setup needed.
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EchoVault.Audio;

namespace EchoVault.Player
{
    public interface IRevealable { void Reveal(float dur); }

    public class EchoPulse : MonoBehaviour
    {
        [Header("Pulse")]
        [SerializeField] private float _radius   = 15f;
        [SerializeField] private float _expandT  = 1f;
        [SerializeField] private float _cooldown = 4f;
        [SerializeField] private float _revealDur= 3f;
        [SerializeField] private LayerMask _revealMask = -1;

        [Header("Input")]
        [SerializeField] private KeyCode _activateKey = KeyCode.Q;

        [Header("Noise")]
        [SerializeField] private float _noise = 0.4f;

        [Header("FX")]
        [SerializeField] private GameObject _pfb;
        [SerializeField] private AudioClip  _clip;

        [HideInInspector] public bool SilentPulse, ExtendedRange, DelayedPulse;

        private AudioSource _as;
        private float _cd;
        private bool  _active;

        public float CooldownRemaining => _cd;
        public float CooldownMax       => _cooldown;
        public bool  IsReady           => _cd <= 0f && !_active;

        private void Awake() => _as = GetComponent<AudioSource>();

        private void Update()
        {
            if (_cd > 0f) _cd -= Time.deltaTime;
            Core.UIManager.Instance?.UpdateEchoCooldown(_cd / _cooldown);

            bool playing = Core.GameManager.Instance == null ||
                           Core.GameManager.Instance.CurrentState == Core.GameState.Playing;
            if (playing && Input.GetKeyDown(_activateKey))
                TryActivate();
        }

        public void TryActivate()
        {
            if (!IsReady) return;
            if (Core.GameManager.Instance != null &&
                Core.GameManager.Instance.CurrentState != Core.GameState.Playing) return;
            StartCoroutine(Pulse());
        }

        private IEnumerator Pulse()
        {
            _active = true;
            _cd     = _cooldown;

            float r = _radius + (ExtendedRange ? 5f : 0f);
            float n = SilentPulse ? 0.1f : _noise;
            AudioManager.Instance?.EmitNoise(transform.position, n, "", "EchoPulse");

            if (_as != null && _clip != null) _as.PlayOneShot(_clip);

            GameObject vfx = _pfb != null ? Instantiate(_pfb, transform.position, Quaternion.identity) : null;
            if (vfx != null) Destroy(vfx, _expandT + 0.5f);

            var seen = new HashSet<int>();
            float elapsed = 0f;

            while (elapsed < _expandT)
            {
                elapsed += Time.deltaTime;
                float cr = Mathf.Lerp(0f, r, elapsed / _expandT);
                if (vfx != null) vfx.transform.localScale = Vector3.one * (cr * 2f);

                Collider[] hits = new Collider[64];
                int count = Physics.OverlapSphereNonAlloc(transform.position, cr, hits, _revealMask);
                for (int i = 0; i < count; i++)
                {
                    int id = hits[i].GetInstanceID();
                    if (seen.Contains(id)) continue;
                    seen.Add(id);
                    if (hits[i].TryGetComponent<IRevealable>(out var rv)) rv.Reveal(_revealDur);
                }
                yield return null;
            }

            if (DelayedPulse)
            {
                yield return new WaitForSeconds(2f);
                AudioManager.Instance?.EmitNoise(transform.position, n * 0.5f, "", "EchoPulse");
            }

            Patterns.EventBus.Publish(new Patterns.EchoPulseFiredEvent { origin = transform.position, radius = r });
            _active = false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 0.8f, 1f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
#endif
    }
}
