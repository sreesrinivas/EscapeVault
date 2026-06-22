using UnityEngine;
namespace EchoVault.Core
{
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }
        [SerializeField] private float _comboWindow=5f;
        [SerializeField] private int   _comboMax=4;
        private int   _score, _alerts, _combo=1;
        private float _comboTimer;
        public int TotalScore => _score;
        public int AlertCount => _alerts;
        private void Awake(){ if(Instance!=null&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); ServiceLocator.Instance?.Register(this); }
        private void Update(){ if(_comboTimer>0f){_comboTimer-=Time.deltaTime; if(_comboTimer<=0f){_combo=1; Publish();}} }
        public void AddScore(int pts){ int gain=pts*_combo; _score+=gain; _comboTimer=_comboWindow; _combo=Mathf.Min(_combo+1,_comboMax); Publish(); Level.LevelManager.Instance?.AddScore(gain); }
        public void RegisterAlert(){ _alerts++; _combo=1; _comboTimer=0f; Patterns.EventBus.Publish(new Patterns.AlertCountChangedEvent{count=_alerts}); }
        public void Reset(){ _score=0; _alerts=0; _combo=1; _comboTimer=0f; }
        private void Publish()=>Patterns.EventBus.Publish(new Patterns.ScoreChangedEvent{score=_score,combo=_combo});
    }
}
