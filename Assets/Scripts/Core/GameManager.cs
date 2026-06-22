// ============================================================
//  GameManager.cs  -  EchoVault Core  (Week 4 Final)
//  FIX: Added Escape-key pause toggle + cursor lock/unlock
//  (previously nothing handled Escape or cursor state).
// ============================================================
using UnityEngine;
using UnityEngine.Events;

namespace EchoVault.Core
{
    public enum GameState { MainMenu, Loading, Playing, Paused, GameOver, Victory }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private float _gameOverDelay = 2.5f;
        public UnityEvent<GameState> OnStateChanged = new UnityEvent<GameState>();

        private GameState _state = GameState.MainMenu;
        public  GameState CurrentState => _state;

        private int   _lvlIdx;
        private float _timer;
        private bool  _timerOn;
        private bool  _goFired;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Instance?.Register(this);
        }

        private void Update()
        {
            if (_timerOn && _state == GameState.Playing)
                _timer += Time.deltaTime;

            // FIX: Escape now actually does something
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_state == GameState.Playing) PauseGame();
                else if (_state == GameState.Paused) ResumeGame();
            }
        }

        public void StartGame(int lvl = 0)
        {
            _lvlIdx = lvl; _goFired = false;
            Time.timeScale = 1f;
            To(GameState.Loading);
            Patterns.EventBus.Publish(new Patterns.LoadLevelEvent { index = _lvlIdx });
        }

        public void OnLevelLoaded()
        {
            _timer = 0f; _timerOn = true; _goFired = false;
            Time.timeScale = 1f;
            Player.PlayerController.LockCursor(true);
            To(GameState.Playing);
        }

        public void PauseGame()
        {
            if (_state != GameState.Playing) return;
            Time.timeScale = 0f;
            Player.PlayerController.LockCursor(false);
            To(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (_state != GameState.Paused) return;
            Time.timeScale = 1f;
            Player.PlayerController.LockCursor(true);
            To(GameState.Playing);
        }

        public void RestartLevel()
        {
            _goFired = false;
            Time.timeScale = 1f;
            To(GameState.Loading);
            Patterns.EventBus.Publish(new Patterns.LoadLevelEvent { index = _lvlIdx });
        }

        public void LoadNextLevel()
        {
            _lvlIdx++; _goFired = false;
            Time.timeScale = 1f;
            To(GameState.Loading);
            Patterns.EventBus.Publish(new Patterns.LoadLevelEvent { index = _lvlIdx });
        }

        public void TriggerGameOver()
        {
            if (_goFired) return;
            _goFired = true;
            _timerOn = false;
            Player.PlayerController.LockCursor(false);
            To(GameState.GameOver);
            Invoke(nameof(RestartLevel), _gameOverDelay);
        }

        public void TriggerVictory(int score, int alerts)
        {
            if (_state == GameState.Victory) return;
            _timerOn = false;
            Player.PlayerController.LockCursor(false);
            To(GameState.Victory);

            int stars = CalcStars(_timer, alerts, score);
            int prev  = SaveDataManager.Instance?.GetLevelStars(_lvlIdx) ?? 0;
            SaveDataManager.Instance?.SetLevelStars(_lvlIdx, Mathf.Max(stars, prev));
            SaveDataManager.Instance?.Save();

            Patterns.EventBus.Publish(new Patterns.VictoryEvent { stars = stars, time = _timer, score = score });
        }

        public float GetTimer() => _timer;
        public int   GetLevel() => _lvlIdx;

        private void To(GameState s)
        {
            _state = s;
            OnStateChanged?.Invoke(s);
        }

        private int CalcStars(float t, int a, int s)
        {
            if (a == 0 && t < 120f) return 3;
            if (a <= 2 && t < 240f) return 2;
            return 1;
        }
    }
}
