using System.Collections.Generic; using UnityEngine;
namespace EchoVault.Audio
{
    public class SFXPlayer : MonoBehaviour
    {
        public static SFXPlayer Instance{get;private set;}
        [SerializeField] private int _poolSize=12;
        private Queue<AudioSource> _pool=new();
        private void Awake()
        { if(Instance!=null&&Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject);
          for(int i=0;i<_poolSize;i++){var g=new GameObject($"SFX_{i}");g.transform.SetParent(transform);var a=g.AddComponent<AudioSource>();a.playOnAwake=false;_pool.Enqueue(a);} }
        public void Play(AudioClip clip,Vector3 pos,float vol=1f,float pitch=1f)
        { if(!clip||_pool.Count==0)return; var s=_pool.Dequeue(); s.transform.position=pos; s.volume=vol; s.pitch=pitch; s.PlayOneShot(clip); StartCoroutine(Return(s,clip.length+.1f)); }
        System.Collections.IEnumerator Return(AudioSource s,float t){yield return new WaitForSeconds(t);_pool.Enqueue(s);}
    }
}
