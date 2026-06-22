// ============================================================
//  UIManager.cs  -  EchoVault Core  (Week 4 Final)
//  HUD + screen management. Fields can be set from Inspector
//  OR wired at runtime by GameSetup.cs.
// ============================================================
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EchoVault.Core
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD Elements")]
        [SerializeField] private Text   _scoreText;
        [SerializeField] private Text   _timerText;
        [SerializeField] private Text   _alertText;
        [SerializeField] private Slider _echoSlider;

        [Header("Screen Panels (optional)")]
        [SerializeField] private GameObject _hudScreen;
        [SerializeField] private GameObject _pauseScreen;
        [SerializeField] private GameObject _loadingScreen;
        [SerializeField] private GameObject _gameOverScreen;
        [SerializeField] private GameObject _victoryScreen;
        [SerializeField] private GameObject _mainMenuScreen;

        private readonly StringBuilder _sb = new StringBuilder(32);
        private GameState _lastState = (GameState)(-1);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Instance?.Register(this);
        }

        private void OnEnable()
        {
            Patterns.EventBus.Subscribe<Patterns.ScoreChangedEvent>(OnScore);
            Patterns.EventBus.Subscribe<Patterns.AlertCountChangedEvent>(OnAlert);
            Patterns.EventBus.Subscribe<Patterns.HealthChangedEvent>(OnHealth);
            Patterns.EventBus.Subscribe<Patterns.VictoryEvent>(OnVictory);
        }

        private void OnDisable()
        {
            Patterns.EventBus.Unsubscribe<Patterns.ScoreChangedEvent>(OnScore);
            Patterns.EventBus.Unsubscribe<Patterns.AlertCountChangedEvent>(OnAlert);
            Patterns.EventBus.Unsubscribe<Patterns.HealthChangedEvent>(OnHealth);
            Patterns.EventBus.Unsubscribe<Patterns.VictoryEvent>(OnVictory);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged.AddListener(OnState);
        }

        private void Update()
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing) return;

            float t = GameManager.Instance.GetTimer();
            _sb.Clear();
            int m = (int)(t / 60f);
            int s = (int)(t % 60f);
            _sb.Append(m < 10 ? "0" : ""); _sb.Append(m);
            _sb.Append(':');
            _sb.Append(s < 10 ? "0" : ""); _sb.Append(s);
            if (_timerText != null) _timerText.text = _sb.ToString();
        }

        // ── Event handlers ─────────────────────────────────────
        private void OnScore(Patterns.ScoreChangedEvent e)
        {
            if (_scoreText != null) _scoreText.text = "SCORE  " + e.score.ToString("N0");
        }

        private void OnAlert(Patterns.AlertCountChangedEvent e)
        {
            if (_alertText == null) return;
            _alertText.text  = "ALERTS  " + e.count;
            _alertText.color = e.count > 0 ? Color.red : Color.white;
        }

        private void OnHealth(Patterns.HealthChangedEvent e)
        {
            // Health hearts handled by GameSetup/UI if present
        }

        private void OnVictory(Patterns.VictoryEvent e)
        {
            UnityEngine.Debug.Log("[UIManager] Victory! Stars: " + e.stars + "  Time: " + e.time.ToString("F1") + "s");
        }

        // ── Public update methods (called by GameSetup wiring) ──
        public void UpdateScore(int s)
        {
            if (_scoreText != null) _scoreText.text = "SCORE  " + s.ToString("N0");
        }

        public void UpdateAlertCount(int n)
        {
            if (_alertText == null) return;
            _alertText.text  = "ALERTS  " + n;
            _alertText.color = n > 0 ? Color.red : Color.white;
        }

        public void UpdateEchoCooldown(float ratio)
        {
            if (_echoSlider != null) _echoSlider.value = 1f - ratio;
        }

        public void UpdateLoadingProgress(float p)
        {
            // loading bar if assigned
        }

        // ── Game state screen switching ────────────────────────
        private void OnState(GameState s)
        {
            if (s == _lastState) return;
            _lastState = s;
            Show(_hudScreen,      s == GameState.Playing);
            Show(_pauseScreen,    s == GameState.Paused);
            Show(_loadingScreen,  s == GameState.Loading);
            Show(_gameOverScreen, s == GameState.GameOver);
            Show(_victoryScreen,  s == GameState.Victory);
            Show(_mainMenuScreen, s == GameState.MainMenu);
        }

        private static void Show(GameObject go, bool on)
        {
            if (go != null) go.SetActive(on);
        }

        // ── Button callbacks ───────────────────────────────────
        public void OnPlayClicked()    => GameManager.Instance?.StartGame();
        public void OnResumeClicked()  => GameManager.Instance?.ResumeGame();
        public void OnRestartClicked() => GameManager.Instance?.RestartLevel();
        public void OnNextClicked()    => GameManager.Instance?.LoadNextLevel();
        public void OnPauseClicked()   => GameManager.Instance?.PauseGame();
        public void OnQuitClicked()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
