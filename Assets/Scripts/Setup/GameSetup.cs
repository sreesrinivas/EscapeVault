// ============================================================
//  GameSetup.cs  -  EchoVault Setup  (Week 4 Final - Fixed)
//
//  FIX: Guards (NavMeshAgent) were being created BEFORE the
//  NavMesh was baked, causing "no valid NavMesh" errors and
//  guards that could never move. Build order is now:
//    1. Core managers
//    2. Level geometry (ground, walls, crates, items, player)
//    3. Bake NavMesh  <-- must happen before guards exist
//    4. Guards (NavMeshAgent components)
//    5. UI
//    6. Start game
// ============================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace EchoVault.Setup
{
    public class GameSetup : MonoBehaviour
    {
        private void Awake()
        {
            if (Core.GameManager.Instance != null) return;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(Initialize());
        }

        private IEnumerator Initialize()
        {
            // 1. Core singletons
            Spawn<Core.ServiceLocator>("ServiceLocator");
            yield return null;
            Spawn<Core.SaveDataManager>("SaveDataManager");
            Spawn<Audio.AudioManager>("AudioManager");
            Spawn<Audio.SFXPlayer>("SFXPlayer");
            Spawn<Core.ScoreManager>("ScoreManager");
            Spawn<Core.UIManager>("UIManager");
            var baker = Spawn<Optimization.RuntimeNavMeshBaker>("NavMeshBaker");
            Spawn<Optimization.PoolManager>("PoolManager");
            Spawn<Optimization.NoiseJobSystem>("NoiseJobSystem");
            Spawn<Level.LevelManager>("LevelManager");
            Spawn<Diagnostics.PerformanceProfiler>("Profiler");
            yield return null;

            var bugLogGO = new GameObject("BugLogger");
            Object.DontDestroyOnLoad(bugLogGO);
            bugLogGO.AddComponent<Debugging.BugLogger>();

            Spawn<Core.GameManager>("GameManager");
            yield return null;

            // 2. Build level GEOMETRY ONLY (no guards yet!)
            BuildGeometry();
            yield return null;

            // 3. Bake NavMesh - MUST happen before guards spawn
            bool bakeDone = false;
            baker.BakeForCurrentLevel(() => bakeDone = true);
            while (!bakeDone) yield return null;

            // 4. NOW it's safe to create guards (NavMesh exists)
            BuildGuards();
            yield return null;

            // 5. UI
            BuildUI();
            yield return null;

            // 6. Start
            Core.GameManager.Instance?.OnLevelLoaded();
            UnityEngine.Debug.Log("[GameSetup] Done - game running! WASD to move, mouse to look, Q for Echo Pulse.");
        }

        private static T Spawn<T>(string name) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            Object.DontDestroyOnLoad(go);
            return go.AddComponent<T>();
        }

        // ── Geometry (everything EXCEPT guards) ────────────────
        private void BuildGeometry()
        {
            var lightGO = new GameObject("Sun");
            var lt = lightGO.AddComponent<Light>();
            lt.type = LightType.Directional;
            lt.intensity = 0.9f;
            lt.color = new Color(0.95f, 0.9f, 0.85f);
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var ground = MakeBox("Ground", new Vector3(0, 0, 0), new Vector3(50, 0.2f, 50),
                new Color(0.22f, 0.22f, 0.25f));
            ground.tag = "Ground";

            MakeBox("Wall_N", new Vector3(0, 1.5f,  25.1f), new Vector3(50.2f, 3f, 0.2f), new Color(0.15f,0.15f,0.18f)).tag = "Metal";
            MakeBox("Wall_S", new Vector3(0, 1.5f, -25.1f), new Vector3(50.2f, 3f, 0.2f), new Color(0.15f,0.15f,0.18f)).tag = "Metal";
            MakeBox("Wall_E", new Vector3( 25.1f, 1.5f, 0), new Vector3(0.2f, 3f, 50.2f), new Color(0.15f,0.15f,0.18f)).tag = "Metal";
            MakeBox("Wall_W", new Vector3(-25.1f, 1.5f, 0), new Vector3(0.2f, 3f, 50.2f), new Color(0.15f,0.15f,0.18f)).tag = "Metal";

            Color crate = new Color(0.38f, 0.28f, 0.18f);
            MakeBox("Crate_0", new Vector3(-10, 1f, -10), new Vector3(2,2,2), crate).tag = "Metal";
            MakeBox("Crate_1", new Vector3( 10, 1f, -10), new Vector3(2,2,2), crate).tag = "Metal";
            MakeBox("Crate_2", new Vector3(-10, 1f,  10), new Vector3(2,2,2), crate).tag = "Metal";
            MakeBox("Crate_3", new Vector3( 10, 1f,  10), new Vector3(2,2,2), crate).tag = "Metal";
            MakeBox("Crate_4", new Vector3(  0, 1f,  -8), new Vector3(4,2,1), crate).tag = "Metal";
            MakeBox("Crate_5", new Vector3( -5, 1f,   6), new Vector3(2,2,3), crate).tag = "Metal";
            MakeBox("Crate_6", new Vector3(  5, 1f,   6), new Vector3(2,2,3), crate).tag = "Metal";
            MakeBox("Crate_7", new Vector3(  0, 1f, -15), new Vector3(5,2,2), crate).tag = "Metal";

            MakeCollectible("Chip_0", new Vector3(-8,  0.5f,  0));
            MakeCollectible("Chip_1", new Vector3( 8,  0.5f,  0));
            MakeCollectible("Chip_2", new Vector3( 0,  0.5f, -5));
            MakeCollectible("Chip_3", new Vector3(-15, 0.5f,  8));
            MakeCollectible("Chip_4", new Vector3( 15, 0.5f,  8));
            MakeCollectible("Chip_5", new Vector3(  0, 0.5f, 15));

            MakeCheckpoint(new Vector3(0, 0.1f, 8));
            MakeExit(new Vector3(0, 0.1f, 21));
            MakePlayer(new Vector3(0, 0.2f, -18));

            UnityEngine.Debug.Log("[GameSetup] Geometry built.");
        }

        // ── Guards (created AFTER NavMesh bake) ────────────────
        private void BuildGuards()
        {
            MakeGuard("Guard_0", new Vector3(-12, 0.1f, -2),
                new[]{ new Vector3(-12,0.1f,-2), new Vector3(-12,0.1f,10), new Vector3(-4,0.1f,10) });
            MakeGuard("Guard_1", new Vector3( 12, 0.1f, -2),
                new[]{ new Vector3(12,0.1f,-2), new Vector3(12,0.1f,10), new Vector3(4,0.1f,10) });
            MakeGuard("Guard_2", new Vector3(  0, 0.1f,  3),
                new[]{ new Vector3(0,0.1f,3), new Vector3(-8,0.1f,3), new Vector3(-8,0.1f,-6), new Vector3(8,0.1f,-6) });

            UnityEngine.Debug.Log("[GameSetup] Guards spawned on baked NavMesh.");
        }

        // ── Primitive factories ────────────────────────────────
        private static GameObject MakeBox(string name, Vector3 pos, Vector3 scale, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position   = pos;
            go.transform.localScale = scale;
            ApplyColor(go, col);
            return go;
        }

        private static void MakeCollectible(string name, Vector3 pos)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            var sc = root.AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = 0.6f;
            root.AddComponent<Items.CollectibleItem>();

            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            vis.name = "Vis"; vis.transform.SetParent(root.transform);
            vis.transform.localPosition = new Vector3(0, 0.4f, 0);
            vis.transform.localScale = Vector3.one * 0.35f;
            Object.Destroy(vis.GetComponent<Collider>());
            ApplyColor(vis, new Color(0f, 0.85f, 1f));
        }

        private static void MakeCheckpoint(Vector3 pos)
        {
            var root = new GameObject("CheckPoint");
            root.transform.position = pos;
            var bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = new Vector3(4f, 2f, 1f);
            root.AddComponent<Level.CheckPoint>();

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vis.transform.SetParent(root.transform);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = new Vector3(0.3f, 1f, 0.3f);
            Object.Destroy(vis.GetComponent<Collider>());
            ApplyColor(vis, Color.grey);
        }

        private static void MakeExit(Vector3 pos)
        {
            var root = new GameObject("LevelExit");
            root.transform.position = pos;
            var bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = new Vector3(6f, 2.5f, 2f);
            root.AddComponent<Level.LevelExit>();

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.transform.SetParent(root.transform);
            pad.transform.localPosition = Vector3.zero;
            pad.transform.localScale = new Vector3(6f, 0.05f, 2f);
            Object.Destroy(pad.GetComponent<Collider>());
            ApplyColor(pad, new Color(0f, 1f, 0.3f, 0.8f));
        }

        private static void MakePlayer(Vector3 pos)
        {
            var p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = pos;

            var cc = p.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);

            var pc = p.AddComponent<Player.PlayerController>();
            p.AddComponent<Player.PlayerHealth>();
            p.AddComponent<AudioSource>();
            p.AddComponent<Player.EchoPulse>();

            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cap.transform.SetParent(p.transform);
            cap.transform.localPosition = new Vector3(0, 0.9f, 0);
            cap.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.Destroy(cap.GetComponent<Collider>());
            ApplyColor(cap, new Color(0.2f, 0.5f, 1f));

            var camGO = new GameObject("Camera");
            camGO.transform.SetParent(p.transform);
            camGO.transform.localPosition    = new Vector3(0, 1.6f, 0f);
            camGO.transform.localEulerAngles = Vector3.zero;
            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.05f;
            camGO.AddComponent<AudioListener>();

            SetPrivateField(pc, "_cam", camGO.transform);
        }

        private static void MakeGuard(string name, Vector3 pos, Vector3[] wps)
        {
            var root = new GameObject(name);
            root.transform.position = pos;

            var nav = root.AddComponent<NavMeshAgent>();
            nav.radius = 0.4f; nav.height = 1.8f;
            nav.speed = 2.2f; nav.angularSpeed = 200f; nav.acceleration = 8f;
            nav.stoppingDistance = 0.5f;

            root.AddComponent<Animator>();
            var guard = root.AddComponent<AI.GuardAIOptimized>();

            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cap.transform.SetParent(root.transform);
            cap.transform.localPosition = new Vector3(0, 0.9f, 0);
            cap.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.Destroy(cap.GetComponent<Collider>());
            ApplyColor(cap, new Color(0.85f, 0.2f, 0.2f));

            var wpList = new List<Transform>();
            for (int i = 0; i < wps.Length; i++)
            {
                var wp = new GameObject(name + "_WP" + i);
                wp.transform.position = wps[i];
                wp.transform.SetParent(root.transform);
                wpList.Add(wp.transform);
            }
            SetPrivateField(guard, "_waypoints", wpList);

            var mask = LayerMask.GetMask("Default");
            SetPrivateField(guard, "_obsMask", (LayerMask)mask);
        }

        private static void BuildUI() => MakeUI();

        private static void MakeUI()
        {
            var canvasGO = new GameObject("GameCanvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGO.AddComponent<GraphicRaycaster>();

            var scoreTxt = MakeText(canvasGO, "ScoreTxt", "SCORE  0",
                new Vector2(-400, -40), new Vector2(300, 50), 22, TextAnchor.UpperLeft);
            var timerTxt = MakeText(canvasGO, "TimerTxt", "00:00",
                new Vector2(0, -40), new Vector2(180, 50), 22, TextAnchor.UpperCenter);
            var alertTxt = MakeText(canvasGO, "AlertTxt", "ALERTS  0",
                new Vector2(400, -40), new Vector2(300, 50), 22, TextAnchor.UpperRight);

            var barBG = new GameObject("EchoBG");
            barBG.transform.SetParent(canvasGO.transform, false);
            var barRect = barBG.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0, 60f);
            barRect.sizeDelta = new Vector2(220f, 18f);
            barBG.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.8f);

            var barFill = new GameObject("EchoFill");
            barFill.transform.SetParent(barBG.transform, false);
            var fillRT = barFill.AddComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero; fillRT.offsetMax = Vector2.zero;
            barFill.AddComponent<Image>().color = new Color(0f, 0.85f, 1f);

            var slider = barBG.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
            slider.interactable = false;

            MakeText(canvasGO, "EchoLabel", "ECHO PULSE [Q]",
                new Vector2(0, 44f), new Vector2(220, 24), 13, TextAnchor.LowerCenter);
            MakeText(canvasGO, "Controls", "WASD Move | Mouse Look | Ctrl Crouch | Shift Sprint | Esc Pause",
                new Vector2(0, 24f), new Vector2(900, 24), 12, TextAnchor.LowerCenter);

            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            var ui = Core.UIManager.Instance;
            if (ui != null)
            {
                SetPrivateField(ui, "_scoreText", scoreTxt);
                SetPrivateField(ui, "_timerText", timerTxt);
                SetPrivateField(ui, "_alertText",  alertTxt);
                SetPrivateField(ui, "_echoSlider", slider);
            }
        }

        private static Text MakeText(GameObject canvas, string name, string txt,
            Vector2 aPos, Vector2 size, int fontSize, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(canvas.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = aPos;
            rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.text = txt;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.color = Color.white;
            t.alignment = anchor;
            t.fontStyle = FontStyle.Bold;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            return t;
        }

        private static void ApplyColor(GameObject go, Color col)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Diffuse");
            var mat = new Material(shader);
            mat.color = col;
            r.material = mat;
        }

        private static void SetPrivateField(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            var f = obj.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(obj, value);
        }
    }
}
