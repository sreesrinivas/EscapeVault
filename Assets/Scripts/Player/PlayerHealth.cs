using System.Collections; using UnityEngine;
namespace EchoVault.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int   _max=3;
        [SerializeField] private float _iFrames=1.5f;
        private int  _cur; private bool _inv,_dead;
        public int Current=>_cur; public int Max=>_max; public bool IsDead=>_dead;
        private void Awake(){ _cur=_max; }
        private void Start()=>Pub();
        public void TakeDamage(int n=1){ if(_inv||_dead)return; _cur=Mathf.Max(0,_cur-n); Pub(); if(_cur<=0){_dead=true;Core.GameManager.Instance?.TriggerGameOver();}else StartCoroutine(IFrames()); }
        public void Heal(int n=1){ if(_dead)return; _cur=Mathf.Min(_max,_cur+n); Pub(); }
        public void ResetHealth(){ _cur=_max;_dead=false;_inv=false;Pub(); }
        private IEnumerator IFrames(){ _inv=true; yield return new WaitForSeconds(_iFrames); _inv=false; }
        private void Pub()=>Patterns.EventBus.Publish(new Patterns.HealthChangedEvent{current=_cur,max=_max});
    }
}
