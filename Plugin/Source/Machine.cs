using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace WarTripod
{
    /// one AI tripod: shield, senses, walking, weapons, captives
    public class Machine : MonoBehaviour
    {
        public class Captive { public Player P; public CSteamID Id; public float Since; public int Returned; }
        public static readonly List<Machine> All = new List<Machine>();

        public Animal A; public float Power; public bool Up = true, Alive, Ready; public readonly Captive[] Held = new Captive[4]; public Player Target; public string Doing = "rising";
        public readonly Dictionary<CSteamID, float> Harm = new Dictionary<CSteamID, float>();
        TripodPlugin P; TripodConfig C; Transform live, tipR, tipL; Transform[] cells; Collider[] parts; CharacterController cc; Vector3 home, goal, seenAt; bool busy, hasGoal, lingers;
        float born, senseAt, guardAt, attackAt, sawAt = -999, chaseEnd = -999, calmAt = -999, noGrab = -999, hitAt = -999, downAt, rippleAt, seen = -999, lastContact, stuckAt; Vector3 stuckPos; CSteamID lastHit; Player foe;
        static readonly Vector3[] Reach = { new Vector3(6.2f, 0, 6.2f), new Vector3(-6.2f, 0, 6.2f), new Vector3(6.2f, 0, -6.2f), new Vector3(-6.2f, 0, -6.2f) };
        static readonly float[] Corner = { 45, -45, 135, -135 };
        Vector3 Pos { get { return transform.position; } }
        float Now { get { return Time.realtimeSinceStartup; } }

        public static Machine Attach(TripodPlugin p, Animal a)
        {
            var m = a.gameObject.AddComponent<Machine>(); m.P = p; m.C = p.Conf; m.A = a; m.live = a.transform.Find("Character/Live"); m.tipR = Game.Find(Game.Find(a.transform, "gun_R"), "Tip"); m.tipL = Game.Find(Game.Find(a.transform, "gun_L"), "Tip"); m.cells = Enumerable.Range(0, 4).Select(i => Game.Find(a.transform, "Cell_" + i)).ToArray();
            m.parts = a.GetComponentsInChildren<Collider>(true).Where(c => c.name == "Hood" || c.name == "Hull" || c.name == "Leg").ToArray(); m.cc = a.GetComponent<CharacterController>(); m.Arm(); All.Add(m); m.Begin(); return m;
        }
        void OnDestroy() { All.Remove(this); }
        /// the harm of rays, feet and fall lives in the model; the numbers come from the settings
        void Arm()
        {
            foreach (var e in A.GetComponentsInChildren<ExplosionSpawner>(true))
            {
                e.ZombieDamage = C.ZombieDamage; if (e.name == "Heat") { e.PlayerDamage = C.SweepPlayerDamage; e.VehicleDamage = C.SweepVehicleDamage; e.BarricadeDamage = e.StructureDamage = e.ObjectDamage = e.ResourceDamage = C.SweepBuildingDamage; }
                else if (e.name == "Blow") { e.PlayerDamage = C.StompPlayerDamage; e.VehicleDamage = C.StompVehicleDamage; } else if (e.name == "Fall") e.PlayerDamage = C.FallPlayerDamage;
            }
        }
        void Begin()
        {
            StopAllCoroutines(); Stride(); Alive = true; Ready = false; Up = true; busy = hasGoal = lingers = false; Power = Mathf.Max(1, C.ShieldPower); Game.Health(A, C.BodyHealth); Harm.Clear(); Target = null; born = lastContact = Now; home = Pos; Doing = "rising"; seen = hitAt = sawAt = chaseEnd = calmAt = noGrab = -999; foe = null; lastHit = CSteamID.Nil;
            // the game would bring a dead one back at the same spot by itself: that is decided here
            if (A.pack != null) { A.pack.animals.Remove(A); if (A.pack.animals.Count == 0) AnimalManager.packs.Remove(A.pack); A.pack = null; }
        }

        void Update()
        {
            if (P == null) return; if (A.isDead) { if (Alive) Fallen(); return; } if (!Alive) Begin();
            if (!Ready) { Game.Stand(A); if (live.gameObject.activeInHierarchy) { Ready = true; Doing = "patrol"; attackAt = Now + 3; } return; }
            if (Now > guardAt) { guardAt = Now + .2f; Surface(); Guard(); }
            Shield();
            if (Now > senseAt) { senseAt = Now + .5f; Sense(); }
            if (busy) { Game.Stand(A); return; }
            if (Target != null) Hunt(); else Wander();
        }

        // ---------------- shield
        void Shield()
        {
            if (Up) { if (Power < C.ShieldPower && Now - hitAt > C.ShieldRegenAfterSeconds) Power = Mathf.Min(C.ShieldPower, Power + C.ShieldRegenPerSecond * Time.deltaTime); }
            else if (C.ShieldReturnsAfterSeconds > 0 && Now - downAt > C.ShieldReturnsAfterSeconds && !busy) { Up = true; Power = C.ShieldPower * .5f; Game.Play(A, Game.ShieldOn); Flash(); }
        }
        void Flash() { Game.Fx(Game.FxFlash, Pos, transform.rotation, 900); }
        /// a hit on the force field from outside; at is where it struck
        public void Absorb(float amount, CSteamID who, Vector3 at)
        {
            if (!Ready || !Alive || !Up || amount <= 0) return; Count(who, amount); hitAt = Now;
            if (Now > rippleAt) { rippleAt = Now + .08f; Vector3 n; var s = Game.Surface(transform, at, out n); Game.Fx(Game.FxShieldHit, s, Quaternion.LookRotation(n), 500); }
            if (C.ShieldNeverFails) return; Power -= amount; if (Power > 0) return;
            Power = 0; Up = false; downAt = Now; Flash(); Game.Play(A, Game.ShieldOff); if (C.Announce) P.Tell("shield_down", P.Place(Pos));
        }
        /// a hit on the machine itself
        public void Wound(float amount, CSteamID who, Vector3 push)
        {
            if (!Ready || !Alive || amount <= 0) return; Count(who, amount); EPlayerKill kill; uint xp; A.askDamage((ushort)Mathf.Clamp(Mathf.CeilToInt(amount), 1, 65000), push.normalized * 10, out kill, out xp, true, false);
        }
        void Count(CSteamID who, float amount)
        {
            if (who == CSteamID.Nil) return; float had; Harm.TryGetValue(who, out had); Harm[who] = had + amount; lastHit = who; lastContact = Now;
            var p = PlayerTool.getPlayer(who); if (p == null || p.life.isDead || Holds(p)) return; Provoked(p); if (Target == null) { Target = p; seen = Now; } if (Target == p) seenAt = p.transform.position;
        }
        /// shot at: it goes for the shooter, tries to grab him first and then uses the rays
        void Provoked(Player p)
        {
            if (Now < calmAt || !P.Hunted(p)) return; bool foot = p.movement.getVehicle() == null, grab = foot && C.Tentacles && C.GrabShooterFirstSeconds > 0 && Held.Any(h => h == null);
            foe = p; Target = p; seen = Now; chaseEnd = grab ? Now + C.GrabShooterFirstSeconds : -999; calmAt = Now + (grab ? C.GrabShooterFirstSeconds : 0) + 15; if (!grab) attackAt = Mathf.Min(attackAt, Now);
        }
        /// after the shooter with the tentacles, rays held back
        bool Chasing { get { return Now < chaseEnd && foe != null && Target == foe && !foe.life.isDead && foe.movement.getVehicle() == null && Held.Any(h => h == null); } }
        public bool Spares(Player p) { return Alive && p == Target && (Chasing || Doing == "tentacle"); }
        /// a bullet as the server saw it leave the gun. The game itself drops hits on animals more than 16 m from their feet, and this one is 38 m tall
        public bool Bullet(Vector3 from, Vector3 dir, float range, float damage, CSteamID who)
        {
            if (!Ready || !Alive || (Pos + Vector3.up * 21 - from).sqrMagnitude > (range + 35) * (range + 35)) return false; RaycastHit w; float wall = Physics.Raycast(from, dir, out w, range, Game.Wall, QueryTriggerInteraction.Ignore) ? w.distance : range;
            if (Up && !Game.Inside(transform, from)) { float d = Game.Enter(transform, from, dir); if (d < 0 || d > wall) return false; Absorb(damage, who, from + dir * d); return true; }
            Collider best = null; float near = wall; foreach (var c in parts) { RaycastHit h; if (c != null && c.enabled && c.Raycast(new Ray(from, dir), out h, near)) { near = h.distance; best = c; } } if (best == null) return false; Wound(damage * (best.name == "Leg" ? C.LegDamage : 1), who, dir); return true;
        }
        /// distance from a point to the metal
        public float BodyDistance(Vector3 p) { float d = 999; foreach (var c in parts) if (c != null) d = Mathf.Min(d, Vector3.Distance(c.ClosestPoint(p), p)); return d; }

        // ---------------- senses
        public bool Holds(Player p) { return Held.Any(h => h != null && h.P == p); }
        void Sense()
        {
            Player best = null; bool eyeOnFoe = false; float score = 999; var eye = Pos + transform.rotation * new Vector3(0, 36, 6);
            foreach (var sp in Provider.clients)
            {
                var p = sp.player; if (p == null || p.life.isDead || Holds(p) || !P.Hunted(p)) continue; var at = p.transform.position; float d = Flat(at - Pos).magnitude; if (d > C.SightDistance * 1.5f) continue; var v = p.movement.getVehicle(); if (v != null && v.asset != null && v.asset.GUID == Game.PilotGuid && !C.AttackPilotedTripods) continue;
                float k = v != null ? 1.5f : p.stance.stance == EPlayerStance.PRONE ? .35f : p.stance.stance == EPlayerStance.CROUCH ? .6f : 1; if (d > C.SightDistance * k) continue; var look = v != null ? at + Vector3.up * 1.5f : p.look.aim.position; if (Physics.Linecast(eye, look, Game.Wall, QueryTriggerInteraction.Ignore)) continue;
                if (p == foe) eyeOnFoe = true; float q = p == Target ? d * .7f : d; if (q < score) { score = q; best = p; }
            }
            bool chase = Chasing; if (chase && best != null && best != foe) best = eyeOnFoe ? foe : null;
            if (best != null) { bool news = Now - sawAt > 25; Target = best; seen = lastContact = Now; seenAt = best.transform.position; if (!news || chase || !C.HornOnSight) sawAt = Now; else if (!busy) { sawAt = Now; StartCoroutine(Horn()); } }
            else if (Target != null && (Now - seen > C.ForgetAfterSeconds || Target.life == null || Target.life.isDead || Holds(Target) || !P.Hunted(Target))) { Target = null; goal = seenAt; hasGoal = true; }
        }
        public void Hear(Player p, Vector3 at) { if (!Ready || !Alive || Target != null || !P.Hunted(p) || Holds(p) || Flat(at - Pos).magnitude > C.HearShotsDistance) return; goal = at; hasGoal = true; lastContact = Now; }

        // ---------------- walking
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        void Wander()
        {
            Doing = "patrol"; if (hasGoal && Flat(goal - Pos).magnitude < 14) hasGoal = false;
            if (!hasGoal) { for (int i = 0; i < 12 && !hasGoal; i++) { var p = home + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(C.PatrolRadius * .25f, C.PatrolRadius); p.y = LevelGround.getHeight(p); if (Level.checkSafeIncludingClipVolumes(p + Vector3.up) && Deep(p) < 12 && Flat(p - Pos).magnitude > 60) { goal = p; hasGoal = true; } } if (!hasGoal) { Game.Stand(A); return; } }
            Go(goal, false);
        }
        static float Deep(Vector3 p) { return SDG.Framework.Water.WaterUtility.isPointUnderwater(p + Vector3.up * 12) ? 99 : 0; }
        void Go(Vector3 to, bool fast)
        {
            var way = Flat(to - Pos); float d = way.magnitude; if (d < .8f) { Game.Stand(A); return; } var f = Flat(transform.forward); float off = Vector3.Angle(f, way);
            if (off > 50 && d < 25) { Face(way); return; }   // too close to walk round in a circle: turn on the spot
            // the game turns an animal by eight times the angle every second, so this small lead gives the wanted turning speed
            var dir = Vector3.RotateTowards(f, way, C.TurnDegreesPerSecond / 8 * Mathf.Deg2Rad, 0).normalized;
            if (Edge(dir)) { if (Target == null && Edge(way.normalized)) { goal = Pos + Quaternion.Euler(0, Random.Range(90, 270), 0) * way.normalized * 60; hasGoal = true; } Face(way); return; }
            Game.Walk(A, Pos + dir * Mathf.Clamp(d, 3, 30), fast && off < 60); Unstick();
        }
        /// the border of the map, or ground the map closes off
        bool Edge(Vector3 dir) { return C.StepsOverObstacles && Level.checkSafeIncludingClipVolumes(Pos + Vector3.up) && !Level.checkSafeIncludingClipVolumes(Pos + dir * 6 + Vector3.up); }
        float Face(Vector3 way)
        {
            Game.Stand(A); way = Flat(way); if (way.sqrMagnitude < .01f) return 0; transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0, transform.eulerAngles.y, 0), Quaternion.LookRotation(way), C.TurnDegreesPerSecond * Time.deltaTime); return Vector3.Angle(Flat(transform.forward), way);
        }
        /// only ground and cliffs stop it. Were trees and houses solid, the game would lift it up on them step by step
        void Stride() { cc.excludeLayers = C.StepsOverObstacles ? Game.Steppable : 0; }
        void Unstick()
        {
            if (Now < stuckAt) return; float went = Flat(Pos - stuckPos).magnitude; bool old = Now - stuckAt > 2; stuckAt = Now + 1; stuckPos = Pos; if (Target != null) return;
            // a cliff in the way, or a building as tall as its hull: go somewhere else
            if (!old && went < 1.5f || C.StepsOverObstacles && Physics.CheckSphere(Pos + transform.forward * 14 + Vector3.up * 34, 7, RayMasks.LARGE | Game.Built, QueryTriggerInteraction.Ignore)) { goal = Pos + Quaternion.Euler(0, Random.Range(70, 290), 0) * transform.forward * 60; hasGoal = true; }
        }
        /// objects do not carry it, so a hole in the terrain (a mine, a bunker) would swallow it
        void Surface() { if (!C.StepsOverObstacles) return; float y = LevelGround.getHeight(Pos); if (Pos.y < y - 2) { cc.enabled = false; transform.position = new Vector3(Pos.x, y + .2f, Pos.z); cc.enabled = true; } }

        // ---------------- hunting
        void Hunt()
        {
            Doing = "hunt"; var v = Target.movement.getVehicle(); bool sees = Now - seen < 1.2f; var at = sees ? Target.transform.position : seenAt; float d = Flat(at - Pos).magnitude; bool foot = v == null, room = C.Tentacles && Held.Any(h => h == null);
            if (Chasing) { Doing = "after the shooter"; if (sees && d < 13 && Mathf.Abs(at.y - Pos.y) < 7) { chaseEnd = -999; StartCoroutine(Take(Target)); return; } if (sees || d > 12) { Go(at, d > 17); return; } }
            bool tried = Target == foe && Now < noGrab;
            if (sees && Now > attackAt)
            {
                if (foot && room && (!tried || d < 3) && d < 13 && Mathf.Abs(at.y - Pos.y) < 7) { StartCoroutine(Take(Target)); return; }
                if (d < C.RayRange && (d > 9 || tried)) { bool aimed = !foot || d > 52 || d < 13 || Random.value < .55f; StartCoroutine(aimed ? Shoot(Target) : Mow(Target)); return; }
            }
            float keep = foot ? room ? 6 : 24 : 32; if (sees && d < keep) { if (d > 6) Face(at - Pos); else Game.Stand(A); return; } if (!sees && d < 12) { Game.Stand(A); return; } Go(at, d > 45);
        }
        IEnumerator Horn() { busy = true; Game.Horn(A); yield return new WaitForSeconds(4); busy = false; }
        IEnumerator Turn(Player p, float close, float most) { float end = Now + most; while (p != null && !p.life.isDead && Now < end && Face(p.transform.position - Pos) > close) yield return null; }
        /// both rays sweep the ground from 9 to 58 m in front of it
        IEnumerator Mow(Player p) { busy = true; Doing = "sweep"; yield return Turn(p, 3, 4); Game.Play(A, Game.Sweep); yield return new WaitForSeconds(Game.FireLen); attackAt = Now + C.SecondsBetweenAttacks; busy = false; }
        /// aimed shots at anything in range: people, cars, aircraft, other tripods
        IEnumerator Shoot(Player p)
        {
            busy = true; Doing = "aimed shot"; yield return Turn(p, 20, 5); if (p == null || p.life.isDead) { busy = false; yield break; }
            Game.Play(A, Game.Aimed); yield return new WaitForSeconds(Game.FireStart); int n = Mathf.Max(1, C.AimedShots); var beam = Assets.find(Game.BeamGuid) as EffectAsset;
            for (int i = 0; i < n && Alive; i++)
            {
                if (p != null && !p.life.isDead) { var car = p.movement.getVehicle(); var off = Random.insideUnitCircle * C.AimedSpread * (1 - i / (float)n); var at = (car != null ? car.transform.position + Vector3.up : p.transform.position + Vector3.up * .3f) + new Vector3(off.x, 0, off.y); Beam(tipR, at + transform.right * .6f, beam); Beam(tipL, at - transform.right * .6f, beam); }
                yield return new WaitForSeconds(Mathf.Min(.5f, (Game.FireLen - Game.FireStart - .1f) / n));
            }
            yield return new WaitForSeconds(.3f); attackAt = Now + C.SecondsBetweenAttacks; busy = false;
        }
        void Beam(Transform tip, Vector3 at, EffectAsset beam)
        {
            var from = tip.position; var dir = (at - from).normalized; float len = Vector3.Distance(at, from) + 4; RaycastHit h; if (Physics.Raycast(from, dir, out h, len, Game.BeamStop, QueryTriggerInteraction.Ignore)) len = h.distance; else len -= 4; var end = from + dir * len;
            Game.Fx(beam, from, Quaternion.LookRotation(dir), new Vector3(1, 1, len), 900); Game.Fx(Game.FxRay, end, Quaternion.LookRotation(Vector3.up), 700); Game.Burn(end - dir * .4f, C);
        }

        // ---------------- tentacles and baskets
        IEnumerator Take(Player p)
        {
            busy = true; Doing = "tentacle"; float end = Now + 3; int arm = -1; float off = 180;
            while (Now < end && p != null && !p.life.isDead)
            {
                var to = Flat(p.transform.position - Pos); if (to.magnitude > 15) break; float a = to.magnitude < 1.5f ? Corner[Free()] : Vector3.SignedAngle(Flat(transform.forward), to, Vector3.up); arm = -1; off = 180; for (int i = 0; i < 4; i++) if (Held[i] == null && Mathf.Abs(Mathf.DeltaAngle(a, Corner[i])) < Mathf.Abs(off)) { off = Mathf.DeltaAngle(Corner[i], a); arm = i; }
                if (Mathf.Abs(off) < 8 || arm < 0) break; Game.Stand(A); transform.Rotate(0, Mathf.Clamp(off, -1, 1) * C.TurnDegreesPerSecond * Time.deltaTime, 0); yield return null;
            }
            if (arm < 0) { attackAt = Now + 1; busy = false; yield break; }
            Game.Play(A, (byte)(Game.Grab + arm)); yield return new WaitForSeconds(Game.StrikeAt); var spot = transform.TransformPoint(Reach[arm]); spot.y = Game.GroundAt(spot).y; Game.Fx(Game.FxGrab, spot + Vector3.up * .3f, Quaternion.LookRotation(Vector3.up), 300); Player got = null; float near = C.GrabRadius;
            foreach (var sp in Provider.clients) { var q = sp.player; if (q == null || q.life.isDead || q.movement.getVehicle() != null || Holds(q) || !P.Hunted(q) || Mathf.Abs(q.transform.position.y - spot.y) > 5) continue; float d = Flat(q.transform.position - spot).magnitude; if (d < near) { near = d; got = q; } }
            yield return new WaitForSeconds(Game.LiftAt - Game.StrikeAt); if (got != null && !got.life.isDead && Alive) { Held[arm] = new Captive { P = got, Id = got.channel.owner.playerID.steamID, Since = Now }; Put(arm); P.Taken(Held[arm].Id, true); P.Say(got, "taken", Mathf.RoundToInt(C.HarvestAfterSeconds)); if (Target == got) Target = null; }
            yield return new WaitForSeconds(Game.GrabLen - Game.LiftAt); if (p == foe && got != p) noGrab = Now + 10; attackAt = Now + (got != null ? 2 : 1); busy = false;
        }
        int Free() { for (int i = 0; i < 4; i++) if (Held[i] == null) return i; return 0; }
        void Put(int i) { var p = Held[i].P; p.teleportToLocationUnsafe(cells[i].position + Vector3.up * .12f, p.transform.eulerAngles.y); }
        void Guard()
        {
            for (int i = 0; i < 4; i++)
            {
                var h = Held[i]; if (h == null) continue; if (h.P == null || h.P.life.isDead) { Held[i] = null; P.Taken(h.Id, false); continue; }
                lastContact = Now; if (C.HarvestAfterSeconds > 0 && Now - h.Since > C.HarvestAfterSeconds) { Held[i] = null; P.Taken(h.Id, false); Game.Kill(h.P); if (Up) Power = Mathf.Min(C.ShieldPower, Power + C.HarvestGivesShield); continue; }
                var off = h.P.transform.position - cells[i].position; if (Flat(off).magnitude > 1.7f || off.y < -1 || off.y > 2.6f) { h.Returned++; Put(i); }
            }
        }
        /// sets captives down behind the machine
        public void Release()
        {
            for (int i = 0; i < 4; i++) { var h = Held[i]; if (h == null) continue; Held[i] = null; P.Taken(h.Id, false); if (h.P == null || h.P.life.isDead) continue; var at = Game.GroundAt(Pos + transform.rotation * new Vector3((i % 2 == 0 ? 1.5f : -1.5f), 0, -9 - i)); h.P.teleportToLocationUnsafe(at + Vector3.up * .3f, transform.eulerAngles.y); P.Say(h.P, "freed"); }
        }
        public void Forget(CSteamID id) { for (int i = 0; i < 4; i++) if (Held[i] != null && Held[i].Id == id) Held[i] = null; }

        // ---------------- the end
        void Fallen()
        {
            Alive = Ready = false; StopAllCoroutines(); busy = false; Release(); Target = null; if (lingers) return; P.Destroyed(this, lastHit, Pos + transform.rotation * new Vector3(9, 0, 20));
        }
        public bool Bored { get { return C.LeaveAfterMinutes > 0 && Now - lastContact > C.LeaveAfterMinutes * 60 && !Provider.clients.Any(c => c.player != null && Flat(c.player.transform.position - Pos).magnitude < 250); } }
        /// taken away by command, or because nobody is near: no reward, and its fall hurts nobody
        public void Remove() { if (!Alive) return; lingers = true; foreach (var e in A.GetComponentsInChildren<ExplosionSpawner>(true)) if (e.name == "Fall") e.PlayerDamage = e.VehicleDamage = e.BarricadeDamage = e.StructureDamage = e.ZombieDamage = 0; StartCoroutine(Again()); AnimalManager.sendAnimalDead(A, Vector3.zero, ERagdollEffect.None); Fallen(); }
        IEnumerator Again() { yield return new WaitForSeconds(8); Arm(); }
    }
}
