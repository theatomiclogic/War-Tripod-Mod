// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
// Only the inspector-relevant fields and the UnityEvent-callable method are mirrored.
using UnityEngine;

namespace SDG.Unturned
{
    public class Grenade : MonoBehaviour
    {
        public float range;
        public float playerDamage;
        public float zombieDamage;
        public float animalDamage;
        public float barricadeDamage;
        public float structureDamage;
        public float vehicleDamage;
        public float resourceDamage;
        public float objectDamage;
        public ushort explosion;
        public float fuseLength = 2.5f;
        public float explosionLaunchSpeed;
        public bool shouldDestroySelf = true;

        public void Explode() { }
    }
}
