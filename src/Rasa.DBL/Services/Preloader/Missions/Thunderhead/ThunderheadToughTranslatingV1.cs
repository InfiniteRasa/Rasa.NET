using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;

    /// <summary>
    /// Tough Translating (native mission 1882), Ligo Thunderhead: Field Sgt. Eiserloh in Vashtar Pass sends the player into the
    /// Eloh chamber east of his camp to read an Eloh obelisk's symbols, then works the meaning out with the player, symbol by
    /// symbol.
    ///
    /// Native: texts 19233-19237 (missionconversation): log "Field Sgt Eiserloh from deep inside Vashtar Pass wants you to
    /// translate the symbols on any Eloh Obelisk located inside the Eloh chamber within the pass.", offer "... My little squad
    /// here was sent to study the artifacts in the Eloh chamber just to the east of here. ...", turn-in "Hmmm... 'Everyone Plant
    /// Love Seeds Or Disperse'? ...", 19237; objectives (missionobjective) 1 "Translate the Eloh Obelisk" 19238/19239 counter
    /// 19240 "CheckCounter", 2-8 "Inc 1 to 2" .. "Inc Check to 1" 19270-19283 (the client's own page counters, hidden), 9 "Enter
    /// Eloh Chamber" 19407/19408. Objective conversation (1882, 1) package 2350 (Eiserloh), the quiz: variants 836-841 a page
    /// each (slot 3 the question, slots 4-6 three choices), 842 "That's it! You've translated it!" (19429), 843 "That can't be
    /// right. ..." (19425) with one choice "Let's try again." (19426; slots 5 and 6 empty, 19427 and 19428). The pages' right
    /// choices spell the turn-in's line and the obelisk's signs on the map (ArchElohObeliskV02 at (1048, 444.8, 251): Everyone,
    /// Plant, Love, Seeds, Or, Dispersion): 836 Everyone (1 of Everyone / Nobody / They), 837 Plant (3 of Want / Take / Plant),
    /// 838 Love (3 of Need / Heart / Love), 839 Seeds (2 of Holes / Seeds / Roots), 840 Or (1 of Or / And / Nor), 841 Disperse
    /// (1 of Disperse / Die / Live). Marker name 384 "Eloh Chamber". Name 10313 Eiserloh.
    ///
    /// Sourced: TaRapedia Tough Translating (0.5): giver and reward giver Field Sgt. Eiserloh; requires "Supply Run" (ESTIMATE:
    /// the client has no mission of that name; Eiserloh's other mission is Supply Pass 1883); 90,000 XP, 6,150 credits; one of an
    /// Area Repair Tool, an EMP Torqueshell Rifle, an Electric Pistol, a Virulent Disperser. TaRapedia Logos: Night, Place, Hold
    /// open the chamber's gate (the map's ArchElohCorridorCoupler at (992, 445, 251) bears those three signs).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); requires 1883. Hidden 2-8 are left out: the server keeps the page in its own flags (1882001 the page
    ///    1-7, 1882002 a wrong answer given), reset at each accept, as Pools' Spy Networking's menu (PoolsSpyNetworkingV1).
    ///  - 9 first: an area (r15) at the foot of the chamber's corridor (the pass's floor, 70 m west of the gate), under the
    ///    client's 384. The gate's Logos lock is not built (no server object takes Logos), the chamber's floor is not joined to the
    ///    corridor's on the navmesh, and the corridor's last climb (a 57 degree band at (951.6, 258.8)) fails the client-floor
    ///    walk check: the player stops at the corridor's foot (deviation).
    ///  - 1 opens at 9: Eiserloh's six pages in turn (a choice topic each, on the page's flag); each answer sets the next page, a
    ///    wrong one the wrong flag too; after page 6: no wrong answer, 842 completes 1; a wrong one, 843 ("Let's try again.",
    ///    both choices) puts the quiz back at page 1. After each answer the talk ends; the player opens Eiserloh again for the
    ///    next page (the server's choice topics end the talk).
    ///  - Markers: 384 at the corridor's foot (r15), Eiserloh (r8).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 42 (client entityclass names): Area Repair
    ///    Tool 119334 (40-44), EMP Torqueshell Rifle 49596 (38-42), Electric Pistol 14534 (40-44), Virulent Disperser 12077
    ///    (42-46); one to choose.
    /// </summary>
    public static class ThunderheadToughTranslatingV1
    {
        public const uint MissionId = 1882;
        public const uint Level = 42;
        public const uint Eiserloh = B.Eiserloh, Package = B.EiserlohPackage;
        public const uint Translate = 1, EnterChamber = 9;
        public const uint ChamberArea = 1;
        public const uint ChamberMarker = 384;          // missionobjectiveindicatorlanguage "Eloh Chamber"
        public const double ChamberRadius = 15, ChamberHeight = 8, NpcMarkerRadius = 8;
        public static readonly (double X, double Y, double Z) ChamberAt = (920, 427.6, 262.3);

        public const uint PageFlag = 1882001, WrongFlag = 1882002;
        public const uint FirstPage = 1, Pages = 6, AfterLast = Pages + 1;
        public const uint Translated = 842, TryAgain = 843;
        public const uint DoneTransition = 1, RetryTransition = 30;

        /// <summary>The quiz's pages in turn: the client's variant, its right choice (1-3).</summary>
        public static readonly (uint Variant, int Right)[] Quiz =
        {
            (836, 1),   // 19417: Everyone
            (837, 3),   // 19413: Plant
            (838, 3),   // 19421: Love
            (839, 2),   // 19409: Seeds
            (840, 1),   // 19434: Or
            (841, 1)    // 19430: Disperse
        };

        /// <summary>Page <paramref name="page"/>'s transitions (1-based): the right answer's and the wrong answers'.</summary>
        public static uint RightTransition(uint page) => 10 + page;
        public static uint WrongTransition(uint page) => 20 + page;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint AreaRepairTool = 119334;      // Tool_Avatar_Field_Repair_Area_UNC_40_to_44
        public const uint EmpTorqueshell = 49596;       // Weapon_Avatar_Torqueshell_Rifle_EMP_UNC_38_to_42
        public const uint ElectricPistol = 14534;       // Weapon_Avatar_Pistol_Electric_UNC_40_to_44
        public const uint VirulentDisperser = 12077;    // Weapon_Avatar_PropellantGun_Virulent_UNC_42_to_46

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Tough Translating", 19233, Eiserloh, Eiserloh, Level);
            mission.Reward(Experience, Credits, new[] { AreaRepairTool, EmpTorqueshell, ElectricPistol, VirulentDisperser });
            mission.Prerequisite(ThunderheadSupplyPassV1.MissionId);
            mission.Area(ChamberArea, ThunderheadMissionDataV1.MapContextId, ChamberAt.X, ChamberAt.Y, ChamberAt.Z, ChamberRadius, ChamberHeight);

            mission.Objective(EnterChamber, 19407, 19408, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Translate, 19238, 19239, 1, MissionObjectiveState.Inactive, counterTextId: 19240);

            mission.Transition(EnterChamber);
            mission.EnterArea(EnterChamber, ChamberArea);
            mission.Action(EnterChamber, 1, MissionActionKind.RevealObjective, targetObjective: Translate);
            mission.Action(EnterChamber, 2, MissionActionKind.ActivateObjective, targetObjective: Translate, state: MissionObjectiveState.Incomplete);
            mission.NamedIndicator(EnterChamber, ChamberMarker, ChamberAt.X, ChamberAt.Y, ChamberAt.Z, ChamberRadius);

            // The pages: each answer leaves 1 open and sets the next page; a wrong one sets the wrong flag too.
            for (var page = FirstPage; page <= Pages; page++)
            {
                var variant = Quiz[page - 1].Variant;
                var right = RightTransition(page);
                mission.Transition(Translate, right, right, MissionObjectiveState.Incomplete);
                mission.Conversation(Translate, Package, variant, right);
                mission.Action(Translate, 1, MissionActionKind.SetPlayerFlag, playerFlag: PageFlag, playerFlagValue: page + 1, transition: right);
                var wrong = WrongTransition(page);
                mission.Transition(Translate, wrong, wrong, MissionObjectiveState.Incomplete);
                mission.Conversation(Translate, Package, variant, wrong);
                mission.Action(Translate, 1, MissionActionKind.SetPlayerFlag, playerFlag: PageFlag, playerFlagValue: page + 1, transition: wrong);
                mission.Action(Translate, 2, MissionActionKind.SetPlayerFlag, playerFlag: WrongFlag, playerFlagValue: 1, transition: wrong);
            }
            // After page 6: translated (842) or back to page 1 (843).
            mission.Transition(Translate, DoneTransition, DoneTransition);
            mission.Conversation(Translate, Package, Translated, DoneTransition);
            mission.Action(Translate, 1, MissionActionKind.GrantReward, reward: 1, transition: DoneTransition);
            mission.Transition(Translate, RetryTransition, RetryTransition, MissionObjectiveState.Incomplete);
            mission.Conversation(Translate, Package, TryAgain, RetryTransition);
            mission.Action(Translate, 1, MissionActionKind.SetPlayerFlag, playerFlag: PageFlag, playerFlagValue: FirstPage, transition: RetryTransition);
            mission.Action(Translate, 2, MissionActionKind.SetPlayerFlag, playerFlag: WrongFlag, playerFlagValue: 0, transition: RetryTransition);
            mission.Indicator(Translate, 1, B.EiserlohAt.X, B.EiserlohAt.Y, B.EiserlohAt.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1882",
                "Native1 'Translate the Eloh Obelisk' 19238/19239 counter19240, 2-8 page counters 19270-19283 (hidden), 9 'Enter " +
                "Eloh Chamber' 19407/19408; objectiveconversation 1882,1 pkg2350 variants 836-841 (pages: 836 Everyone, 837 Plant, " +
                "838 Love, 839 Seeds, 840 Or, 841 Disperse), 842 'That's it!', 843 'Let's try again.'. Texts 19233-19237. " +
                "Indicator name 384 'Eloh Chamber'. Name 10313 Eiserloh.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Tough_Translating",
                "Giver/reward giver Field Sgt. Eiserloh (Vashtar Pass); requires 'Supply Run'; 90000XP, 6150 credits; an Area " +
                "Repair Tool, an EMP Torqueshell Rifle, an Electric Pistol, a Virulent Disperser. Logos Night, Place, Hold open the gate.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadToughTranslatingV1",
                "Level42 estimated; requires 1883. 9 an area at the chamber corridor's foot (920, 427.6, 262.3) r15 (the gate's " +
                "Logos lock not built, the corridor's last climb and the chamber not walkable); 1 opens at 9: six choice pages at Eiserloh by " +
                "flags 1882001 (page) and 1882002 (wrong), reset at the accept; 842 completes 1, 843 starts again; 2-8 left out. " +
                "Markers 384 r15, Eiserloh r8. Items 119334, 49596, 14534, 12077 (lowest Uncommon, band 42), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The quiz's topics on Eiserloh's package; its flags reset at the accept.</summary>
        public static MissionSceneDefinition Scene()
        {
            var wrong = new FlagRequirement(WrongFlag, 1);
            var dialogue = new List<MissionDialogueTopicDefinition>();
            for (var page = FirstPage; page <= Pages; page++)
            {
                var (variant, right) = Quiz[page - 1];
                var choices = new Dictionary<int, uint>();
                for (var choice = 1; choice <= 3; choice++)
                    choices[choice] = choice == right ? RightTransition(page) : WrongTransition(page);
                dialogue.Add(new(Translate, Package, variant, MissionDialogueKind.Choice, choices: choices,
                    requirement: new FlagRequirement(PageFlag, page)));
            }
            dialogue.Add(new(Translate, Package, Translated, MissionDialogueKind.Completion, transitionId: DoneTransition,
                requirement: new AllRequirements(new MissionRequirement[] { new FlagRequirement(PageFlag, AfterLast), new NotRequirement(wrong) })));
            dialogue.Add(new(Translate, Package, TryAgain, MissionDialogueKind.Choice,
                choices: new Dictionary<int, uint> { [1] = RetryTransition, [2] = RetryTransition },
                requirement: new AllRequirements(new MissionRequirement[] { new FlagRequirement(PageFlag, AfterLast), wrong })));

            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Dialogue = dialogue
            };
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                Character =
                {
                    new SetCharacterFlagIntent("quiz-at-page-one", PageFlag, FirstPage),
                    new SetCharacterFlagIntent("quiz-no-wrong-answer", WrongFlag, null)
                }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
