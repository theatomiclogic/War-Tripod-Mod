// Editor-side stand-in for Unturned's vanilla component (same namespace, class and fields). Never ships.
using UnityEngine; using UnityEngine.Events;
namespace SDG.Unturned
{
    public class VehicleGearshiftEventHook : MonoBehaviour { public int GearNumber; public UnityEvent OnGearEntered; public UnityEvent OnGearExited; public bool AuthorityOnly; public bool InvokeWhenInitialized; }
}
