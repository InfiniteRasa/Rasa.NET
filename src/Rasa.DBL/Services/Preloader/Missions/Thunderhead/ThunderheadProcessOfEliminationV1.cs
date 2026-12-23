using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using F = ThunderheadFaultLeverNpcsV1;

    /// <summary>
    /// Process of Elimination (native mission 1765), the Fault Lever (squad instance 2103): kill the Atta in the West station so
    /// the Bane think it safe to unlock their secure room, then find what was in the room.
    ///
    /// Native: texts 17608-17612 (missionconversation): title "Process of Elimination", log 17609 "Lure Bane personnel out of the
    /// secured portions of the facility, by eliminating the Atta you come across.", offer 17610 ("[Incoming Transmission : Darren]
    /// ... a small cave-in on the West side of the facility. Get in there ..."), turn-in 17611 ("[Incoming Transmission : Darren]
    /// So it was the Atta! ... Good thing you found that keycard ..."). Objectives (missionobjective) 1 "Lure the Bane from their
    /// secure rooms." 17633/17634 ("Kill the Atta ..."), 2 "Find what was in the room." 17649/17650. No counters, no objective
    /// conversation.
    ///
    /// Sourced: TaRapedia Process of Elimination (0.5): offered and turned in by radio at the Fault Lever; requires level 47;
    /// 150,000 XP, 10,000 credits; one of MotorAssist V11 Legs, Reflective V05 Vest, Hazmat V05 Helmet, MotorAssist V11 Gloves.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 47; requires level 47; offered by radio on arriving in the Fault Lever and turned in by radio (Darren's
    ///    transmissions). Bound to the squad's copy.
    ///  - 1 ten Atta killed (the Fault Lever's 531098 Soldier, 531099 Harvester, 531100 Grub; CreatureKilled, counter 0, on the
    ///    hidden 3: the client has no counter text for 1; 3 open from the accept as 1 is; the count ESTIMATE). The same rows stand on Ligo Thunderhead (set 4's pools): a kill there counts too (deviation). The five Atta
    ///    pools of the map are named in the scene: in a squad's copy they come back on their own respawn time.
    ///  - 2 the member in the West station's secure room on the lower ring (AreaEntered; the walkthrough's barricaded room);
    ///    the keycard of the turn-in text is not built (deviation). 2 done: the reward.
    ///  - Markers: 1 the West station's three Atta pools by its entrance and lower ring; 2 the room.
    /// </summary>
    public static class ThunderheadProcessOfEliminationV1
    {
        public const uint MissionId = 1765;
        public const uint Level = F.Level;
        public const uint FaultLever = F.FaultLever;
        public const uint KillTheAtta = 1, FindTheRoom = 2, Tally = 3;
        public const uint RoomArea = 1;
        public const uint Kills = 10;
        public const uint AttaSoldier = 531098, AttaHarvester = 531099, AttaGrub = 531100;   // the Fault Lever's Atta (World DB)
        public static readonly uint[] AttaPools = { 531727, 531728, 531729, 531730, 531731 };
        public const double RoomRadius = 5, RoomHalfHeight = 4, PoolMarkerRadius = 20;
        public static readonly (double X, double Y, double Z) RoomAt = (-278, 351, 372);
        /// <summary>The markers of 1: the pools 531729 (by the entrance), 531728 (the lower ring), 531731 (the north caves).</summary>
        public static readonly (double X, double Y, double Z)[] MarkersAt = { (-246.2, 331.7, 175.4), (-297, 310.7, 337.8), (-273.3, 360.8, 436.1) };

        public const uint Experience = 150000;
        public const uint Credits = 10000;
        public const uint MotorAssistLegs = 26809;      // Armor_T1_MotorAssist_V11_RAR_Legs_50_to_50
        public const uint ReflectiveVest = 26931;       // Armor_T2_Reflective_V05_RAR_Vest_50_to_50
        public const uint HazmatHelmet = 26864;         // Armor_T2_Hazmat_V05_RAR_Helmet_50_to_50
        public const uint MotorAssistGloves = 26810;    // Armor_T1_MotorAssist_V11_RAR_Gloves_50_to_50

        public static string PoolRole(uint pool) => $"fault-atta-pool-{pool}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Process of Elimination", 17608, null, null, Level);
            mission.RadioOfferAndCompletion(
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, FaultLever));
            mission.Reward(Experience, Credits, new[] { MotorAssistLegs, ReflectiveVest, HazmatHelmet, MotorAssistGloves });
            mission.LevelPrerequisite(Level);
            mission.Area(RoomArea, FaultLever, RoomAt.X, RoomAt.Y, RoomAt.Z, RoomRadius, RoomHalfHeight);

            mission.Objective(KillTheAtta, 17633, 17634, 0, MissionObjectiveState.Incomplete);
            mission.Objective(FindTheRoom, 17649, 17650, 1, MissionObjectiveState.Inactive);
            mission.Objective(Tally, 17633, 17634, 2, MissionObjectiveState.Incomplete, required: false);        // hidden

            // Hidden 3 counts the kills (the client has no counter text for 1); open from the accept, as 1 is.
            mission.Transition(Tally);
            mission.Progress(Tally, MissionProgressEventKind.CreatureKilled, AttaSoldier, Kills, counter: 0, trigger: 1);
            mission.Progress(Tally, MissionProgressEventKind.CreatureKilled, AttaHarvester, Kills, counter: 0, trigger: 2);
            mission.Progress(Tally, MissionProgressEventKind.CreatureKilled, AttaGrub, Kills, counter: 0, trigger: 3);
            mission.Transition(KillTheAtta);
            mission.ObjectiveState(KillTheAtta, Tally, MissionObjectiveState.Completed);
            ThunderheadBugEmV1.Open(mission, KillTheAtta, 1, FindTheRoom);

            mission.Transition(FindTheRoom);
            mission.EnterArea(FindTheRoom, RoomArea);
            mission.Action(FindTheRoom, 1, MissionActionKind.GrantReward, reward: 1);

            for (var index = 0; index < MarkersAt.Length; index++)
                mission.Indicator(KillTheAtta, (uint)index + 1, MarkersAt[index].X, MarkersAt[index].Y, MarkersAt[index].Z, PoolMarkerRadius, FaultLever);
            mission.Indicator(FindTheRoom, 4, RoomAt.X, RoomAt.Y, RoomAt.Z, RoomRadius, FaultLever);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1765",
                "Native1 'Lure the Bane from their secure rooms.' 17633/17634, 2 'Find what was in the room.' 17649/17650; no " +
                "counters, no objective conversation. Texts 17608-17612 (Darren's transmissions).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Process_of_Elimination",
                "Radio at the Fault Lever; requires level 47; 150000XP, 10000 credits; MotorAssist V11 Legs, Reflective V05 Vest, " +
                "Hazmat V05 Helmet, MotorAssist V11 Gloves.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadProcessOfEliminationV1",
                "Level47; radio offer (arrival in 2103) and radio turn-in; bound to the squad's copy. 1 ten Atta 531098-531100 " +
                "(hidden 3, counter 0; also on 1911); 2 area r5 at the West station's secure room (-278,351,372); the keycard not built.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The Atta pools named: in the squad's copy each comes back on its own respawn time.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = FaultLever,
                MapContextId = FaultLever,
                HiddenObjectiveIds = new() { Tally }
            };
            foreach (var pool in AttaPools)
                scene.Actors[PoolRole(pool)] = new SceneActorDefinition(PoolRole(pool), SceneActorKind.PublicSpawn, pool);
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
