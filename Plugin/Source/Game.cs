using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace WarTripod
{
    /// asset ids, the shape of the machine and the few private parts of the game that are needed
    public static class Game
    {
        public const ushort AiId = 61340, PilotId = 61341, FxRay = 61344, FxShieldHit = 61347, FxGrab = 61348, FxFlash = 61349;
        public static readonly Guid AiGuid = Key("ai"), PilotGuid = Key("pilot"), BeamGuid = Key("Tripod_Beam");
        static Guid Key(string k) { using (var m = System.Security.Cryptography.MD5.Create()) return new Guid(m.ComputeHash(System.Text.Encoding.UTF8.GetBytes("wartripod_plugin/" + k))); }

        // attack animations: see TripodPlug.cs in the Unity project
        public const byte Sweep = 0, Aimed = 1, Grab = 2, ShieldOff = 6, ShieldOn = 7, Call = 8;
        public const float FireLen = 3.2f, FireStart = 0.9f, StrikeAt = 0.45f, LiftAt = 0.85f, GrabLen = 2.9f;

        public const int Ground = RayMasks.GROUND | RayMasks.GROUND2 | RayMasks.ENVIRONMENT, Built = RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.STRUCTURE | RayMasks.BARRICADE;
        /// what hides a player, and what stops a shot
        public const int Wall = Ground | Built, BeamStop = Wall | RayMasks.VEHICLE | RayMasks.RESOURCE, Floor = Ground | RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.STRUCTURE;
        public const int Steppable = RayMasks.LARGE | RayMasks.MEDIUM | RayMasks.SMALL | RayMasks.STRUCTURE | RayMasks.BARRICADE | RayMasks.RESOURCE | RayMasks.VEHICLE | RayMasks.CLIP | RayMasks.NAVMESH /* invisible blockers in and around buildings; the edge of the map is checked in Machine.Go */;

        // ---- the bubble: an egg round hull and legs
        static readonly Vector3 BubC = new Vector3(0, 21, 0), BubR = new Vector3(17, 29, 22);
        static Vector3 Unit(Transform t, Vector3 world) { var p = Quaternion.Inverse(t.rotation) * (world - t.position) - BubC; return new Vector3(p.x / BubR.x, p.y / BubR.y, p.z / BubR.z); }
        public static bool Inside(Transform t, Vector3 world) { return Unit(t, world).sqrMagnitude < 1; }
        /// where a line enters the bubble from outside, or -1
        public static float Enter(Transform t, Vector3 from, Vector3 dir)
        {
            Vector3 o = Unit(t, from), d = Unit(t, from + dir) - o; float a = d.sqrMagnitude, b = Vector3.Dot(o, d), c = o.sqrMagnitude - 1; if (c <= 0) return -1; float q = b * b - a * c; if (q < 0) return -1; float s = (-b - Mathf.Sqrt(q)) / a; return s < 0 ? -1 : s;
        }
        public static Vector3 Surface(Transform t, Vector3 towards, out Vector3 normal)
        {
            var u = Unit(t, towards); if (u.sqrMagnitude < 0.0001f) u = Vector3.up; u = u.normalized; normal = t.rotation * new Vector3(u.x / BubR.x, u.y / BubR.y, u.z / BubR.z).normalized; return t.position + t.rotation * (BubC + Vector3.Scale(u, BubR));
        }
        public static Vector3 GroundAt(Vector3 p) { RaycastHit h; if (Physics.Raycast(new Vector3(p.x, p.y + 4, p.z), Vector3.down, out h, 400, Floor, QueryTriggerInteraction.Ignore)) return h.point; return new Vector3(p.x, LevelGround.getHeight(p), p.z); }

        // ---- private parts of Animal and AnimalManager
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static FieldInfo F(Type t, string n) { var f = t.GetField(n, Any); if (f == null) throw new MissingFieldException(t.Name, n); return f; }
        static readonly FieldInfo target = F(typeof(Animal), "<target>k__BackingField"), fleeing = F(typeof(Animal), "_isFleeing"), wandering = F(typeof(Animal), "isWandering"), lastWander = F(typeof(Animal), "lastWander"), health = F(typeof(Animal), "health");
        static readonly MethodInfo ticking = typeof(Animal).GetMethod("updateTicking", Any);
        static readonly ClientStaticMethod<ushort, byte> attack = (ClientStaticMethod<ushort, byte>)F(typeof(AnimalManager), "SendAnimalAttack").GetValue(null);
        static readonly ClientStaticMethod<uint> horn = (ClientStaticMethod<uint>)F(typeof(VehicleManager), "SendVehicleHorn").GetValue(null);
        static readonly FieldInfo walk = F(typeof(AnimalAsset), "_speedWalk"), run = F(typeof(AnimalAsset), "_speedRun");

        public static void Check() { if (ticking == null) throw new MissingMethodException("Animal.updateTicking"); }
        /// between these two the game keeps changing between the walk and the run animation, and the machine jitters
        public static void Speeds(AnimalAsset a, float w, float r) { walk.SetValue(a, w > 4.2f ? 3.8f : w); run.SetValue(a, Mathf.Max(r, 13)); }
        public static void Walk(Animal a, Vector3 to, bool fast) { target.SetValue(a, to); fleeing.SetValue(a, fast); wandering.SetValue(a, !fast); lastWander.SetValue(a, Time.timeAsDouble); ticking.Invoke(a, null); }
        public static void Stand(Animal a) { target.SetValue(a, a.transform.position + a.transform.forward * .3f /* its own place would be no direction at all */); lastWander.SetValue(a, Time.timeAsDouble); }
        public static void Health(Animal a, int h) { health.SetValue(a, (ushort)Mathf.Clamp(h, 1, 65000)); }
        /// the game sends these unreliably; a lost one would leave a player with the wrong picture
        public static void Play(Animal a, byte variant) { attack.InvokeAndLoopback(ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), a.index, variant); }
        public static void PlayFor(Animal a, byte variant, ITransportConnection to) { attack.Invoke(ENetReliability.Reliable, to, a.index, variant); }
        public static void Horn(Animal a) { Play(a, Call); }
        public static void Horn(InteractableVehicle v) { horn.InvokeAndLoopback(ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), v.instanceID); }

        // ---- effects and explosions
        public static void Fx(EffectAsset fx, Vector3 at, Quaternion rot, Vector3 scale, float range) { if (fx == null) return; var p = new TriggerEffectParameters(fx) { position = at, scale = scale, relevantDistance = range, reliable = true }; p.SetRotation(rot); EffectManager.triggerEffect(p); }
        public static void Fx(ushort id, Vector3 at, Quaternion rot, float range) { Fx(Assets.find(EAssetType.EFFECT, id) as EffectAsset, at, rot, Vector3.one, range); }
        /// above zero while a tripod's own weapon goes off: its shield does not count that
        public static int Own;
        public static void Burn(Vector3 at, TripodConfig c)
        {
            var e = new ExplosionParameters(at, c.AimedRadius, EDeathCause.BURNING, CSteamID.Nil) { damageType = EExplosionDamageType.ZOMBIE_ELECTRIC /* the only kinds that also hurt players on PvE servers are the zombie ones */, playImpactEffect = false, penetrateBuildables = false, playerDamage = c.AimedPlayerDamage, zombieDamage = c.ZombieDamage, animalDamage = 300, vehicleDamage = c.AimedVehicleDamage, barricadeDamage = c.AimedBuildingDamage, structureDamage = c.AimedBuildingDamage, resourceDamage = c.AimedBuildingDamage, objectDamage = c.AimedBuildingDamage, damageOrigin = EDamageOrigin.ExplosionSpawnerComponent, alertRadius = 40 };
            List<EPlayerKill> k; Own++; try { DamageTool.explode(e, out k); } finally { Own--; }
        }
        public static Transform Find(Transform t, string n) { return t.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == n); }
        public static void Kill(Player p) { EPlayerKill k; p.life.askDamage(byte.MaxValue, Vector3.down, EDeathCause.ANIMAL, ELimb.SPINE, CSteamID.Nil, out k, false, ERagdollEffect.None, false, true); }
    }

    /// follows a rocket or grenade, so the plugin knows where it went off
    public class Shell : MonoBehaviour
    {
        public static readonly List<Shell> All = new List<Shell>();
        public Vector3 At, Start; public CSteamID Owner; public float Animal, Vehicle, Radius; bool gone;
        public static void Track(GameObject g)
        {
            var r = g.GetComponentInChildren<SDG.Unturned.Rocket>(); var n = g.GetComponentInChildren<Grenade>(); if (r == null && n == null) return; var s = (r != null ? r.gameObject : n.gameObject).AddComponent<Shell>(); s.At = s.Start = s.transform.position; All.Add(s);
            if (r != null) { s.Owner = r.killer; s.Animal = r.animalDamage; s.Vehicle = r.vehicleDamage; s.Radius = r.range; } else { s.Owner = n.killer; s.Animal = n.animalDamage; s.Vehicle = n.vehicleDamage; s.Radius = n.range; }
        }
        void FixedUpdate() { At = transform.position; }
        void OnDestroy() { if (gone) return; gone = true; All.Remove(this); }
        /// the shell that is going off right now, if it is one of ours
        public static Shell Nearest(Vector3 centre, float reach) { Shell best = null; float d = reach * reach; foreach (var s in All) { if (s == null) continue; float q = (s.At - centre).sqrMagnitude; if (q < d) { d = q; best = s; } } return best; }
    }
}
