// ============================================================
//  SceneAutoBuilder.cs  -  EchoVault Setup  (Editor only)
//  Right-click component -> Build Prototype Level
// ============================================================
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;

namespace EchoVault.Setup
{
    public class SceneAutoBuilder : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int     _guardCount  = 3;
        [SerializeField] private Vector3 _playerSpawn = new Vector3(0f, 1f, 0f);

        [ContextMenu("Build Prototype Level")]
        public void Build()
        {
            MakeGround();
            MakeWalls();
            MakeCrates();
            MakeCollectibles();
            MakeCheckpointAndExit();
            MakePlayer();
            MakeGuards();

            UnityEngine.Debug.Log("[SceneBuilder] Done. Bake NavMesh: Window > AI > Navigation > Bake");
            EditorUtility.DisplayDialog("EchoVault",
                "Scene built!\n\n1. Window > AI > Navigation > Bake NavMesh\n2. Press Play", "OK");
        }

        private void MakeGround()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Ground"; g.tag = "Ground";
            g.transform.localScale = new Vector3(5f, 1f, 5f);
        }

        private void MakeWalls()
        {
            Wall("Wall_N", new Vector3(0,1.5f, 25), new Vector3(50,3,1));
            Wall("Wall_S", new Vector3(0,1.5f,-25), new Vector3(50,3,1));
            Wall("Wall_E", new Vector3( 25,1.5f,0), new Vector3(1,3,50));
            Wall("Wall_W", new Vector3(-25,1.5f,0), new Vector3(1,3,50));
        }

        private static void Wall(string name, Vector3 pos, Vector3 scale)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name; w.tag = "Metal";
            w.transform.position   = pos;
            w.transform.localScale = scale;
            GameObjectUtility.SetStaticEditorFlags(w, StaticEditorFlags.ContributeGI);
        }

        private void MakeCrates()
        {
            string[] names = {"Crate_0","Crate_1","Crate_2","Crate_3","Crate_4","Crate_5","Crate_6","Crate_7"};
            Vector3[] positions = {
                new Vector3(-10,1,-10), new Vector3(10,1,-10),
                new Vector3(-10,1, 10), new Vector3(10,1, 10),
                new Vector3(  0,1, -8), new Vector3(-5,1,  6),
                new Vector3(  5,1,  6), new Vector3( 0,1,-15)
            };
            for (int i = 0; i < names.Length; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = names[i]; c.tag = "Metal";
                c.transform.position   = positions[i];
                c.transform.localScale = Vector3.one * 2f;
            }
        }

        private void MakeCollectibles()
        {
            Vector3[] chips = {
                new Vector3(-8,0.5f,0), new Vector3(8,0.5f,0),
                new Vector3(0,0.5f,-5), new Vector3(-15,0.5f,8),
                new Vector3(15,0.5f,8), new Vector3(0,0.5f,15)
            };
            for (int i = 0; i < chips.Length; i++)
            {
                var r = new GameObject("DataChip_" + i);
                r.transform.position = chips[i];
                var sc = r.AddComponent<SphereCollider>();
                sc.isTrigger = true; sc.radius = 0.6f;
                r.AddComponent<Items.CollectibleItem>();
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.transform.SetParent(r.transform);
                vis.transform.localPosition = new Vector3(0, 0.4f, 0);
                vis.transform.localScale = Vector3.one * 0.35f;
                Object.DestroyImmediate(vis.GetComponent<Collider>());
            }
        }

        private void MakeCheckpointAndExit()
        {
            var cp = new GameObject("CheckPoint");
            cp.transform.position = new Vector3(0, 0, 8);
            var cbc = cp.AddComponent<BoxCollider>(); cbc.isTrigger = true; cbc.size = new Vector3(3,2,1);
            cp.AddComponent<Level.CheckPoint>();

            var ex = new GameObject("LevelExit");
            ex.transform.position = new Vector3(0, 0, 22);
            var ebc = ex.AddComponent<BoxCollider>(); ebc.isTrigger = true; ebc.size = new Vector3(5,2.5f,2);
            ex.AddComponent<Level.LevelExit>();
        }

        private void MakePlayer()
        {
            var p = new GameObject("Player"); p.tag = "Player";
            p.transform.position = _playerSpawn;
            var cc = p.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=0.35f; cc.center=new Vector3(0,0.9f,0);
            p.AddComponent<Player.PlayerController>();
            p.AddComponent<Player.PlayerHealth>();
            p.AddComponent<AudioSource>();
            p.AddComponent<Player.EchoPulse>();
            var vis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            vis.transform.SetParent(p.transform); vis.transform.localPosition=new Vector3(0,0.9f,0); vis.transform.localScale=new Vector3(0.7f,0.9f,0.7f);
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            var camGO = new GameObject("Camera"); camGO.transform.SetParent(p.transform);
            camGO.transform.localPosition=new Vector3(0,1.6f,-4.5f); camGO.transform.localEulerAngles=new Vector3(12,0,0);
            camGO.AddComponent<Camera>(); camGO.AddComponent<AudioListener>();
        }

        private void MakeGuards()
        {
            for (int i = 0; i < _guardCount; i++)
            {
                var g = new GameObject("Guard_" + i);
                g.transform.position = new Vector3(i * 8f - 8f, 0, 0);
                var nav = g.AddComponent<NavMeshAgent>();
                nav.radius=0.4f; nav.height=1.8f; nav.speed=2.2f; nav.angularSpeed=200f;
                g.AddComponent<Animator>();
                g.AddComponent<AI.GuardAIOptimized>();
                var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                cap.transform.SetParent(g.transform); cap.transform.localPosition=new Vector3(0,0.9f,0);
                cap.transform.localScale=new Vector3(0.7f,0.9f,0.7f);
                Object.DestroyImmediate(cap.GetComponent<Collider>());
            }
        }
    }
}
#endif
