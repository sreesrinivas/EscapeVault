using UnityEngine;
namespace EchoVault.Utilities
{
    public class NoiseDebugVisualizer : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField] private bool _show=true;
        private void OnDrawGizmos()
        { if(!_show||!Application.isPlaying)return; if(Audio.AudioManager.Instance==null)return;
          foreach(var e in Audio.AudioManager.Instance.GetActiveEvents())
          { Gizmos.color=new Color(1,1-e.intensity,0,.4f); Gizmos.DrawWireSphere(e.origin,e.intensity*8f); Gizmos.DrawSphere(e.origin,.15f);
            UnityEditor.Handles.Label(e.origin+Vector3.up*.5f,$"{e.sourceTag}[{e.intensity:F2}]"); } }
#endif
    }
}
