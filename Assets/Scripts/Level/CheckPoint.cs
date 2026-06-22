using UnityEngine;
namespace EchoVault.Level
{
    public class CheckPoint : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _vfx;
        [SerializeField] private Renderer _ind;
        [SerializeField] private Color _activeCol=Color.cyan;
        private bool _done;
        private void OnTriggerEnter(Collider o)
        { if(_done||!o.CompareTag("Player"))return; _done=true; LevelManager.Instance?.SetCheckpoint(transform.position);
          Patterns.EventBus.Publish(new Patterns.CheckpointReachedEvent{position=transform.position});
          if(_vfx)_vfx.Play(); if(_ind)_ind.material.color=_activeCol; }
    }
}
