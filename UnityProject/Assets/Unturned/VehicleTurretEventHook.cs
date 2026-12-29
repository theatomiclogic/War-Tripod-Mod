// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
using UnityEngine;
using UnityEngine.Events;

namespace SDG.Unturned
{
    [AddComponentMenu("Unturned/Vehicle Turret Event Hook")]
    public class VehicleTurretEventHook : MonoBehaviour
    {
        public UnityEvent OnShotFired;
        public UnityEvent OnReloadingStarted;
        public UnityEvent OnChamberingStarted;
        public UnityEvent OnAimingStarted;
        public UnityEvent OnAimingStopped;
        public UnityEvent OnAimingStarted_Local;
        public UnityEvent OnAimingStopped_Local;
        public UnityEvent OnInspectingAttachmentsStarted_Local;
        public UnityEvent OnInspectingAttachmentsStopped_Local;
        public UnityEvent OnPassengerAdded;
        public UnityEvent OnPassengerRemoved;
        public UnityEvent OnLocalPassengerAdded;
        public UnityEvent OnLocalPassengerRemoved;
    }
}
