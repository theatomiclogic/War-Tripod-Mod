// Editor-side stand-in for Unturned's vanilla component (same namespace, class and fields). Never ships.
using UnityEngine; using UnityEngine.Events;
namespace SDG.Unturned
{
    public class ActivationEventHook : MonoBehaviour { public UnityEvent OnEnabled; public UnityEvent OnDisabled; void OnEnable() { if (OnEnabled != null) OnEnabled.Invoke(); } void OnDisable() { if (OnDisabled != null) OnDisabled.Invoke(); } }
}
