using System; using System.Collections.Generic; using UnityEngine;
namespace EchoVault.Core
{
    public class ServiceLocator : MonoBehaviour
    {
        public static ServiceLocator Instance { get; private set; }
        private readonly Dictionary<Type, object> _s = new();
        private void Awake()
        { if(_s!=null&&Instance!=null&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); }
        public void Register<T>(T svc) where T:class { _s[typeof(T)]=svc; }
        public T Get<T>() where T:class { _s.TryGetValue(typeof(T),out var v); return v as T; }
        public bool Has<T>() where T:class => _s.ContainsKey(typeof(T));
        public void Unregister<T>() where T:class => _s.Remove(typeof(T));
    }
}
