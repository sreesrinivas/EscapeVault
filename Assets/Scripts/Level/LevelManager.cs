using System.Collections; using System.Collections.Generic; using UnityEngine; using UnityEngine.SceneManagement;
namespace EchoVault.Level
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance{get;private set;}
        [SerializeField] private List<LevelConfig> _cfgs=new();
        private string _loaded=""; private int _alerts,_score; private Vector3 _cpPos; private bool _hasCp;
        private void Awake(){ if(Instance!=null&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); Core.ServiceLocator.Instance?.Register(this); }
        private void OnEnable() =>Patterns.EventBus.Subscribe<Patterns.LoadLevelEvent>(OnLoad);
        private void OnDisable()=>Patterns.EventBus.Unsubscribe<Patterns.LoadLevelEvent>(OnLoad);
        private void OnLoad(Patterns.LoadLevelEvent e)=>LoadLevel(e.index);
        public void LoadLevel(int i){ if(i<0||i>=_cfgs.Count){UnityEngine.Debug.LogError($"[LevelMgr] Bad index {i}");return;} StartCoroutine(Load(_cfgs[i])); }
        IEnumerator Load(LevelConfig c)
        { _alerts=0;_score=0;_hasCp=false;
          if(!string.IsNullOrEmpty(_loaded)){var u=SceneManager.UnloadSceneAsync(_loaded);while(!u.isDone)yield return null;}
          var l=SceneManager.LoadSceneAsync(c.sceneAddress,LoadSceneMode.Additive);
          while(!l.isDone){Core.UIManager.Instance?.UpdateLoadingProgress(l.progress);yield return null;}
          _loaded=c.sceneAddress;
          Optimization.RuntimeNavMeshBaker.Instance?.BakeForCurrentLevel();
          Core.GameManager.Instance?.OnLevelLoaded(); }
        public void RegisterAlert(){ _alerts++; Patterns.EventBus.Publish(new Patterns.AlertCountChangedEvent{count=_alerts}); }
        public void AddScore(int p){ _score+=p; }
        public void SetCheckpoint(Vector3 p){_cpPos=p;_hasCp=true;}
        public Vector3 GetCheckpointPosition()=>_hasCp?_cpPos:Vector3.zero;
        public void ExitLevel()=>Core.GameManager.Instance?.TriggerVictory(_score,_alerts);
        public int GetAlerts()=>_alerts; public int GetScore()=>_score;
    }
}
