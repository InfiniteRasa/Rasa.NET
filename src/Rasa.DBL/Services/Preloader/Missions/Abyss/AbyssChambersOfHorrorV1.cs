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
    /// Chambers Of Horror (native mission 1344), Abyss: Researcher Chambers wants Section Five's Machina production chambers
    /// destroyed before the infected Machina in them are fully formed.
    ///
    /// Native: texts 10972-10976 (missionconversation): title "Chambers Of Horror", log 10973 ("Destroy 20 Machina sleeping
    /// chambers before the Machina within are fully formed."), offer 10974 ("... Destroy those chambers, agent!"), turn-in 10975.
    /// Objective (missionobjective) 1 "Destroy 20 Machina Chambers" 13884/13885, counter 13886 "Machina Chambers Destroyed". No
    /// objective conversation. Usable name 178 "Penumbra Machina Chamber" (usablenameoverride ABYSS_MACHINA_CHAMBERS).
    ///
    /// Sourced: TaRapedia Chambers of Horror (0.5): giver and completer Penumbra Researcher Chambers, 6,900 credits, follow-up
    /// 1507; the targets are "Machina Pods" on the walls of Section 5 with high HP; the text says 15, the counter needed 20 (bug
    /// box 2007-12; the client counter: 20). The TaRapedia Penumbra page: 1342 → 1344 → 1507.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46; requires 1342.
    ///  - 24 personal chambers: the client's UsableInertDestHumPenumbraThraxMachinaTankV01 (26406, aug 41, a Penumbra Thrax Machina
    ///    tank) named 178, intact 110, destroyed 2 (as the Marshes kiosks' class), 800 hit points ("high HP"). Four against the
    ///    side walls of six of Section Five's rooms (north A, B, C; south D, E and the long room); any 20 complete 1 (the
    ///    counter n/20).
    ///  - A marker on each block (r40).
    ///  - 130,000 XP, 6,900 credits (TaRapedia). The items: the lowest Uncommon template of four weapon kinds in the band of
    ///    level 45: Electric Staff 12045, Incendiary Grenade Launcher 11997, Sonic Pistol 11917, Incendiary Shotgun (v3) 122801;
    ///    one to choose.
    /// </summary>
    public static class AbyssChambersOfHorrorV1
    {
        public const uint MissionId = 1344;
        public const uint Level = AbyssProductRecallV1.Level;
        public const uint Destroy = 1;
        public const uint Destroyed = 1;                // the scenario: one event per chamber
        public const uint Needed = 20;
        public const double MarkerRadius = 40;

        public const uint ChamberClass = 26406;         // UsableInertDestHumPenumbraThraxMachinaTankV01
        public const uint ChamberName = 178;            // usablenameoverride ABYSS_MACHINA_CHAMBERS "Penumbra Machina Chamber"
        public const uint ChamberHitPoints = 800, IntactState = 110, DestroyedState = 2;

        /// <summary>The chambers, four to a room against its side walls: north A, B, C, south D, E, the south long room.</summary>
        public static readonly ScenePosition[] ChambersAt =
        {
            new(-830.5f, 544.5f, -114f), new(-830.5f, 544.5f, -122f), new(-809.5f, 544.5f, -114f), new(-809.5f, 544.5f, -122f),
            new(-790.5f, 544.5f, -114f), new(-790.5f, 544.5f, -122f), new(-769.5f, 544.5f, -114f), new(-769.5f, 544.5f, -122f),
            new(-790.5f, 544.5f, -86f), new(-790.5f, 544.5f, -94f), new(-769.5f, 544.5f, -86f), new(-769.5f, 544.5f, -94f),
            new(-830.5f, 544.5f, -182f), new(-830.5f, 544.5f, -190f), new(-809.5f, 544.5f, -182f), new(-809.5f, 544.5f, -190f),
            new(-790.5f, 544.5f, -182f), new(-790.5f, 544.5f, -190f), new(-769.5f, 544.5f, -182f), new(-769.5f, 544.5f, -190f),
            new(-830.5f, 544.5f, -230f), new(-830.5f, 544.5f, -246f), new(-809.5f, 544.5f, -230f), new(-809.5f, 544.5f, -246f)
        };

        /// <summary>The markers: the north block and the south block.</summary>
        public static readonly (double X, double Y, double Z)[] Markers = { (-800.0, 544.5, -104.0), (-800.0, 544.5, -200.0) };

        public const uint Experience = 130000;
        public const uint Credits = 6900;
        public const uint ElectricStaff = 12045;        // Weapon_Avatar_Staff_Electric_UNC_45_to_49
        public const uint IncendiaryGrenadeLauncher = 11997;    // Weapon_Avatar_GrenadeLauncher_Fire_UNC_45_to_49
        public const uint SonicPistol = 11917;          // Weapon_Avatar_Pistol_Sonic_UNC_45_to_49
        public const uint IncendiaryShotgun = 122801;   // Weapon_Avatar_Shotgun_v3_Fire_UNC_44_to_48

        public static string ChamberRole(int index) => $"section-five-machina-chamber-{index + 1}";
        public static uint ChamberSequence(int index) => 1 + (uint)index;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Chambers Of Horror", 10972, S.Chambers, S.Chambers, Level);
            mission.Reward(Experience, Credits, new[] { ElectricStaff, IncendiaryGrenadeLauncher, SonicPistol, IncendiaryShotgun });
            mission.Prerequisite(AbyssCrisisInSectionFiveV1.MissionId);

            mission.Objective(Destroy, 13884, 13885, 0, MissionObjectiveState.Incomplete, counterTextId: 13886);
            mission.Scenario(Destroyed, "A Machina chamber destroyed", (uint)ChambersAt.Length);
            mission.Transition(Destroy);
            for (var chamber = 1U; chamber <= ChambersAt.Length; chamber++)
                mission.Progress(Destroy, MissionProgressEventKind.ScenarioEvent, chamber, Needed, counter: Destroyed, trigger: chamber);
            mission.Action(Destroy, 1, MissionActionKind.GrantReward, reward: 1);
            var marker = 1U;
            foreach (var at in Markers)
                mission.Indicator(Destroy, marker++, at.X, at.Y, at.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1344",
                "Native1 'Destroy 20 Machina Chambers' 13884/13885 counter13886 'Machina Chambers Destroyed'; no objectiveconversation. " +
                "Texts 10972-10976 (Chambers'; the production chambers in Section Five). Usable name 178 'Penumbra Machina Chamber'.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Chambers_Of_Horror",
                "Giver/completer Penumbra Researcher Chambers, 6900 credits, follow-up The Penumbra Strain; targets Machina Pods on " +
                "the walls of Section 5, high HP; text 15, counter 20 (bug box 2007-12).");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssChambersOfHorrorV1",
                "Level46; requires 1342. 24 personal destructibles 26406 named 178 (800HP, 110->2), four against the side walls of six " +
                "Section Five rooms; any 20 complete 1 (n/20). Markers r40 on the two blocks. 130000XP, 6900 credits. Weapons 12045, " +
                "11997, 11917, 122801 (lowest Uncommon, band 45), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The player's own 24 chambers in Section Five, each counted once when destroyed.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            for (var index = 0; index < ChambersAt.Length; index++)
            {
                var role = ChamberRole(index);
                var sequence = ChamberSequence(index);
                // A quarter turn each way: the west wall's two face east, the east wall's two face west (ESTIMATE: the model's front).
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, ChamberClass, ChambersAt[index],
                    Orientation: index % 4 < 2 ? 1.5707963268 : -1.5707963268,
                    InitialObjectState: IntactState, NameOverrideId: ChamberName,
                    Destruction: new SceneObjectDestruction(MissionId, Destroy, sequence, ChamberHitPoints, DestroyedState));
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"destroy-{role}", role, DestroyedState),
                        new SetInteractionIntent($"disable-{role}", role, false)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Destroyed, (uint)index + 1) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
