using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Spy On Something (native mission 1562), Ligo Thunderhead: Captain Howry at E-104 gives the player a stack of blank discs
    /// to swap for the data discs in the four surveillance monitors Corporal MacGruber set up in the field.
    ///
    /// Native: texts 14221-14225 (missionconversation): log "Captain Howry at E104 in Ligo Thunderhead wants you to collect Data
    /// from Surveillance Monitors. Replace the data discs with blanks.", offer "... I had Corporal MacGruber set up some
    /// surveillance monitors out in the field to track the enemy's movements. ... take this stack of blank discs to replace the
    /// data you need to collect.", turn-in "I guess you're good enough to do a simple task at least. ...", reminder "Did you need
    /// me to explain how to do your job? ..."; objectives (missionobjective) 1 "Collect Surveillance Disc 'L'" 14289/14290, 2
    /// "Replace Data Discs" 14297/14298 counter 14299 "Discs Replaced", 3 "Collect Surveillance Disc 'M" 14291/14292, 4 'N'
    /// 14293/14294, 5 'O' 14295/14296. No objective conversation. Item classes 26472-26475 "Surveillance Data 'L'" .. "'O'"
    /// (templates 111209-111212), 26476 "Blank Surveillance Disk" (111213). Usable names 182-185 "Surveillance Monitor 'L'" ..
    /// "'O'" (usablenameoverride THUNDERHEAD_SURVEILANCE_MONITOR_L .. _O); marker names 262-265 "Surveillance Monitor 'L'" ..
    /// "'O'" (missionobjectiveindicatorlanguage). Name 9198 Howry.
    ///
    /// Sourced: TaRapedia Spy On Something: giver and reward giver Captain Howry (E-104); requires Babysitting; 90,000 XP, 6,150
    /// credits; one of Luminar Mech Armor Vest (icon 5), Wellcare Stealth Armor Boots (4), Titan Hazmat Armor Vest (5), Voltrox
    /// Reflective Armor Gloves (2); each disc "x/1" with the item's icon. Patch notes of 13 November 2007: "New Opening Dialog
    /// for 'Spy on Something'".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (decision D3).
    ///  - Four blank discs a mission item (AssignmentIssued, 4) given at the accept. Four personal monitors, one per letter, all
    ///    open from the accept, any order: the client's human monitor UsableTwoStateHumComputerV01V06 9478 (off 55, on 56;
    ///    usabledata lookup[9478][0] 1: the client sends 1; as Ashen's 1277 consoles), named 182-185 by override (the client has
    ///    no surveillance monitor class of its own: decision D6). A use takes one blank and gives the letter's data disc, turns
    ///    the monitor on and closes it, and passes one scene result: the letter's objective completes, and 2 counts the four
    ///    distinct monitors (counter 1, n/4). The data discs carry the item counter on their objectives (x/1, TaRapedia); Howry
    ///    takes them at the turn-in, an abandon takes discs and monitors.
    ///  - The monitors in the valley west of E-104's entrance, where the Thrax pools are (ThunderheadSubstationNpcsV1): each on
    ///    the client's floor and the navmesh, seen from 16 of 16 places 2 m round it, 34 m and more outside every hostile pool's
    ///    circle, walked to on the client floor from the entrance (probe of 2026-11-15). A marker (r8) on each, keyed by the
    ///    client's names 262-265, and one over the four for 2 (their middle, a radius that takes in all four).
    ///  - The items: TaRapedia's names read as kind, slot and version (the icon number), the lowest template of that version in
    ///    the band of level 42 (client entityclass names): Mech V05 Vest 35149 (40-44, Rare: the version has only Rare), Stealth
    ///    V04 Boots 40114 (40-44, Uncommon), Hazmat V05 Vest 23191 (39-43, Rare), Reflective V02 Gloves 35740 (39-43, Uncommon);
    ///    one to choose.
    /// </summary>
    public static class ThunderheadSpyOnSomethingV1
    {
        public const uint MissionId = 1562;
        public const uint Level = 42;
        public const uint Howry = N.Howry;
        public const uint Replace = 2;
        public const uint Monitors = 4;
        public const uint Collected = 1;                // the scenario of the monitors' uses: one scene result per monitor

        public const uint BlankTemplate = 111213, BlankClass = 26476;
        public const string BlankKey = "blank-surveillance-disk";
        public const uint MonitorClass = 9478;          // UsableTwoStateHumComputerV01V06
        public const uint UseArgument = 1;              // usabledata lookup[9478][0]: 1
        public const uint OffState = 55, OnState = 56;
        public const double MarkerRadius = 8;

        /// <summary>The four monitors: letter, objective, its texts, the data disc's template and class, usable name, marker name, place, facing.</summary>
        public static readonly (char Letter, uint Objective, uint Name, uint Body, uint Template, uint Class, uint UseName, uint MarkerName, ScenePosition At, double Orientation)[] Discs =
        {
            ('L', 1, 14289, 14290, 111209, 26472, 182, 262, new(840f, 427.2f, 555f), 0.0),
            ('M', 3, 14291, 14292, 111210, 26473, 183, 263, new(810f, 427.37f, 600f), 0.0),
            ('N', 4, 14293, 14294, 111211, 26474, 184, 264, new(716f, 415.62f, 555f), 0.0),
            ('O', 5, 14295, 14296, 111212, 26475, 185, 265, new(765f, 419.2f, 515f), 0.0)
        };

        /// <summary>2's marker over the four monitors: their middle (the navmesh ground) and a radius that takes in all four.</summary>
        public static readonly (double X, double Y, double Z) FieldAt = (783, 420.24, 556);
        public const double FieldRadius = 70;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint MechVest = 35149;             // Armor_T3_Mech_V05_RAR_Vest_40_to_44
        public const uint StealthBoots = 40114;         // Armor_T3_Stealth_V04_UNC_Boots_40_to_44
        public const uint HazmatVest = 23191;           // Armor_T2_Hazmat_V05_RAR_Vest_39_to_43
        public const uint ReflectiveGloves = 35740;     // Armor_T2_Reflective_V02_UNC_Gloves_39_to_43

        public static string DataKey(char letter) => $"surveillance-data-{char.ToLowerInvariant(letter)}";
        public static string MonitorRole(char letter) => $"surveillance-monitor-{char.ToLowerInvariant(letter)}";
        public static uint MonitorSequence(int index) => 1 + (uint)index;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Spy On Something", 14221, Howry, Howry, Level);
            mission.Reward(Experience, Credits, new[] { MechVest, StealthBoots, HazmatVest, ReflectiveGloves });
            mission.Prerequisite(ThunderheadBabysittingV1.MissionId);
            mission.Scenario(Collected, "A surveillance disc swapped for a blank", Monitors);

            for (var index = 0; index < Discs.Length; index++)
            {
                var disc = Discs[index];
                var step = (uint)index + 1;
                mission.Objective(disc.Objective, disc.Name, disc.Body, (uint)index, MissionObjectiveState.Incomplete);
                mission.Transition(disc.Objective);
                mission.Progress(disc.Objective, MissionProgressEventKind.ScenarioEvent, step, null, counter: Collected);
                mission.NamedIndicator(disc.Objective, disc.MarkerName, disc.At.X, disc.At.Y, disc.At.Z, MarkerRadius);
            }
            mission.Objective(Replace, 14297, 14298, (uint)Discs.Length, MissionObjectiveState.Incomplete, counterTextId: 14299);
            mission.Transition(Replace);
            for (var step = 1U; step <= Monitors; step++)
                mission.Progress(Replace, MissionProgressEventKind.ScenarioEvent, step, Monitors, counter: Collected, trigger: step);
            mission.Action(Replace, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Replace, 1, FieldAt.X, FieldAt.Y, FieldAt.Z, FieldRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1562",
                "Native1 'Collect Surveillance Disc L' 14289/14290, 2 'Replace Data Discs' 14297/14298 counter14299, 3 'M' " +
                "14291/14292, 4 'N' 14293/14294, 5 'O' 14295/14296; no objectiveconversation. Texts 14221-14225. Items classes " +
                "26472-26475 (templates111209-111212), blank 26476 (111213). Usable names 182-185, marker names 262-265.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Spy_On_Something",
                "Giver/reward giver Captain Howry (E-104); requires Babysitting; 90000XP, 6150 credits; Luminar Mech Armor Vest 5, " +
                "Wellcare Stealth Armor Boots 4, Titan Hazmat Armor Vest 5, Voltrox Reflective Armor Gloves 2; each disc x/1.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadSpyOnSomethingV1",
                "Level42 estimated. Four blanks at the accept; four personal monitors 9478 (arg1; 55->56) named 182-185 in the " +
                "valley west of E-104, any order; a use takes a blank, gives the letter's disc, completes its objective; 2 counts " +
                "4 (counter 1). Markers 262-265 r8, one r70 over the four. Items 35149, 40114, 23191, 35740, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The blanks issued at the accept and the player's own four monitors in the valley.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(BlankKey, BlankTemplate, MissionItemScope.AssignmentIssued, Monitors,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("howry-gives-the-blanks", MissionId, BlankKey, BlankTemplate, Monitors) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            for (var index = 0; index < Discs.Length; index++)
            {
                var disc = Discs[index];
                var role = MonitorRole(disc.Letter);
                var sequence = MonitorSequence(index);
                scene.Items.Add(new MissionItemBinding(DataKey(disc.Letter), disc.Template, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove,
                    CounterObjectiveId: disc.Objective));
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, MonitorClass, disc.At,
                    Orientation: disc.Orientation, InitialObjectState: OffState, NameOverrideId: disc.UseName,
                    UseAction: new SceneObjectAction(MissionId, disc.Objective, sequence, UseArgument));
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-swapped", role, OnState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    },
                    Character =
                    {
                        new ConsumeMissionItemIntent($"{role}-takes-a-blank", MissionId, BlankKey, 1, MissionItemScope.AssignmentIssued),
                        new IssueMissionItemIntent($"{role}-gives-its-disc", MissionId, DataKey(disc.Letter), disc.Template, 1)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Collected, (uint)index + 1) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
