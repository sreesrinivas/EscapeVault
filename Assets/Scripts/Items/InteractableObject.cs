using System.Collections; using UnityEngine; using EchoVault.Player;
namespace EchoVault.Items
{
    public enum InteractType{Door,HackPanel,PhysicsProp,LevelExit}
    public class InteractableObject : MonoBehaviour,IRevealable
    {
        [SerializeField] private InteractType _type=InteractType.Door;
        [SerializeField] private float _iRad=2.5f;
        [SerializeField] private Vector3 _openOffset=new Vector3(0,3,0);
        [SerializeField] private float   _openDur=0.6f;
        [SerializeField] private bool    _needKey=false;
        [SerializeField] private float   _propNoise=0.35f;
        [SerializeField] private Renderer _rend;
        [SerializeField] private Color   _hlCol=Color.yellow;
        private bool _open,_inRange,_hacking; private Color _base; private Coroutine _hlr;
        private void Awake(){ if(_rend)_base=_rend.material.color; }
        private void Update(){ if(_inRange&&Input.GetKeyDown(KeyCode.E))Interact(); }
        private void OnTriggerEnter(Collider o){ if(o.CompareTag("Player"))_inRange=true; }
        private void OnTriggerExit(Collider o) { if(o.CompareTag("Player"))_inRange=false; }
        void Interact()
        { switch(_type){
          case InteractType.Door:    StartCoroutine(ToggleDoor()); break;
          case InteractType.HackPanel: DoHack(); break;
          case InteractType.LevelExit: Level.LevelManager.Instance?.ExitLevel(); break;} }
        IEnumerator ToggleDoor()
        { _open=!_open; Vector3 s=transform.position,t=_open?s+_openOffset:s-_openOffset; float el=0;
          while(el<_openDur){el+=Time.deltaTime;transform.position=Vector3.Lerp(s,t,el/_openDur);Audio.AudioManager.Instance?.EmitNoise(transform.position,.08f,"Metal","Object");yield return null;} }
        void DoHack()
        { if(_hacking)return; _hacking=true;
          var mg=UI.HackMinigame.Instance;
          if(mg!=null)mg.StartHack(()=>{_hacking=false;Patterns.EventBus.Publish(new Patterns.HackSuccessEvent{position=transform.position});},()=>{_hacking=false;Audio.AudioManager.Instance?.EmitNoise(transform.position,.5f,"","Alarm");});
          else{ UnityEngine.Debug.Log("[Interactable] No HackMinigame in scene – using timed fallback."); StartCoroutine(TimedHack()); } }
        IEnumerator TimedHack(){ yield return new WaitForSeconds(3f); _hacking=false; Patterns.EventBus.Publish(new Patterns.HackSuccessEvent{position=transform.position}); }
        private void OnCollisionEnter(Collision c){ if(_type!=InteractType.PhysicsProp)return; float imp=c.relativeVelocity.magnitude; if(imp<1)return; Audio.AudioManager.Instance?.EmitNoise(transform.position,Mathf.Clamp01(_propNoise*imp/5f),tag,"Object"); }
        public void Reveal(float d){ if(_hlr!=null)StopCoroutine(_hlr); _hlr=StartCoroutine(HL(d)); }
        IEnumerator HL(float d){ if(!_rend)yield break; for(float t=0;t<d;t+=Time.deltaTime){_rend.material.color=Color.Lerp(_base,_hlCol,Mathf.PingPong(t*2,1));yield return null;} _rend.material.color=_base; }
    }
}
