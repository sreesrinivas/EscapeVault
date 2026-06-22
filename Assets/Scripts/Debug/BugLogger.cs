// ============================================================
//  BugLogger.cs  -  EchoVault.Debugging
//  Captures Unity errors/warnings and saves to JSON on quit.
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EchoVault.Debugging
{
    [Serializable]
    public class BugEntry
    {
        public string time;
        public string type;
        public string message;
        public string stackTrace;
        public string scene;
    }

    [Serializable]
    public class BugLogWrapper { public List<BugEntry> entries; }

    public class BugLogger : MonoBehaviour
    {
        public static BugLogger Instance { get; private set; }

        [SerializeField] private int _max = 200;

        private readonly List<BugEntry> _log = new List<BugEntry>();
        private string _path;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _path = Path.Combine(Application.persistentDataPath, "buglog.json");
            Application.logMessageReceived += OnLog;
        }

        private void OnDestroy() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string msg, string st, LogType t)
        {
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Warning) return;
            _log.Add(new BugEntry
            {
                time       = DateTime.Now.ToString("HH:mm:ss"),
                type       = t.ToString(),
                message    = msg,
                stackTrace = st,
                scene      = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            });
            if (_log.Count > _max) _log.RemoveAt(0);
        }

        public void SaveLog()
        {
            try
            {
                File.WriteAllText(_path, JsonUtility.ToJson(new BugLogWrapper { entries = _log }, true));
                UnityEngine.Debug.Log("[BugLogger] Saved " + _log.Count + " entries.");
            }
            catch (Exception e) { UnityEngine.Debug.LogError("[BugLogger] " + e.Message); }
        }

        public List<BugEntry> GetLog() => _log;
        public void Clear() => _log.Clear();
        private void OnApplicationQuit() => SaveLog();
    }
}
