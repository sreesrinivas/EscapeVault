using UnityEngine;
namespace EchoVault.Level
{
    public class LevelExit : MonoBehaviour
    {
        [SerializeField] private Renderer _ind;
        [SerializeField] private Color _lockedCol=Color.red,_openCol=Color.green;
        [SerializeField] private ParticleSystem _vfx;
        [SerializeField] private bool _startLocked=false;
        private bool _locked;
        private void Start(){ _locked=_startLocked; UpdateVis(); }
        private void OnTriggerEnter(Collider o){ if(!o.CompareTag("Player"))return; if(_locked){UnityEngine.Debug.Log("[Exit] Locked!");return;} LevelManager.Instance?.ExitLevel(); }
        public void Unlock(){ _locked=false; UpdateVis(); if(_vfx)_vfx.Play(); }
        void UpdateVis(){ if(_ind)_ind.material.color=_locked?_lockedCol:_openCol; }
    }
}
