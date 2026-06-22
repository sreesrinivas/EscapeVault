using System; using System.Collections.Generic; using UnityEngine;
namespace EchoVault.Patterns
{
    public struct GuardAlertEvent        { public Vector3 position; public string guardName; }
    public struct PlayerDetectedEvent    { public Vector3 playerPos; }
    public struct ItemCollectedEvent     { public int score; public string itemType; }
    public struct VictoryEvent           { public int stars; public float time; public int score; }
    public struct GameOverEvent          { }
    public struct EchoPulseFiredEvent    { public Vector3 origin; public float radius; }
    public struct CheckpointReachedEvent { public Vector3 position; }
    public struct LoadLevelEvent         { public int index; }
    public struct HealthChangedEvent     { public int current; public int max; }
    public struct AlertCountChangedEvent { public int count; }
    public struct ScoreChangedEvent      { public int score; public int combo; }
    public struct HackSuccessEvent       { public Vector3 position; }

    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _h = new();
        public static void Subscribe<T>(Action<T> a) where T : struct
        { var k=typeof(T); if(!_h.TryGetValue(k,out var l)){l=new List<Delegate>();_h[k]=l;} if(!l.Contains(a))l.Add(a); }
        public static void Unsubscribe<T>(Action<T> a) where T:struct { if(_h.TryGetValue(typeof(T),out var l))l.Remove(a); }
        public static void Publish<T>(T e) where T:struct
        { if(!_h.TryGetValue(typeof(T),out var l))return; for(int i=l.Count-1;i>=0;i--)if(l[i] is Action<T> a)a.Invoke(e); }
        public static void Clear() => _h.Clear();
    }
}
