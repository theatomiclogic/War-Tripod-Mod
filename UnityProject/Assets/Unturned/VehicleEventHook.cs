// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
using UnityEngine;
using UnityEngine.Events;

namespace SDG.Unturned
{
    [AddComponentMenu("Unturned/Vehicle Event Hook")]
    public class VehicleEventHook : MonoBehaviour
    {
        public UnityEvent OnDriverAdded;
        public UnityEvent OnDriverRemoved;
        public UnityEvent OnLocalDriverAdded;
        public UnityEvent OnLocalDriverRemoved;
        public UnityEvent OnLocalPassengerAdded;
        public UnityEvent OnLocalPassengerRemoved;
        public UnityEvent OnLocked;
        public UnityEvent OnUnlocked;
        public UnityEvent OnHornUsed;
        public UnityEvent OnExploded;
        public UnityEvent OnPaintColorChanged;
        public UnityEvent OnSirensActivated;
        public UnityEvent OnSirensDeactivated;
        public UnityEvent OnBlimpActivated;
        public UnityEvent OnBlimpDeactivated;
        public UnityEvent OnHeadlightsActivated;
        public UnityEvent OnHeadlightsDeactivated;
        public UnityEvent OnFirstSpawned;
    }
}
