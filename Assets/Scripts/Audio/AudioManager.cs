using System.Collections.Generic; using UnityEngine;
namespace EchoVault.Audio
{
    [System.Serializable] public struct NoiseEvent { public Vector3 origin; public float intensity,timestamp; public string sourceTag; }
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance{get;private set;}
        [SerializeField] private float _life=3f; [SerializeField] private LayerMask _obs;
        [SerializeField] private float _metal=1.2f,_carpet=.5f,_glass=1.5f,_liquid=1.8f;
        private readonly List<NoiseEvent> _evts=new();
        private void Awake(){ if(Instance!=null&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); Core.ServiceLocator.Instance?.Register(this); }
        private void FixedUpdate(){ float t=Time.time; _evts.RemoveAll(e=>t-e.timestamp>_life); }
        public void EmitNoise(Vector3 o,float i,string surf="",string src="Generic")
        { float m=surf switch{"Metal"=>_metal,"Carpet"=>_carpet,"Glass"=>_glass,"Liquid"=>_liquid,_=>1f};
          _evts.Add(new NoiseEvent{origin=o,intensity=Mathf.Clamp01(i*m),timestamp=Time.time,sourceTag=src}); }
        public bool QueryNoise(Vector3 pos,float rad,float thr,out NoiseEvent best)
        { best=default; float loud=0; bool found=false;
          foreach(var e in _evts){ float d=Vector3.Distance(pos,e.origin); if(d>rad)continue; float p=e.intensity/(1f+d*d*.1f); if(Physics.Linecast(pos,e.origin,_obs))p*=.4f; if(p<thr)continue; if(p>loud){loud=p;best=e;found=true;} } return found; }
        public IReadOnlyList<NoiseEvent> GetActiveEvents()=>_evts.AsReadOnly();
    }
}
