// ============================================================
//  QAValidator.cs  -  EchoVault.Debugging
//  13 automated scene checks. Right-click -> Run All QA Checks
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EchoVault.Debugging
{
    public class QAValidator : MonoBehaviour
    {
        [Serializable]
        public class TestResult
        {
            public string name;
            public bool   passed;
            public string message;
        }

        private List<TestResult> _results = new List<TestResult>();

        [ContextMenu("Run All QA Checks")]
        public void RunAll()
        {
            _results.Clear();

            Check("GameManager exists",             () => Core.GameManager.Instance    != null);
            Check("UIManager exists",               () => Core.UIManager.Instance      != null);
            Check("AudioManager exists",            () => Audio.AudioManager.Instance  != null);
            Check("LevelManager exists",            () => Level.LevelManager.Instance  != null);
            Check("SaveDataManager exists",         () => Core.SaveDataManager.Instance!= null);
            Check("Player tag set",                 () => GameObject.FindGameObjectWithTag("Player") != null);
            Check("Player has CharacterController", PlayerHasCC);
            Check("Player has PlayerHealth",        PlayerHasHealth);
            Check("Guards on NavMesh",              GuardsOnNavMesh);
            Check("At least one LevelExit",         () => FindObjectOfType<Level.LevelExit>()  != null);
            Check("At least one CheckPoint",        () => FindObjectOfType<Level.CheckPoint>() != null);
            Check("EchoPulse present",              () => FindObjectOfType<Player.EchoPulse>() != null);
            Check("No missing scripts",             NoMissingScripts);

            int pass = 0;
            foreach (var r in _results)
            {
                string icon = r.passed ? "[PASS]" : "[FAIL]";
                UnityEngine.Debug.Log(icon + " " + r.name + ": " + r.message);
                if (r.passed) pass++;
            }
            UnityEngine.Debug.Log("QA TOTAL: " + pass + "/" + _results.Count + " passed");
        }

        private void Check(string name, Func<bool> test)
        {
            bool   passed;
            string msg;
            try   { passed = test(); msg = passed ? "OK" : "FAILED"; }
            catch (Exception e) { passed = false; msg = e.Message; }
            _results.Add(new TestResult { name = name, passed = passed, message = msg });
        }

        private static bool PlayerHasCC()
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            return p != null && p.GetComponent<CharacterController>() != null;
        }

        private static bool PlayerHasHealth()
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            return p != null && p.GetComponent<Player.PlayerHealth>() != null;
        }

        private static bool GuardsOnNavMesh()
        {
            var guards = FindObjectsOfType<AI.GuardAIOptimized>();
            if (guards.Length == 0) return true;
            foreach (var g in guards)
            {
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(g.transform.position, out hit, 1f, NavMesh.AllAreas))
                    return false;
            }
            return true;
        }

        private static bool NoMissingScripts()
        {
            bool ok = true;
            foreach (var go in FindObjectsOfType<GameObject>())
            {
                foreach (var c in go.GetComponents<Component>())
                {
                    if (c == null)
                    {
                        UnityEngine.Debug.LogWarning("Missing script on: " + go.name);
                        ok = false;
                    }
                }
            }
            return ok;
        }
    }
}
