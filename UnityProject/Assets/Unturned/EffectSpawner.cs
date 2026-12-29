// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
using UnityEngine;
using UnityEngine.Events;

namespace SDG.Unturned
{
    [AddComponentMenu("Unturned/Effect Spawner")]
    public class EffectSpawner : MonoBehaviour
    {
        public string DefaultEffectAssetGuid;
        public bool AuthorityOnly;
        public bool Reliable;
        public Transform OverrideTransform;
        public float OverrideRelevantDistance;

        /// editor preview only (this file never ships): lets the demo scene show the effect
        public static System.Action<string, Vector3> Preview;
        public void SpawnDefaultEffect() { SpawnEffect(DefaultEffectAssetGuid); }
        public void SpawnEffect(string guid) { if (Preview != null) Preview(guid, (OverrideTransform == null ? transform : OverrideTransform).position); }
    }
}
