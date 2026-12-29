// bundle + .dat files -> Mod/WarTripod. IDs 61330 AI tripod (animal), 61331 piloted tripod, 61332 heat-ray, 61333 its cell, 61334-61338 effects
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Security.Cryptography; using System.Text; using UnityEditor; using UnityEngine;
public static class TripodMod
{
    static bool Plug => BuildTripod.Plug; static string BN => Plug ? "wartripodplugin.masterbundle" : "wartripod.masterbundle"; static string Pre => Plug ? "Assets/Tripod/BundlePlugin" : "Assets/Tripod/Bundle"; static string Mod => Path.GetFullPath(Application.dataPath + (Plug ? "/../../Mod/WarTripodPlugin" : "/../../Mod/WarTripod"));
    static void W(string rel, string s) { var p = Path.Combine(Mod, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, (Plug ? ForPlugin(rel, s) : s).Replace("\r\n", "\n")); }
    /// the plugin version: next ten IDs, an animal that never thinks for itself, weaker rays against other tripods (the plugin counts their full damage)
    static string ForPlugin(string rel, string s)
    {
        s = System.Text.RegularExpressions.Regex.Replace(s, "6133([0-9])", "6134$1"); void Sw(string a, string b) { if (!s.Contains(a)) throw new Exception(rel + ": no \"" + a + "\""); s = s.Replace(a, b); }
        if (rel.EndsWith("TripodAI.dat")) { Sw("// it hunts players it notices; the game drops a target further away than 64 m\r\nBehaviour Offense".Replace("\r\n", s.Contains("\r\n") ? "\r\n" : "\n"), "// needs the WarTripod plugin: the plugin moves it, picks its targets and counts all damage\nBehaviour Ignore"); Sw("// the shield opens with the attack animation, so the server has to play it too", "// the server plays the animations too: rays, feet and tentacles act where they are seen"); Sw("Attack_Anim_Variants 1", "// 0 sweep, 1 aimed shot, 2-5 tentacles, 6 shield fails, 7 shield back, 8 horn\nAttack_Anim_Variants 9"); Sw("Startle_Anim_Variants 1", "Startle_Anim_Variants 0"); }
        if (rel.StartsWith("Items") && rel.EndsWith("Tripod_Ray.dat")) Sw("Animal_Damage 1500", "Animal_Damage 400"); if (rel.StartsWith("Items") && rel.EndsWith("Tripod_Cell.dat")) Sw("Animal_Damage 1000", "Animal_Damage 200"); return s;
    }
    static string G(string k) => new Guid(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes((Plug ? "wartripod_plugin/" : "wartripod/") + k))).ToString("N");
    static List<string> Diff(Transform a, Transform b, string p) { var r = new List<string>(); if (b == null) { r.Add(p); return r; } var have = b.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name).ToList(); foreach (var c in a.GetComponents<Component>()) if (c != null && !have.Remove(c.GetType().Name)) r.Add(p + ": " + c.GetType().Name); for (int i = 0; i < a.childCount; i++) r.AddRange(Diff(a.GetChild(i), i < b.childCount ? b.GetChild(i) : null, p + "/" + a.GetChild(i).name)); return r; }
    /// every reference that is set in the project must be set in the bundle too (a deleted and re-made clip ends up empty)
    static List<string> Refs(GameObject a, GameObject b) { var r = new List<string>(); var x = a.GetComponentsInChildren<Component>(true); var y = b.GetComponentsInChildren<Component>(true); if (x.Length != y.Length) { r.Add(a.name + ": component count"); return r; } for (int i = 0; i < x.Length; i++) { if (x[i] == null || y[i] == null) { r.Add(a.name + ": empty component"); continue; } var p = new SerializedObject(x[i]).GetIterator(); var so = new SerializedObject(y[i]); while (p.Next(true)) if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && (p.objectReferenceInstanceIDValue != 0 || p.propertyPath == "m_Mesh" && !(x[i] is ParticleSystemRenderer) || p.propertyPath == "m_Clip")) r.Add($"{a.name}/{x[i].name}.{x[i].GetType().Name}.{p.propertyPath} empty in the project"); else if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null && !p.propertyPath.StartsWith("m_CorrespondingSourceObject") && !p.propertyPath.StartsWith("m_Prefab")) { var q = so.FindProperty(p.propertyPath); if (q == null || q.objectReferenceValue == null) r.Add($"{a.name}/{x[i].name}.{x[i].GetType().Name}.{p.propertyPath}"); } if (x[i] is Animator am) { var cl = ((Animator)y[i]).runtimeAnimatorController.animationClips; if (cl.Length < 2 || cl.Any(c => c == null || c.empty) || cl.Length != am.runtimeAnimatorController.animationClips.Length) r.Add($"{a.name}/{x[i].name}: animator clips"); } if (x[i] is Animation a0 && a0.GetClipCount() == 0) r.Add($"{a.name}/{x[i].name}: no clips"); if (x[i] is Animation an) foreach (AnimationState st in an) if (((Animation)y[i]).GetClip(st.name) == null) r.Add($"{a.name}/{x[i].name}: clip {st.name}"); } return r; }
    public static void BatchPlugin() { BuildTripod.Plug = true; Batch(); }
    public static void Batch() { try { Run(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogError("[Tripod] MOD FAILED " + e); EditorApplication.Exit(1); } }
    static void Fx(string n, int id, float life, int range, int shakeR, int shakeD) => W($"Effects/{n}/{n}.dat", $"GUID {G(n)}\nType Effect\nID {id}\n\nLifetime {life}\nRelevant_Distance {range}\nSpawn_On_Dedicated_Server\nRandomize_Rotation false\nCameraShake_Radius {shakeR}\nCameraShake_MagnitudeDegrees {shakeD}\n" + (Plug ? "Preload 0\n" : ""));
    static void Piloted()
    {
        string wheels = ""; for (int i = 0; i < 4; i++) wheels += $"\t{{\n\t\tWheelColliderPath Tires/Tire_{i}\n\t\tSteeringMode CrawlerTrack\n\t\tIsColliderPowered true\n\t\tMotionEffects None\n\t\tCanExplode false\n\t}}\n"; foreach (var side in new[] { "", "Side/" }) for (int h = 1; h <= 4; h++) wheels += $"\t{{\n\t\tModelPath Stage/Walk/{side}Crank_{h}\n\t\tModelRadius {18 / (2 * Math.PI * h):F6}\n\t\tSteeringMode None\n\t\tIsColliderPowered false\n\t\tMotionEffects None\n\t\tCanExplode false\n\t}}\n";
        W("TripodPilot/English.dat", "Name War Tripod\n"); W("TripodPilot/TripodPilot.dat", $@"GUID {G("pilot")}
Type Vehicle
Rarity Legendary
ID 61331

// THE SHIELD: heavy hits on it use up Health. It fails below {BuildTripod.Critical} and comes back when she is repaired above that.
// Raise or lower these three numbers together to set how much the shield can take (65000 is the most the game allows)
Health_Min {BuildTripod.Health}
Health_Max {BuildTripod.Health}
Health {BuildTripod.Health}

// real speeds: walk 6.8, run (Shift) 12.2, back 4.8 m/s. The game presses cars down by speed / Speed_Max, which would squash the soft suspension
Speed_Min -150
Speed_Max 200
Steer_Min 30
Steer_Max 30
Brake 6
Valid_Speed_Up 60
Valid_Speed_Down 90
Traction

Fuel_Min 2000
Fuel_Max 2000
Fuel 2000
Fuel_Burn_Rate 0.5

BatteryMode_Driving Charge
BatteryMode_Sirens None
BatteryMode_Headlights None
BatteryMode_Empty None

Tires_Invulnerable
Bumper_Invulnerable
Bumper_Multiplier 6
Bumper_PlayerDamage 200
Bumper_ZombieDamage 2000
Bumper_AnimalDamage 2000
Environment_Invulnerable
Passenger_Explosion_Armor 0

Exit 16
Cam_Follow_Distance 55
Has_Clip_Prefab false
Trunk_Storage_X 6
Trunk_Storage_Y 6
Explosion {G("Tripod_Explosion")}

// left click held: both heat-rays, they follow the aim all round. Right click: tentacle grab. Left Ctrl (the game's ""Other"" key): crouch and stand up. O (the lock key): horn. Headlight key: search light
Turrets 1
Turret_0_Seat_Index 0
Turret_0_Item_ID 61332
Turret_0_Yaw_Min -360
Turret_0_Yaw_Max 360
Turret_0_Pitch_Min 55
Turret_0_Pitch_Max 150

// without Shift the gas is multiplied by this; gear 2 is the run
Stamina_Boost {TDrive.Boost}
ReverseGearRatio {TDrive.Back}
ForwardGearRatios
[
	{TDrive.Walk}
	{TDrive.Run}
]
GearShift_Duration 0.01
GearShift_Interval 0.01
GearShift_UpThresholdRPM {TDrive.Up}
GearShift_DownThresholdRPM {TDrive.Down}
GearShift_VisibleInHUD false
EngineIdleRPM 0
EngineMaxRPM {TDrive.MaxRpm}
EngineRPM_IncreaseRate 50000
EngineRPM_DecreaseRate 50000
EngineMaxTorque {TDrive.Eng}
EngineSound_Type EngineRPMSimple
EngineSound
{{
	IdlePitch 0.8
	IdleVolume 0.6
	MaxPitch 1.2
	MaxVolume 0.9
}}
CrawlerTrackSteering_Torque {TDrive.Steer}
CrawlerTrackSteering_SidewaysFrictionMultiplier 1
CrawlerTrackSteering_MaxSpeedScale 1.3

// four hidden drive wheels, then eight cranks: the game rolls them with the distance walked and they swing the three legs
WheelConfigurations
[
{wheels}]
");
        string mult = "Player_Leg_Multiplier 1\nPlayer_Arm_Multiplier 1\nPlayer_Spine_Multiplier 1\nPlayer_Skull_Multiplier 1\nZombie_Leg_Multiplier 1\nZombie_Arm_Multiplier 1\nZombie_Spine_Multiplier 1\nZombie_Skull_Multiplier 1\nAnimal_Leg_Multiplier 1\nAnimal_Spine_Multiplier 1\nAnimal_Skull_Multiplier 1\n";
        W("Items/Tripod_Ray/English.dat", "Name Heat-Ray\nDescription Twin heat-rays of the War Tripod.\n"); W("Items/Tripod_Ray/Tripod_Ray.dat", $"GUID {G("ray")}\nType Gun\nRarity Legendary\nUseable Gun\nSlot Primary\nID 61332\nSize_X 5\nSize_Y 3\nTurret\nDriverTurretViewmodelMode AlwaysOffscreen\nInvulnerable\nMagazine 61333\nSpread_Aim 0\nSpread_Hip 0\nRecoil_Min_X 0\nRecoil_Max_X 0\nRecoil_Min_Y 0\nRecoil_Max_Y 0\nInfinite_Ammo true\nAmmo_Min 1\nAmmo_Max 1\nAllow_Magazine_Change false\nShould_Delete_Empty_Magazines false\nRechamberAfterShotCount 0\nEjectCasingAfterShooting false\nReload_Time 0.1\nAction Trigger\nAuto\nFirerate 5\nRange 400\nBallistic_Steps 2\nBullet_Gravity_Multiplier 0\nAlert_Radius 200\n\nPlayer_Damage 250\nZombie_Damage 1500\nAnimal_Damage 1500\nBarricade_Damage 150\nStructure_Damage 150\nVehicle_Damage 120\nResource_Damage 500\nObject_Damage 300\n" + mult);
        W("Items/Tripod_Cell/English.dat", "Name Heat-Ray Cell\nDescription Built into the War Tripod.\n"); W("Items/Tripod_Cell/Tripod_Cell.dat", $"GUID {G("cell")}\nType Magazine\nRarity Legendary\nID 61333\nSize_X 1\nSize_Y 1\nAmount 1\nCount_Min 1\nCount_Max 1\nExplosive\nSpawn_Explosion_On_Dedicated_Server\nExplosion {G("Tripod_Ray")}\nExplosion_Plays_Impact_Effects false\nExplosion_Launch_Speed 0\nRange 5\nPlayer_Damage 200\nZombie_Damage 1000\nAnimal_Damage 1000\nBarricade_Damage 120\nStructure_Damage 120\nVehicle_Damage 120\nResource_Damage 500\nObject_Damage 300\n");
        Fx("Tripod_Ray", 61334, 3.2f, 700, 25, 2); Fx("Tripod_Step", 61335, 5, 500, 70, 4); Fx("Tripod_Explosion", 61336, 12, 3000, 200, 20); Fx("Tripod_ShieldHit", 61337, 1.2f, 500, 0, 0); Fx("Tripod_Grab", 61338, 4, 300, 40, 3);
        if (Plug) { Fx("Tripod_ShieldFlash", 61339, 2.2f, 900, 0, 0); W("Effects/Tripod_Beam/Tripod_Beam.dat", $"GUID {G("Tripod_Beam")}\nType Effect\nBypass_ID_Limit\n\nLifetime 0.6\nRelevant_Distance 900\nRandomize_Rotation false\nPreload 0\n"); }
        // what a bullet leaves on the force field: our ripple instead of a bullet hole. Everything else as metal
        W("ShieldMaterial/ShieldMaterial.asset", $"Metadata\n{{\n\tGUID {G("shieldmaterial")}\n\tType SDG.Unturned.PhysicsMaterialAsset, Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null\n}}\nAsset\n{{\n\tUnityNames\n\t[\n\t\tTripod_Shield\n\t]\n\tFallback 51de25840d4f4b778051a5c266ca1b4e\n\tWipDoNotUseTemp_BulletImpactEffect {G("Tripod_ShieldHit")}\n}}\n");
    }
    static void Run()
    {
        BuildTripod.Build(); BuildTripod.Pilot(); foreach (var n in AssetDatabase.GetAllAssetBundleNames()) AssetDatabase.RemoveAssetBundleName(n, true); foreach (var p in AssetDatabase.GetAllAssetPaths()) if (p.StartsWith(Pre + "/") && !AssetDatabase.IsValidFolder(p)) AssetImporter.GetAtPath(p).assetBundleName = BN; AssetDatabase.SaveAssets();
        var od = Path.GetFullPath(Application.dataPath + "/../Build"); Directory.CreateDirectory(od); Directory.CreateDirectory(Mod); if (BuildPipeline.BuildAssetBundles(od, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64) == null) throw new Exception("bundle build failed"); File.Copy(od + "/" + BN, Mod + "/" + BN, true); W("MasterBundle.dat", $"Asset_Bundle_Name {BN}\nAsset_Prefix {Pre}\nAsset_Bundle_Version 6\n");
        W("TripodAI/TripodAI.dat", $@"GUID {G("ai")}
Type Animal
ID 61330

// it hunts players it notices; the game drops a target further away than 64 m
Behaviour Offense
// not between 4.5 and 13: there the game keeps changing between the two animations
Speed_Walk 3.8
Speed_Run 13.4
Health 6000
Regen 10
// 0: only the rays, the feet, the tentacles and its fall hurt, never the attack itself (it used to kill people while it was still underground)
Damage 0

// the rays sweep from 9 to 58 m in front of it. 25 up and down: it does not fire at whoever hangs in its own cell
Horizontal_Attack_Range 50
Horizontal_Vehicle_Attack_Range 50
Vertical_Attack_Range 25
Attack_Interval 6.5
Attack_Anim_Variants 1
Startle_Anim_Variants 1
Should_Prevent_Move_During_Startle true
Eat_Anim_Variants 0
Glance_Anim_Variants 0
// the shield opens with the attack animation, so the server has to play it too
Should_Play_Anims_On_Dedicated_Server true

Roars 0
Panics 0
Reward_XP 500
");
        W("TripodAI/English.dat", "Name War Tripod\n");
        Piloted();
        W("CREDITS.txt", "Tripod model:\nThis work is based on \"Tripod - War of the Worlds (2005)\" (https://sketchfab.com/3d-models/tripod-war-of-the-worlds-2005-d8381b2689fc40f78d4902f0b8776f68) by DreadOf2005 (https://sketchfab.com/Bountifuljest), licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/).\nThe author's page credits the model to War of the Worlds Productions and the textures to DreadOf2005.\nChanges: shape and colours kept; scaled, surfaces turned outward, new game skeleton, tentacles added.\n\nTentacles, distance models, animations and effects were made for this mod.\n\nHorn: the tripod horn from the 2005 film War of the Worlds, trimmed only. It belongs to the film's rights holders.\n\nOther sounds: edits and mixes of these recordings from freesound.org, all CC0 (public domain):\n" + File.ReadAllText("../source/sounds/credits.txt"));
        var b = AssetBundle.LoadFromFile(Mod + "/" + BN); try { var lost = new List<string>(); int prefabs = 0; foreach (var n in b.GetAllAssetNames().Where(x => x.EndsWith(".prefab"))) { prefabs++; lost.AddRange(Diff(AssetDatabase.LoadAssetAtPath<GameObject>(n).transform, b.LoadAsset<GameObject>(n).transform, n)); lost.AddRange(Refs(AssetDatabase.LoadAssetAtPath<GameObject>(n), b.LoadAsset<GameObject>(n))); } Debug.Log($"[Tripod] bundle {new FileInfo(Mod + "/" + BN).Length / 1024} KB, {b.GetAllAssetNames().Length} assets, {prefabs} prefabs compared, components or references lost: {lost.Count} {string.Join("; ", lost.Take(6))}"); if (lost.Count > 0) throw new Exception("parts lost"); } finally { b.Unload(true); } Debug.Log("[Tripod] MOD OK");
    }
}
