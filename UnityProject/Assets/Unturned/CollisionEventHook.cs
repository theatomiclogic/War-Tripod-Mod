// Editor-side stand-in for Unturned's component of the same name (same namespace, class and serialized fields).
using UnityEngine; using UnityEngine.Events;
namespace SDG.Unturned
{
    public class CollisionEventHook : MonoBehaviour
    {
        public UnityEvent OnPlayerEnter; public UnityEvent OnPlayerExit; public UnityEvent OnFirstPlayerEnter; public UnityEvent OnAllPlayersExit;
        void OnTriggerEnter(Collider o) { if (o != null && o.CompareTag("Player")) OnPlayerEnter.Invoke(); }
        void OnTriggerExit(Collider o) { if (o != null && o.CompareTag("Player")) OnPlayerExit.Invoke(); }
    }
}
