// ============================================================
//  ObjectPool.cs  -  EchoVault Optimization
//  Generic object pool - eliminates Instantiate/Destroy GC.
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace EchoVault.Optimization
{
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    public class ObjectPool<T> where T : Component, IPoolable
    {
        private readonly T         _prefab;
        private readonly Transform _root;
        private readonly Stack<T>  _inactive = new Stack<T>();
        private readonly List<T>   _active   = new List<T>();
        private readonly int       _max;

        public int ActiveCount   => _active.Count;
        public int InactiveCount => _inactive.Count;
        public int TotalCount    => _active.Count + _inactive.Count;

        public ObjectPool(T prefab, Transform root, int initialSize = 8, int max = 64)
        {
            _prefab = prefab;
            _root   = root;
            _max    = max;
            for (int i = 0; i < initialSize; i++)
                _inactive.Push(Create());
        }

        public T Spawn(Vector3 position, Quaternion rotation)
        {
            T item;
            if (_inactive.Count > 0)
                item = _inactive.Pop();
            else if (TotalCount < _max)
                item = Create();
            else
                return null;

            item.transform.position = position;
            item.transform.rotation = rotation;
            item.gameObject.SetActive(true);
            item.OnSpawn();
            _active.Add(item);
            return item;
        }

        public void Despawn(T item)
        {
            if (item == null || !_active.Contains(item)) return;
            item.OnDespawn();
            item.gameObject.SetActive(false);
            item.transform.SetParent(_root);
            _active.Remove(item);
            _inactive.Push(item);
        }

        public void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                Despawn(_active[i]);
        }

        private T Create()
        {
            T obj = Object.Instantiate(_prefab, _root);
            obj.gameObject.SetActive(false);
            return obj;
        }
    }

    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    [RequireComponent(typeof(ParticleSystem))]
    public class PoolableVFX : MonoBehaviour, IPoolable
    {
        private ParticleSystem _ps;
        [SerializeField] private float _life = 2f;

        private void Awake() => _ps = GetComponent<ParticleSystem>();

        public void OnSpawn()
        {
            _ps.Clear();
            _ps.Play();
        }

        public void OnDespawn()
        {
            _ps.Stop();
            StopAllCoroutines();
        }
    }
}
