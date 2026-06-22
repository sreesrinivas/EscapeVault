using System.Collections.Generic; using UnityEngine;
namespace EchoVault.Level
{
    [CreateAssetMenu(fileName="LevelConfig",menuName="EchoVault/LevelConfig")]
    public class LevelConfig : ScriptableObject
    {
        public int    levelIndex;
        public string levelName;
        [TextArea(2,4)] public string description;
        public string sceneAddress;
        public List<string> primaryObjectives=new();
        public List<string> optionalObjectives=new();
        public float threeStarTime=120f;
        public int   threeStarAlerts=0;
    }
}
