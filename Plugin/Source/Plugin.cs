using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rocket.API;
using Rocket.API.Collections;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;
using Rocket.Unturned;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace WarTripod
{
    public class TripodPlugin : RocketPlugin<TripodConfig>
    {
        public static TripodPlugin Instance; public TripodConfig Conf { get { return Configuration.Instance; } }
        readonly Dictionary<CSteamID, bool> taken = new Dictionary<CSteamID, bool>(); readonly HashSet<ulong> fromBefore = new HashSet<ulong>(); float scanAt, seatAt, invadeAt; bool speeds, missing;
        string ListFile { get { return Path.Combine(Directory, "captives.txt"); } }

        protected override void Load()
        {
            Instance = this; Game.Check(); try { if (File.Exists(ListFile)) foreach (var l in File.ReadAllLines(ListFile)) { ulong id; if (ulong.TryParse(l, out id)) fromBefore.Add(id); } } catch (IOException e) { Logger.LogWarning(e.Message); }
            DamageTool.damageAnimalRequested += OnAnimalHurt; DamageTool.damagePlayerRequested += OnPlayerHurt; UseableGun.onBulletSpawned += OnBullet; UseableGun.onBulletHit += OnBulletHit; UseableGun.onProjectileSpawned += OnRocket; UseableThrowable.onThrowableSpawned += OnThrown; VehicleManager.onDamageVehicleRequested += OnVehicleHurt; VehicleManager.onEnterVehicleRequested += OnEnter; VehicleManager.onExitVehicleRequested += OnExit; VehicleManager.onSwapSeatRequested += OnSwap; VehicleManager.OnToggleVehicleLockRequested += OnLock; U.Events.OnPlayerConnected += OnJoin; U.Events.OnPlayerDisconnected += OnQuit;
            invadeAt = Time.realtimeSinceStartup + Conf.InvasionEveryMinutes * 60; Logger.Log("War Tripod loaded. /tripod for the commands.");
        }
        protected override void Unload()
        {
            DamageTool.damageAnimalRequested -= OnAnimalHurt; DamageTool.damagePlayerRequested -= OnPlayerHurt; UseableGun.onBulletSpawned -= OnBullet; UseableGun.onBulletHit -= OnBulletHit; UseableGun.onProjectileSpawned -= OnRocket; UseableThrowable.onThrowableSpawned -= OnThrown; VehicleManager.onDamageVehicleRequested -= OnVehicleHurt; VehicleManager.onEnterVehicleRequested -= OnEnter; VehicleManager.onExitVehicleRequested -= OnExit; VehicleManager.onSwapSeatRequested -= OnSwap; VehicleManager.OnToggleVehicleLockRequested -= OnLock; U.Events.OnPlayerConnected -= OnJoin; U.Events.OnPlayerDisconnected -= OnQuit;
            foreach (var m in Machine.All.ToArray()) { if (m == null) continue; m.Remove(); UnityEngine.Object.Destroy(m, 9); } foreach (var b in Basket.All.Values.ToArray()) b.Free(); Basket.All.Clear(); Instance = null;
        }

        void Update()
        {
            if (!Level.isLoaded || Instance == null) return; float now = Time.realtimeSinceStartup;
            if (now > scanAt)
            {
                scanAt = now + .5f; if (!speeds) { speeds = true; var a = Assets.find(Game.AiGuid) as AnimalAsset; if (a == null) { missing = true; Logger.LogError("The mod files are missing: put the WarTripodPlugin folder on the server and give players the same mod."); } else Game.Speeds(a, Conf.WalkSpeed, Conf.RunSpeed); } if (missing) return;
                // however it came to be (command, invasion, the game's own /animal, a map): every tripod gets its brain here
                foreach (var a in AnimalManager.animals) if (a != null && a.id == Game.AiId && !a.isDead && a.GetComponent<Machine>() == null) Machine.Attach(this, a);
                foreach (var m in Machine.All.ToArray()) if (m.Alive && m.Bored) { Logger.Log("A tripod left: nobody near it for " + Conf.LeaveAfterMinutes + " minutes."); m.Remove(); }
                if (Conf.AutomaticInvasions && now > invadeAt) { invadeAt = now + Mathf.Max(1, Conf.InvasionEveryMinutes) * 60; if (Provider.clients.Count >= Conf.InvasionMinPlayers) Invade(Conf.InvasionTripods); }
            }
            if (Conf.PilotedBaskets && now > seatAt) { seatAt = now + .25f; Basket.Look(this); }
        }

        // ---------------- hits
        static CSteamID Id(Player p) { return p == null ? CSteamID.Nil : p.channel.owner.playerID.steamID; }
        void OnBullet(UseableGun gun, BulletInfo b)
        {
            var g = gun.equippedGunAsset; if (g == null || Machine.All.Count == 0) return; var p = gun.player; foreach (var m in Machine.All) m.Hear(p, p.transform.position); if (!Conf.CaptivesCanFight && Machine.All.Any(m => m.Holds(p))) return;
            float dmg = Mathf.Max(1, g.animalOrPlayerDamageMultiplier.multiply(ELimb.SPINE)) * Conf.GunDamage; if (b.magazineAsset != null && b.magazineAsset.isExplosive) dmg += Mathf.Max(b.magazineAsset.animalDamage, b.magazineAsset.vehicleDamage) * Conf.ExplosionDamage;
            Machine first = null; float near = float.MaxValue; foreach (var m in Machine.All) { float d = (m.transform.position - b.origin).sqrMagnitude; if (m.Alive && d < near) { near = d; first = m; } } if (first != null && first.Bullet(b.origin, b.ApproximatePlayerAimDirection, g.range, dmg, Id(p))) return; foreach (var m in Machine.All) if (m != first && m.Bullet(b.origin, b.ApproximatePlayerAimDirection, g.range, dmg, Id(p))) return;
        }
        /// nothing that crossed a working shield hits anyone behind it
        void OnBulletHit(UseableGun gun, BulletInfo b, InputInfo hit, ref bool allow)
        {
            var way = hit.point - b.origin; float len = way.magnitude; if (len < .1f) return; foreach (var m in Machine.All) if (m.Alive && m.Ready && m.Up) { float d = Game.Enter(m.transform, b.origin, way / len); if (d >= 0 && d < len - .3f) { allow = false; return; } }
        }
        void OnRocket(UseableGun gun, GameObject g) { Shell.Track(g); foreach (var m in Machine.All) m.Hear(gun.player, gun.player.transform.position); }
        void OnThrown(UseableThrowable u, GameObject g) { Shell.Track(g); }
        /// every other kind of damage to a tripod: explosions, blades, fists, sentries, cars. The game's own sum is never used
        /// its own feet do not crush the one it is about to pick up
        void OnPlayerHurt(ref DamagePlayerParameters q, ref bool allow)
        {
            if (q.cause != EDeathCause.ROADKILL || q.killer != CSteamID.Nil || q.player == null) return; foreach (var m in Machine.All) if (m != null && m.Spares(q.player)) { allow = false; return; }
        }
        void OnAnimalHurt(ref DamageAnimalParameters q, ref bool allow)
        {
            var m = q.animal == null ? null : q.animal.GetComponent<Machine>(); if (m == null) return; allow = false; if (Game.Own > 0 || q.instigator is Barrier /* barbed wire of the map: kills every animal at a touch */) return; float amount = q.damage * q.times; if (float.IsNaN(amount) || amount <= 0) return; var t = m.transform; Vector3 from; CSteamID who = CSteamID.Nil; bool blast = false, crossed = false; var pl = q.instigator as Player; var part = q.instigator as Component;
            if (pl != null) { if (pl.equipment.asset is ItemGunAsset) return; /* counted when it was fired */ from = pl.look.aim.position; who = Id(pl); if (!Conf.CaptivesCanFight && m.Holds(pl)) return; }
            else if (part != null) from = part.transform.position;
            else
            {
                blast = true; amount *= Conf.ExplosionDamage; var s = Shell.Nearest(t.position + Vector3.up * 21, 60);
                if (s != null) { from = s.At; who = s.Owner; crossed = m.Up && !Game.Inside(t, s.Start); /* a fast rocket is already a little inside when it goes off */ if (s.Animal > .5f) amount *= Mathf.Max(1, s.Vehicle / s.Animal); if (!crossed && Game.Inside(t, from)) { float d = m.BodyDistance(from); amount *= Mathf.Clamp01(1 - d / Mathf.Max(1, s.Radius)); if (amount < 1) return; } }
                else { var dir = q.direction; if (float.IsNaN(dir.x) || dir.sqrMagnitude < .01f) { m.Wound(amount, who, Vector3.up); return; } from = t.position + Vector3.up * 21 - dir * 60; }
            }
            if (m.Up && (crossed || !Game.Inside(t, from))) m.Absorb(amount, who, from); else m.Wound(blast ? amount : amount * Conf.LegDamage, who, t.position - from);
        }
        void OnVehicleHurt(CSteamID who, InteractableVehicle v, ref ushort amount, ref bool canRepair, ref bool allow, EDamageOrigin origin)
        {
            if (v == null || v.asset == null || v.asset.GUID != Game.PilotGuid) return; amount = (ushort)Mathf.Clamp(amount * Conf.PilotedDamageTaken, 0, 65000);
            Basket caught; if (allow && amount >= v.health && Basket.All.TryGetValue(v, out caught)) caught.Free();   // it goes up in the same moment, with everyone in it
            if (v.health <= 2000 || amount == 0) return;
            if (origin == EDamageOrigin.Rocket_Explosion || origin == EDamageOrigin.Grenade_Explosion || origin == EDamageOrigin.ExplosionSpawnerComponent || origin == EDamageOrigin.Charge_Explosion) { var s = Shell.Nearest(v.transform.position + Vector3.up * 21, 60); Vector3 n, at; if (s != null) at = s.At; else { var by = Machine.All.Where(m => m.Alive).OrderBy(m => (m.transform.position - v.transform.position).sqrMagnitude).FirstOrDefault(); if (by == null) return; at = by.transform.position + Vector3.up * 30; } at = Game.Surface(v.transform, at, out n); Game.Fx(Game.FxShieldHit, at, Quaternion.LookRotation(n), 500); }
        }

        // ---------------- who may drive, who may leave
        static bool Pilot(InteractableVehicle v) { return v != null && v.asset != null && v.asset.GUID == Game.PilotGuid; }
        void OnEnter(Player p, InteractableVehicle v, ref bool allow) { if (Pilot(v) && Conf.PilotNeedsPermission && !UnturnedPlayer.FromPlayer(p).HasPermission("tripod.drive")) { allow = false; Say(p, "no_drive"); } }
        void OnExit(Player p, InteractableVehicle v, ref bool allow, ref Vector3 at, ref float yaw) { if (Pilot(v) && Basket.Has(v, p)) allow = false; }
        void OnSwap(Player p, InteractableVehicle v, ref bool allow, byte from, ref byte to) { if (Pilot(v) && Basket.Has(v, p)) allow = false; }

        /// the lock key is the horn key of the machine: it sounds the horn and locks nothing
        void OnLock(InteractableVehicle v, ref bool allow) { if (!Pilot(v)) return; allow = false; if (v.canUseHorn) Game.Horn(v); }

        // ---------------- players coming and going
        public bool Hunted(Player p) { return p != null && !p.movement.isSafe && !UnturnedPlayer.FromPlayer(p).VanishMode; }
        /// remembered on disk: whoever logs out in a basket must not come back 29 m up in the air
        public void Taken(CSteamID id, bool now) { if (now) taken[id] = true; else taken.Remove(id); try { File.WriteAllLines(ListFile, taken.Keys.Select(k => k.m_SteamID.ToString()).Concat(fromBefore.Select(k => k.ToString())).ToArray()); } catch (IOException e) { Logger.LogWarning(e.Message); } }
        void OnQuit(UnturnedPlayer u) { if (!taken.ContainsKey(u.CSteamID)) return; foreach (var m in Machine.All) m.Forget(u.CSteamID); foreach (var b in Basket.All.Values) b.Forget(u.CSteamID); fromBefore.Add(u.CSteamID.m_SteamID); taken.Remove(u.CSteamID); Taken(CSteamID.Nil, false); }
        void OnJoin(UnturnedPlayer u) { StartCoroutine(Joined(u.Player)); }
        IEnumerator Joined(Player p)
        {
            yield return null; var id = Id(p); if (p != null && fromBefore.Remove(id.m_SteamID)) { Taken(CSteamID.Nil, false); if (!p.life.isDead) p.teleportToLocationUnsafe(Game.GroundAt(p.transform.position) + Vector3.up * .3f, 0); }
            // a player who joins sees every shield up: tell them which ones are down. Twice, because the first may come while their map is still loading
            foreach (float wait in new[] { 6f, 25f }) { yield return new WaitForSeconds(wait); if (p == null) yield break; foreach (var m in Machine.All) if (m.Alive && m.Ready && !m.Up) Game.PlayFor(m.A, Game.ShieldOff, p.channel.owner.transportConnection); }
        }

        // ---------------- spawning, invasions, reward
        public int Count { get { return Machine.All.Count(m => m.Alive); } }
        public bool Spawn(Vector3 at) { if (missing || Count >= Conf.MaxTripods) return false; AnimalManager.spawnAnimal(Game.AiId, at, Quaternion.Euler(0, UnityEngine.Random.value * 360, 0)); scanAt = 0; if (Conf.Announce) Tell("rising", Place(at)); return true; }
        public int Invade(int n)
        {
            int made = 0; float half = Level.size / 2f - Level.border - 40; var towns = LocationDevkitNodeSystem.Get().GetAllNodes();
            for (int k = 0; k < n; k++) for (int i = 0; i < 60; i++)
            {
                var p = towns.Count > 0 ? towns[UnityEngine.Random.Range(0, towns.Count)].transform.position + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * UnityEngine.Random.Range(30, 140) : new Vector3(UnityEngine.Random.Range(-half, half), 0, UnityEngine.Random.Range(-half, half)); p.y = LevelGround.getHeight(p);
                if (!Level.checkSafeIncludingClipVolumes(p + Vector3.up) || SDG.Framework.Water.WaterUtility.isPointUnderwater(p + Vector3.up) || LevelGround.getNormal(p).y < .9f || Physics.CheckSphere(p + Vector3.up * 8, 7, Game.Steppable & ~RayMasks.RESOURCE & ~RayMasks.SMALL, QueryTriggerInteraction.Ignore) || LevelNodes.isPointInsideSafezone(p, out _)) continue; if (Spawn(p)) made++; break;
            }
            return made;
        }
        public string Place(Vector3 p) { var n = LocationDevkitNodeSystem.Get().GetAllNodes().OrderBy(q => (q.transform.position - p).sqrMagnitude).FirstOrDefault(); return n == null || string.IsNullOrEmpty(n.locationName) ? Translate("nowhere") : n.locationName; }
        public void Destroyed(Machine m, CSteamID last, Vector3 at)
        {
            var who = UnturnedPlayer.FromCSteamID(last); float all = m.Harm.Values.Sum(); if (Conf.Announce) Tell(who == null || who.Player == null ? "destroyed" : "destroyed_by", Place(m.transform.position), who == null || who.Player == null ? "" : who.CharacterName);
            foreach (var h in m.Harm) { var p = PlayerTool.getPlayer(h.Key); if (p == null || all <= 0) continue; uint xp = (uint)Mathf.RoundToInt(Conf.RewardExperience * h.Value / all); if (xp > 0) { p.skills.askAward(xp); Say(p, "reward", xp); } } StartCoroutine(Drop(at));
        }
        IEnumerator Drop(Vector3 at)
        {
            yield return new WaitForSeconds(9); at = Game.GroundAt(at) + Vector3.up; foreach (var l in Conf.RewardItems) { if (!(Assets.find(EAssetType.ITEM, l.Id) is ItemAsset)) { Logger.LogWarning("RewardItems: there is no item " + l.Id); continue; } for (int i = 0; i < l.Amount; i++) if (UnityEngine.Random.Range(0, 100) < l.Chance) ItemManager.dropItem(new Item(l.Id, EItemOrigin.ADMIN), at, false, true, true); }
        }

        // ---------------- words
        public void Say(Player p, string key, params object[] a) { UnturnedChat.Say(UnturnedPlayer.FromPlayer(p), Translate(key, a), UnturnedChat.GetColorFromName(Conf.MessageColor, Color.red)); }
        public void Tell(string key, params object[] a) { UnturnedChat.Say(Translate(key, a), UnturnedChat.GetColorFromName(Conf.MessageColor, Color.red)); }
        public override TranslationList DefaultTranslations
        {
            get
            {
                return new TranslationList {
                    { "rising", "The sky darkens over {0}. Something is coming out of the ground!" }, { "shield_down", "The tripod near {0} has lost its shield!" }, { "destroyed", "The tripod near {0} has fallen." }, { "destroyed_by", "The tripod near {0} has fallen. Last hit: {1}" }, { "nowhere", "the wilderness" },
                    { "taken", "A tentacle has you. You have {0} seconds until the tripod feeds: shoot it from inside its shield, or hope someone brings it down." }, { "freed", "You are free!" }, { "reward", "{0} experience for bringing down the tripod." }, { "no_drive", "You may not drive a tripod." },
                    { "help", "/tripod spawn | pilot | invasion [number] | horn | status | clear" }, { "no_permission", "You may not do that." }, { "in_game", "Only players in the game can do that." }, { "spawned", "A tripod rises where you look. Step back!" }, { "spawned_pilot", "Your tripod stands where you look." }, { "too_many", "There are already {0} tripods, the most this server allows." }, { "no_ground", "Look at the ground first." }, { "invasion", "{0} tripod(s) on the way." }, { "cleared", "Removed: {0} AI tripod(s), {1} empty piloted tripod(s)." }, { "none", "No AI tripods." }, { "status", "{0}: {1}, shield {2}, body {3}, captives {4}" }, { "down", "down" }, { "horn", "The horn sounds." }
                };
            }
        }
    }

    /// the piloted tripod: whoever its tentacle puts in a basket is seated there, so everyone sees them and they cannot slip out. Two baskets, one seat each
    public class Basket
    {
        public static readonly Dictionary<InteractableVehicle, Basket> All = new Dictionary<InteractableVehicle, Basket>(); class Prey { public Player P; public CSteamID Id; public float Since; }
        readonly List<Prey> prey = new List<Prey>(); readonly InteractableVehicle v; readonly TripodPlugin plug; Transform[] holds; float empty = -1; Basket(InteractableVehicle v, TripodPlugin p) { this.v = v; plug = p; holds = v.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Hold").ToArray(); }
        public static bool Has(InteractableVehicle v, Player p) { Basket b; return All.TryGetValue(v, out b) && b.prey.Any(q => q.P == p); }
        public static void Look(TripodPlugin plug)
        {
            foreach (var v in VehicleManager.vehicles) if (v != null && v.asset != null && v.asset.GUID == Game.PilotGuid && !All.ContainsKey(v)) All[v] = new Basket(v, plug);
            foreach (var k in All.Keys.Where(q => q == null || q.isDead).ToArray()) { if (k != null) All[k].Free(); All.Remove(k); } foreach (var b in All.Values) b.Tick();
        }
        void Tick()
        {
            float now = Time.realtimeSinceStartup; var seats = v.passengers; bool driven = seats.Length > 0 && seats[0].player != null; if (driven) empty = -1; else if (empty < 0) empty = now;
            if (driven) foreach (var sp in Provider.clients)
            {
                var p = sp.player; if (p == null || p.life.isDead || p.movement.getVehicle() != null || prey.Any(q => q.P == p) || p.transform.position.y - v.transform.position.y < 15 || !holds.Any(h => (h.position - p.transform.position).sqrMagnitude < 30)) continue; if (!seats.Skip(1).Any(s => s.player == null)) continue;
                if (p.equipment.HasValidUseable) p.equipment.dequip(); if (!VehicleManager.ServerForcePassengerIntoVehicle(p, v)) continue; prey.Add(new Prey { P = p, Id = sp.playerID.steamID, Since = now }); plug.Taken(sp.playerID.steamID, true); plug.Say(p, "taken", Mathf.RoundToInt(plug.Conf.HarvestAfterSeconds));
            }
            for (int i = prey.Count - 1; i >= 0; i--)
            {
                var q = prey[i]; if (q.P == null || q.P.life.isDead || q.P.movement.getVehicle() != v && now - q.Since > 1.5f /* the game seats a player a moment later */) { prey.RemoveAt(i); plug.Taken(q.Id, false); continue; }
                if (plug.Conf.HarvestAfterSeconds > 0 && now - q.Since > plug.Conf.HarvestAfterSeconds) { prey.RemoveAt(i); plug.Taken(q.Id, false); Game.Kill(q.P); }
            }
            if (prey.Count > 0 && empty > 0 && now - empty > 30) Free();
        }
        public void Free() { foreach (var q in prey.ToArray()) { plug.Taken(q.Id, false); if (q.P == null || q.P.life.isDead) continue; q.P.teleportToLocationUnsafe(Game.GroundAt(v.transform.position + v.transform.rotation * new Vector3(prey.IndexOf(q) * 2 - 1, 0, -10)) + Vector3.up * .3f, v.transform.eulerAngles.y); plug.Say(q.P, "freed"); } prey.Clear(); }
        public void Forget(CSteamID id) { prey.RemoveAll(q => q.Id == id); }
        public int Count { get { return prey.Count; } }
    }
}
