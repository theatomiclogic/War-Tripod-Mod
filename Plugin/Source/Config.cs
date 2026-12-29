using System.Collections.Generic;
using System.Xml.Serialization;
using Rocket.API;

namespace WarTripod
{
    public class Loot { [XmlAttribute] public ushort Id; [XmlAttribute] public int Amount = 1; [XmlAttribute] public int Chance = 100; }

    /// every setting is explained in the GUIDE
    public class TripodConfig : IRocketPluginConfiguration
    {
        // force field
        public int ShieldPower = 25000;
        public bool ShieldNeverFails = false;
        public float ShieldRegenPerSecond = 100;
        public float ShieldRegenAfterSeconds = 30;
        public float ShieldReturnsAfterSeconds = 0;
        public int BodyHealth = 6000;
        public float GunDamage = 1;
        public float ExplosionDamage = 1;
        public float LegDamage = 0.5f;

        // senses and walking
        public float SightDistance = 170;
        public float HearShotsDistance = 260;
        public float ForgetAfterSeconds = 12;
        public float PatrolRadius = 450;
        public float WalkSpeed = 3.8f;
        public float RunSpeed = 13.4f;
        public float TurnDegreesPerSecond = 42;
        public bool StepsOverObstacles = true;
        public bool AttackPilotedTripods = true;
        public bool HornOnSight = true;

        // weapons
        public float RayRange = 140;
        public float SecondsBetweenAttacks = 4;
        public int AimedShots = 4;
        public float AimedSpread = 3.5f;
        public float AimedRadius = 4;
        public float AimedPlayerDamage = 45;
        public float AimedVehicleDamage = 250;
        public float AimedBuildingDamage = 150;
        public float SweepPlayerDamage = 35;
        public float SweepVehicleDamage = 200;
        public float SweepBuildingDamage = 60;
        public float StompPlayerDamage = 150;
        public float StompVehicleDamage = 3000;
        public float FallPlayerDamage = 200;
        public float ZombieDamage = 20000;

        // tentacles and baskets
        public bool Tentacles = true;
        public float GrabShooterFirstSeconds = 18;
        public float GrabRadius = 5;
        public float HarvestAfterSeconds = 60;
        public int HarvestGivesShield = 2500;
        public bool CaptivesCanFight = true;

        // piloted tripod
        public bool PilotNeedsPermission = false;
        public float PilotedDamageTaken = 1;
        public bool PilotedBaskets = true;

        // attacks on the map
        public bool AutomaticInvasions = false;
        public float InvasionEveryMinutes = 60;
        public int InvasionTripods = 1;
        public int InvasionMinPlayers = 2;
        public float LeaveAfterMinutes = 25;
        public int MaxTripods = 4;
        public bool Announce = true;
        public string MessageColor = "red";

        // reward
        public uint RewardExperience = 1500;
        [XmlArrayItem("Item")] public List<Loot> RewardItems = new List<Loot>();

        public void LoadDefaults() { RewardItems = new List<Loot> { new Loot { Id = 15, Amount = 2, Chance = 100 } }; }
    }
}
