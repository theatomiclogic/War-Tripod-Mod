// Editor-side stand-in for Unturned's vanilla component (same namespace, class and fields). Never ships.
using UnityEngine; using UnityEngine.Events;
namespace SDG.Unturned
{
    public class DestroyEventHook : MonoBehaviour { public bool AuthorityOnly; public UnityEvent OnDestroyed; void OnDestroy() { if (OnDestroyed != null) OnDestroyed.Invoke(); } }
}
