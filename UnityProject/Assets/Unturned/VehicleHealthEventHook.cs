// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
using UnityEngine;
using UnityEngine.Events;

namespace SDG.Unturned
{
    [AddComponentMenu("Unturned/Vehicle Health Event Hook")]
    public class VehicleHealthEventHook : MonoBehaviour
    {
        public int TargetHealth;
        public ENPCLogicType ComparisonType;
        public UnityEvent OnConditionMet;
        public UnityEvent OnConditionUnmet;
        public bool AuthorityOnly;
        public bool InvokeWhenInitialized;
    }
}
