using System.Collections; using UnityEngine; using EchoVault.Player;
namespace EchoVault.Items
{
    public enum CollectType{DataChip,UpgradeCore,KeyCard,MedKit}
    public class CollectibleItem : MonoBehaviour,IRevealable
    {
        [SerializeField] private CollectType _type=CollectType.DataChip;
        [SerializeField] private int    _pts=100;
        [SerializeField] private string _upgradeID="";
        [SerializeField] private Renderer _rend;
        [SerializeField] private ParticleSystem _vfx;
        [SerializeField] private AudioClip _sfx;
        [SerializeField] private Color _hlCol=new Color(0,.9f,1f);
        [SerializeField] private float _bobAmp=.15f,_bobFreq=1.5f;
        private bool _done; private Vector3 _origin; private Color _base; private Coroutine _hlr; private AudioSource _as;
        private void Awake(){ _as=GetComponent<AudioSource>(); _origin=transform.position; if(_rend)_base=_rend.material.color; }
        private void Update(){ if(_done)return; float y=_origin.y+Mathf.Sin(Time.time*_bobFreq)*_bobAmp; transform.position=new Vector3(transform.position.x,y,transform.position.z); }
        private void OnTriggerEnter(Collider o){ if(_done||!o.CompareTag("Player"))return; StartCoroutine(Collect(o)); }
        IEnumerator Collect(Collider o)
        { _done=true; Core.ScoreManager.Instance?.AddScore(_pts);
          if(!string.IsNullOrEmpty(_upgradeID))ApplyUpgrade(o);
          if(_type==CollectType.MedKit)o.GetComponent<PlayerHealth>()?.Heal();
          if(_vfx){_vfx.transform.parent=null;_vfx.Play();} if(_as&&_sfx)_as.PlayOneShot(_sfx);
          if(_rend)_rend.enabled=false; GetComponent<Collider>().enabled=false;
          Patterns.EventBus.Publish(new Patterns.ItemCollectedEvent{score=_pts,itemType=_type.ToString()});
          yield return new WaitForSeconds(1.5f); Destroy(gameObject); }
        void ApplyUpgrade(Collider o){ var p=o.GetComponent<EchoPulse>(); if(!p)return;
          switch(_upgradeID){case"SilentPulse":p.SilentPulse=true;break;case"ExtendedRange":p.ExtendedRange=true;break;case"DelayedPulse":p.DelayedPulse=true;break;} }
        public void Reveal(float d){ if(_done)return; if(_hlr!=null)StopCoroutine(_hlr); _hlr=StartCoroutine(Highlight(d)); }
        IEnumerator Highlight(float d){ if(!_rend)yield break; for(float t=0;t<d;t+=Time.deltaTime){_rend.material.color=Color.Lerp(_base,_hlCol,Mathf.PingPong(t*2,1));yield return null;} _rend.material.color=_base; }
    }
}
