using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;
    using C = ThunderheadViddiaChainNpcsV1;

    /// <summary>
    /// Bait and Destroy (native mission 1227), Ligo Thunderhead: Scientist Irial at the Viddia camp read on Brarn's anklet that a
    /// Warden Bot built with Brann tissue killed the escort; the player destroys the Warden Abomination and brings its
    /// Central Processing Core.
    ///
    /// Native: texts 9702-9706 (missionconversation): log "Destroy the Warden Bot Abomination near the Warden Bot Station and
    /// retrieve the Central Processing Core for Scientist Irial.", offer "Good working on retrieve anklets. ... Its central
    /// processing core might have records of what happened to it. Begin your searching near the Warden Bot Station. ...",
    /// turn-in "You are having been destroyed the Abomination, yes? Very good. Core will tell us much perhaps.", 9706 "That
    /// Warden Abomination must be destroyed! Bringing to me its core!"; objective (missionobjective) 1 "Destroy the Abomination
    /// and retrieve its core." 9707/9708, no counter; no objective conversation. Item class 25293 MisThunderheadItemAbominationCore
    /// "Abomination Core" (template 50715). Names 9190 Irial, 6770 "Warden Abomination".
    ///
    /// Sourced: TaRapedia Bait and Destroy: giver and reward giver Scientist Irial (Viddia Camp); requires Tracking Anklets;
    /// follow-up Core of the Problem; 100,000 XP, 6,450 credits; Olympia Pulse Rifle, Teleract Cryogenic RPG Launcher,
    /// Audiodyne Leech Gun, Vitalius Cryogenic Net Gun; walkthrough "Found at -420, 350, -450" (0.5). PlanetTR / PlayTR EU patch
    /// notes of 13 November 2007: "Mission Item should now drop properly for everybody in group for 'Bait and Destroy'" (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). The Abomination (ThunderheadViddiaChainNpcsV1) at TaRapedia's place.
    ///  - 1: the core a mission drop of the Abomination (every kill while 1 is open, MissionItemDropDefinition 100 %), the
    ///    objective done when the core is held (a kill alone is not the pickup); Irial takes it at the turn-in. On the open map
    ///    the drop is the killer's (MissionLootSharers shares mission loot only in a squad's instance): a squad mate needs a kill
    ///    of his own (respawn 300 s), not the patch note's drop for the whole squad (deviation).
    ///  - Weapons by the client's classes in the band of level 42 (UNC, as AshenBlastTheBiolabV1): 11957
    ///    Weapon_Avatar_Rifle_EMP_UNC_41_to_45, 47948 Weapon_Avatar_GrenadeLauncher_Ice_UNC_40_to_44, 45763
    ///    Weapon_Avatar_LeechGun_Physical_UNC_39_to_43, 12129 Weapon_Avatar_NetGun_Ice_UNC_41_to_45; one to choose.
    ///  - A marker on the Abomination (r30).
    /// </summary>
    public static class ThunderheadBaitAndDestroyV1
    {
        public const uint MissionId = 1227;
        public const uint Level = 42;
        public const uint Irial = V.Irial;
        public const uint Destroy = 1;

        public const uint CoreTemplate = 50715, CoreClass = 25293;      // MisThunderheadItemAbominationCore
        public const string CoreKey = "abomination-core";
        public const int CoreChance = 100;
        public const double MarkerRadius = 30;

        public const uint Experience = 100000;
        public const uint Credits = 6450;
        public const uint PulseRifle = 11957;           // Weapon_Avatar_Rifle_EMP_UNC_41_to_45
        public const uint CryogenicRpgLauncher = 47948; // Weapon_Avatar_GrenadeLauncher_Ice_UNC_40_to_44
        public const uint LeechGun = 45763;             // Weapon_Avatar_LeechGun_Physical_UNC_39_to_43
        public const uint CryogenicNetGun = 12129;      // Weapon_Avatar_NetGun_Ice_UNC_41_to_45

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Bait and Destroy", 9702, Irial, Irial, Level);
            mission.Reward(Experience, Credits, new[] { PulseRifle, CryogenicRpgLauncher, LeechGun, CryogenicNetGun });
            mission.Prerequisite(ThunderheadTrackingAnkletsV1.MissionId);

            mission.Objective(Destroy, 9707, 9708, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Destroy);
            mission.Progress(Destroy, MissionProgressEventKind.ItemAcquired, CoreClass, 1);
            mission.Action(Destroy, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Destroy, 1, C.AbominationAt.X, C.AbominationAt.Y, C.AbominationAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1227",
                "Native1 'Destroy the Abomination and retrieve its core.' 9707/9708, no counter; no objectiveconversation. Texts " +
                "9702-9706. Item class25293 Abomination Core (template50715). Names 9190 Irial, 6770 Warden Abomination.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Bait_and_Destroy",
                "Giver/reward giver Scientist Irial (Viddia Camp); requires Tracking Anklets; follow-up Core of the Problem; 100000XP, " +
                "6450 credits; Olympia Pulse Rifle, Teleract Cryogenic RPG Launcher, Audiodyne Leech Gun, Vitalius Cryogenic Net Gun; " +
                "found at -420, 350, -450. Patch notes 13 Nov 2007: the mission item drops for everybody in the group.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadBaitAndDestroyV1",
                "Level42 estimated. The Abomination 800010 new (class 10315, level 44, 16700 hp) alone in pool 800011 at TaRapedia's " +
                "(-420, 350.68, -450), 300 s. The core a 100% drop while 1 is open, the killer's on the open map (deviation: not the " +
                "squad's); held completes 1; Irial takes it. Weapons 11957, 47948, 45763, 12129 (UNC, band 42), one to choose. A " +
                "marker r30 on the Abomination.", 0.3);

            var scene = new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { Destroy },
                Items = new()
                {
                    new MissionItemBinding(CoreKey, CoreTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { C.Abomination }, Destroy, ThunderheadMissionDataV1.MapContextId, CoreChance, 1))
                }
            };
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
