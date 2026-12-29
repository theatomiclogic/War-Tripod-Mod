// Editor-side stand-in for Unturned's vanilla component (same namespace, class and fields). Never ships.
using UnityEngine;
namespace SDG.Unturned
{
    public enum EDeathCause { BLEEDING, BONES, FREEZING, BURNING, FOOD, WATER, GUN, MELEE, ZOMBIE, ANIMAL, SUICIDE, KILL, INFECTION, PUNCH, BREATH, ROADKILL, VEHICLE, GRENADE, SHRED, LANDMINE, ARENA, MISSILE, CHARGE, SPLASH, SENTRY, ACID, BOULDER, BURNER, SPIT, SPARK }
    public enum EExplosionDamageType { CONVENTIONAL, ZOMBIE_ACID, ZOMBIE_FIRE, ZOMBIE_ELECTRIC }
    public class ExplosionSpawner : MonoBehaviour
    {
        public float DamageRadius; public EDeathCause Cause = EDeathCause.GRENADE; public EExplosionDamageType DamageType; public float AlertRadiusOverride = -1f; public bool PlayImpactEffects = true; public bool PenetrateBuildables = true;
        public float PlayerDamage; public float ZombieDamage; public float AnimalDamage; public float BarricadeDamage; public float StructureDamage; public float VehicleDamage; public float ResourceDamage; public float ObjectDamage; public float LaunchSpeed;
        public static System.Action<ExplosionSpawner> Preview; public void Explode() { if (Preview != null) Preview(this); }
    }
}
