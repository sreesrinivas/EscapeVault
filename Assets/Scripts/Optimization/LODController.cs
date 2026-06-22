using UnityEngine;
namespace EchoVault.Optimization
{
    public class LODController : MonoBehaviour
    {
        [SerializeField] private Renderer _hi,_mid,_lo;
        [SerializeField] private float _dHi=15f,_dMid=30f,_dLo=50f;
        private Transform _cam,_self; private int _lod=-1; private float _t;
        private void Awake(){_self=transform;}
        private void Start(){var c=Camera.main;if(c)_cam=c.transform;}
        private void Update(){_t+=Time.deltaTime;if(_t<.15f)return;_t=0;if(!_cam)return;float d=Vector3.Distance(_self.position,_cam.position);int nl=d<=_dHi?0:d<=_dMid?1:d<=_dLo?2:3;if(nl==_lod)return;_lod=nl;if(_hi)_hi.enabled=nl==0;if(_mid)_mid.enabled=nl==1;if(_lo)_lo.enabled=nl==2;}
    }
}
