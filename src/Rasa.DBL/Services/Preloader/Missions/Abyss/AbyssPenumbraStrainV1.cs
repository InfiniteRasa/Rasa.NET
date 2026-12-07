using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using S = AbyssSectionFiveNpcsV1;

    /// <summary>
    /// The Penumbra Strain (native mission 1507), Abyss: Researcher Chambers needs a sample of each of Section Five's three
    /// viral weapons, from the three researchers who led the projects, to find the strain that infected the Machina.
    ///
    /// Native: texts 13459-13463 (missionconversation): title "The Penumbra Strain", log 13460 ("Locate the Penumbra Virus Samples
    /// in Section Five, by locating Researcher Davies, Researcher Markham and Reseaarcher Foley."), offer 13461, turn-in 13462,
    /// reminder 13463. Objectives (missionobjective, no counters) 1 "Get Davies' Virus Sample" 14121/14122, 2 "Get Foley's Virus
    /// Sample" 14123/14124, 3 "Get Markham's Virus Sample." 14125/14126. No objective conversation. Item classes 26466-26468
    /// MisAbyssItemVirusSample Davies / Foley / Markham (templates 111203-111205). Usable names 179 "Researcher Foley", 180
    /// "Researcher Davies", 181 "Researcher Markham" (usablenameoverride ABYSS_PN_RESEARCHER_*).
    ///
    /// Sourced: TaRapedia The Penumbra Strain (0.5): giver and completer Penumbra Researcher Chambers, 6,900 credits, requirement
    /// Chambers Of Horror, follow-up The Abyss Looks Into You; three corpses: Davies at the north end, 2nd room; Foley south, 1st
    /// room; Markham south, 2nd room.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46; requires 1344.
    ///  - The three researchers are personal usable corpses (the client's human corpses UsableTreasureDispHumCorpseMale V01-V03,
    ///    24995, 7865, 24989; closed 200, opened 201; argument 1), named 180, 179, 181, as Ashen's Fallen Soldiers (1263). Rooms
    ///    counted from the pad B corridor: Davies in the north block's large room (its south end, 37 m from the Super Soldier),
    ///    Foley in the south block's first room (x -792..-768), Markham in its second (x -832..-808), each beside the pillar line.
    ///    One use gives that researcher's sample and completes his objective; Chambers takes the samples at the turn-in; an
    ///    abandon takes them and the corpses.
    ///  - A marker on each researcher (r8).
    ///  - 130,000 XP, 6,900 credits (TaRapedia). The items: the lowest Uncommon template of four weapon kinds in the band of
    ///    level 45: Sonic Grenade Launcher 12007, Electric Pistol 11927, Kinetic Staff 12035, Pulse Rocket Launcher 12093; one to
    ///    choose.
    /// </summary>
    public static class AbyssPenumbraStrainV1
    {
        public const uint MissionId = 1507;
        public const uint Level = AbyssProductRecallV1.Level;
        public const uint Davies = 1, Foley = 2, Markham = 3;
        public const uint Taken = 1;                    // the scenario of the researchers' uses: one scene result each
        public const double MarkerRadius = 8;
        public const uint UseArgument = 1;              // usabledata lookup[class][0] is None: the client sends 1
        public const uint ClosedState = 200, OpenedState = 201;     // USE_TD_STATE_CLOSED, USE_TD_STATE_OPENED

        /// <summary>Each researcher by objective: his corpse class, name, place, sample template and key.</summary>
        public static readonly (uint Objective, string Name, uint CorpseClass, uint UseName, ScenePosition At, uint Template, uint Class, string Key)[] Researchers =
        {
            (Davies, "davies", 24995, 180, new(-826f, 544.5f, -92f), 111203, 26466, "virus-sample-davies"),
            (Foley, "foley", 7865, 179, new(-776f, 544.5f, -216f), 111204, 26467, "virus-sample-foley"),
            (Markham, "markham", 24989, 181, new(-816f, 544.5f, -216f), 111205, 26468, "virus-sample-markham")
        };

        public const uint Experience = 130000;
        public const uint Credits = 6900;
        public const uint SonicGrenadeLauncher = 12007; // Weapon_Avatar_GrenadeLauncher_Sonic_UNC_45_to_49
        public const uint ElectricPistol = 11927;       // Weapon_Avatar_Pistol_Electric_UNC_45_to_49
        public const uint KineticStaff = 12035;         // Weapon_Avatar_Staff_Physical_UNC_45_to_49
        public const uint PulseRocketLauncher = 12093;  // Weapon_Avatar_RocketLauncher_EMP_UNC_44_to_48

        public static string Role(string name) => $"section-five-researcher-{name}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Penumbra Strain", 13459, S.Chambers, S.Chambers, Level);
            mission.Reward(Experience, Credits, new[] { SonicGrenadeLauncher, ElectricPistol, KineticStaff, PulseRocketLauncher });
            mission.Prerequisite(AbyssChambersOfHorrorV1.MissionId);
            mission.Scenario(Taken, "A virus sample taken from a researcher", (uint)Researchers.Length);

            foreach (var (objective, _, _, _, at, _, _, _) in Researchers)
            {
                mission.Objective(objective, 14119 + 2 * objective, 14120 + 2 * objective, objective - 1, MissionObjectiveState.Incomplete);
                mission.Transition(objective);
                mission.Progress(objective, MissionProgressEventKind.ScenarioEvent, objective, null, counter: Taken);
                mission.Action(objective, 1, MissionActionKind.GrantReward, reward: 1);
                mission.Indicator(objective, objective, at.X, at.Y, at.Z, MarkerRadius);
            }

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1507",
                "Native1 'Get Davies' Virus Sample' 14121/14122, 2 Foley's 14123/14124, 3 Markham's 14125/14126, no counters; no " +
                "objectiveconversation. Texts 13459-13463 (Chambers'). Item classes 26466-26468 (templates 111203-111205). Usable " +
                "names 179 Foley, 180 Davies, 181 Markham.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Penumbra_Strain",
                "Giver/completer Penumbra Researcher Chambers, 6900 credits, requirement Chambers Of Horror, follow-up The Abyss Looks " +
                "Into You; Davies north end 2nd room, Foley south 1st room, Markham south 2nd room.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssPenumbraStrainV1",
                "Level46; requires 1344. Three personal corpses (24995, 7865, 24989; names 180, 179, 181; arg1; 200->201): Davies in the " +
                "north large room, Foley and Markham in the south block's first and second rooms; a use gives that sample and " +
                "completes its objective; Chambers takes them. Markers r8. 130000XP, 6900 credits. Weapons 12007, 11927, 12035, " +
                "12093 (lowest Uncommon, band 45), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The player's own three dead researchers, each searched once for his sample.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Items = new()
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            foreach (var (objective, name, corpseClass, useName, at, template, _, key) in Researchers)
            {
                var role = Role(name);
                scene.Items.Add(new MissionItemBinding(key, template, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove));
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, corpseClass, at,
                    Orientation: objective * 1.9, InitialObjectState: ClosedState, NameOverrideId: useName,
                    UseAction: new SceneObjectAction(MissionId, objective, objective, UseArgument));
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[objective] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-searched", role, OpenedState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    },
                    Character = { new IssueMissionItemIntent($"{role}-sample", MissionId, key, template, 1) },
                    Signals = { new SceneMissionSignal(MissionId, Taken, objective) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
