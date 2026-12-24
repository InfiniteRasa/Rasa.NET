using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// Case In Point (native mission 1916), Abyss: Lieutenant Walters at Icarus Post sends the player into the Devil's Cauldron
    /// after Penumbra Agent Trent, whose distress call broke off; the player finds him dead and takes his briefcase to The
    /// Director at Penumbra HQ.
    ///
    /// Native: texts 19935-19939 (missionconversation): title "Case In Point", log 19936 ("... Locate the agent if you can, but
    /// your top priority is to recover the briefcase he was carrying and deliver it to The Director ..."), turn-in 19938 ("I'll
    /// take that briefcase. I see that its seal is intact. ..."). Objective (missionobjective, no counter) 1 "Recover Agent
    /// Trent's Briefcase" 20067/20068 ("Locate Penumbra Agent Trent in the Devil's Cauldron and recover his briefcase."). No
    /// objective conversation. Item class 29084 MisAbyssItemPenumbraBriefcase "Sealed Penumbra Briefcase" (template 121864).
    /// Usable name 308 "Penumbra Agent Trent" (usablenameoverride).
    ///
    /// Sourced: TaRapedia Case In Point (0.5): giver Lieutenant Walters, reward giver The Director; no requirement; 110,000 XP,
    /// 6,600 credits; one of Prodigy Conical Healing Disc, Vextronics Incendiary Staff, ChiTech Incendiary Shotgun, Audiodyne
    /// Incendiary Blade; counter "Sealed Penumbra Briefcase 0/1".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; no prerequisite.
    ///  - Trent a personal human corpse (UsableTreasureDispHumCorpseMaleV01 24995, the client's usable name 308; closed 200,
    ///    opened 201; the client sends 1) on the Devil's Cauldron's east rim at (46, 540.1, -448), at the top of the ramp
    ///    down into it (a corner of Stingers' play-sheet walk from Icarus Post): 47.8 m from the nearest Granitour pool's
    ///    centre (540153, r15). The Cauldron floor is no place for him: the one way down passes 15 m from 540153 (probe of
    ///    2026-12-06). Its search issues the briefcase (the mission's own, gone at the end either way) and completes 1; The
    ///    Director takes it at the turn-in.
    ///  - TaRapedia's counter is not the client's (no counter text): none.
    ///  - A marker on Trent (r10).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 45 ("Conical" read as the area disc): Area
    ///    Healing Disc 119094 (45-49), Incendiary Staff 12039 (45-49), Incendiary Shotgun 11967 (42-46), Incendiary Blade 12099
    ///    (41-45); one to choose.
    /// </summary>
    public static class AbyssCaseInPointV1
    {
        public const uint MissionId = 1916;
        public const uint Level = 45;
        public const uint Recover = 1;
        public const uint Found = 1;                    // the scenario of Trent's search: one scene result
        public const double MarkerRadius = 10;

        public const uint BriefcaseTemplate = 121864, BriefcaseClass = 29084;   // MisAbyssItemPenumbraBriefcase
        public const string BriefcaseKey = "trents-briefcase";

        public const uint CorpseClass = 24995;          // UsableTreasureDispHumCorpseMaleV01
        public const uint TrentName = 308;              // usablenameoverride "Penumbra Agent Trent"
        public const uint UseArgument = 1;              // usabledata lookup[24995][0] is None: the client sends 1
        public const uint ClosedState = 200, OpenedState = 201;     // USE_TD_STATE_CLOSED, USE_TD_STATE_OPENED
        public const string TrentRole = "cauldron-agent-trent";

        public static readonly ScenePosition TrentAt = new(46f, 540.1f, -448f);

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint HealingDisc = 119094;         // Tool_Avatar_Healing_Disc_Area_UNC_45_to_49
        public const uint IncendiaryStaff = 12039;      // Weapon_Avatar_Staff_Fire_UNC_45_to_49
        public const uint IncendiaryShotgun = 11967;    // Weapon_Avatar_Shotgun_v1_Fire_UNC_42_to_46
        public const uint IncendiaryBlade = 12099;      // Weapon_Avatar_Blade_Fire_UNC_41_to_45

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Case In Point", 19935, N.Walters, P.Director, Level);
            mission.Reward(Experience, Credits, new[] { HealingDisc, IncendiaryStaff, IncendiaryShotgun, IncendiaryBlade });
            mission.Scenario(Found, "Agent Trent's briefcase taken", 1);

            mission.Objective(Recover, 20067, 20068, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Recover);
            mission.Progress(Recover, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Found);
            mission.Action(Recover, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Recover, 1, TrentAt.X, TrentAt.Y, TrentAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1916",
                "Native1 'Recover Agent Trent's Briefcase' 20067/20068, no counter; no objectiveconversation. Texts " +
                "19935-19939. Item class29084 Sealed Penumbra Briefcase (template121864). Usable name 308 'Penumbra Agent Trent'.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Case_In_Point",
                "Giver Lieutenant Walters, reward giver The Director; no requirement; 110000XP, 6600 credits; Prodigy Conical " +
                "Healing Disc, Vextronics Incendiary Staff, ChiTech Incendiary Shotgun, Audiodyne Incendiary Blade.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssCaseInPointV1",
                "Level45. Trent a personal corpse 24995 (name308, arg1, 200->201) on the Devil's Cauldron's east rim (46, -448), 47.8 m " +
                "from the nearest Granitour pool; its search issues the briefcase 121864 (the mission's own) and completes 1. Marker " +
                "r10. Items 119094, 12039, 11967, 12099 (lowest Uncommon, band 45), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The player's own Trent, searched once: the briefcase.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(BriefcaseKey, BriefcaseTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            scene.Actors[TrentRole] = new SceneActorDefinition(TrentRole, SceneActorKind.Object, CorpseClass, TrentAt,
                Orientation: 1.2, InitialObjectState: ClosedState, NameOverrideId: TrentName,
                UseAction: new SceneObjectAction(MissionId, Recover, 1, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{TrentRole}", TrentRole) } };
            scene.Sequences[1] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent($"{TrentRole}-searched", TrentRole, OpenedState),
                    new SetInteractionIntent($"{TrentRole}-done", TrentRole, false)
                },
                Character = { new IssueMissionItemIntent("briefcase-from-trent", MissionId, BriefcaseKey, BriefcaseTemplate, 1) },
                Signals = { new SceneMissionSignal(MissionId, Found, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
