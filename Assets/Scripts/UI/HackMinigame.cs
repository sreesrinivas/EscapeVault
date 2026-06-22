using System.Collections; using System.Collections.Generic; using UnityEngine; using UnityEngine.Events;
namespace EchoVault.UI
{
    public enum TileType{Straight,Corner,T_Shape,Cross}
    [System.Serializable] public class WireTile{public TileType type;public int rot;public bool powered,isSource,isTarget;}
    public class HackMinigame : MonoBehaviour
    {
        public static HackMinigame Instance{get;private set;}
        [SerializeField] private int   _size=4;
        [SerializeField] private float _timeLimit=30f;
        [SerializeField] private GameObject _panel;
        [SerializeField] private UnityEngine.UI.Text _timerTxt,_resultTxt;
        public UnityEvent OnSuccess=new(),OnFail=new();
        private WireTile[,] _g; private float _t; private bool _active,_solved;
        private Vector2Int _src,_tgt;
        private static readonly Dictionary<TileType,bool[]> _ports=new(){
          {TileType.Straight,new[]{true,false,true,false}},{TileType.Corner,new[]{true,true,false,false}},
          {TileType.T_Shape,new[]{true,true,false,true}},{TileType.Cross,new[]{true,true,true,true}}};
        private void Awake(){if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}Instance=this;}
        public void StartHack(System.Action onOk,System.Action onFail){if(_active)return;_active=true;_solved=false;_t=_timeLimit;Gen();if(_panel)_panel.SetActive(true);StartCoroutine(Run(onOk,onFail));}
        void Gen()
        { _g=new WireTile[_size,_size]; _src=new Vector2Int(0,_size/2); _tgt=new Vector2Int(_size-1,_size/2);
          for(int x=0;x<_size;x++)for(int y=0;y<_size;y++)_g[x,y]=new WireTile{type=(TileType)Random.Range(0,4),rot=Random.Range(0,4)*90,isSource=(x==_src.x&&y==_src.y),isTarget=(x==_tgt.x&&y==_tgt.y)};
          _g[_src.x,_src.y].type=TileType.Cross; _g[_tgt.x,_tgt.y].type=TileType.Cross; }
        public void RotateTile(int x,int y){if(!_active||_solved)return;_g[x,y].rot=(_g[x,y].rot+90)%360;Propagate();_solved=_g[_tgt.x,_tgt.y].powered;}
        void Propagate()
        { for(int x=0;x<_size;x++)for(int y=0;y<_size;y++)_g[x,y].powered=false;
          var q=new Queue<Vector2Int>(); _g[_src.x,_src.y].powered=true; q.Enqueue(_src);
          Vector2Int[] d={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left}; int[]op={2,3,0,1};
          while(q.Count>0){var c=q.Dequeue();var cp=Ports(_g[c.x,c.y]);
            for(int i=0;i<4;i++){if(!cp[i])continue;var n=c+d[i];if(n.x<0||n.x>=_size||n.y<0||n.y>=_size)continue;var nt=_g[n.x,n.y];if(nt.powered)continue;var np=Ports(nt);if(!np[op[i]])continue;_g[n.x,n.y].powered=true;q.Enqueue(n);}} }
        bool[] Ports(WireTile t){ var b=_ports[t.type]; int s=(t.rot/90)%4; var r=new bool[4]; for(int i=0;i<4;i++)r[(i+s)%4]=b[i]; return r; }
        IEnumerator Run(System.Action ok,System.Action fail)
        { Propagate();
          while(_t>0&&!_solved){_t-=Time.deltaTime;if(_timerTxt)_timerTxt.text=$"{Mathf.CeilToInt(_t)}s";yield return null;}
          _active=false;
          if(_solved){if(_resultTxt)_resultTxt.text="ACCESS GRANTED";OnSuccess?.Invoke();ok?.Invoke();}
          else{if(_resultTxt)_resultTxt.text="HACK FAILED";Audio.AudioManager.Instance?.EmitNoise(transform.position,.5f,"","Alarm");OnFail?.Invoke();fail?.Invoke();}
          yield return new WaitForSeconds(1.5f);if(_panel)_panel.SetActive(false); }
    }
}
