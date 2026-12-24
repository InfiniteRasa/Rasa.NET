using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;
using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Plateau;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Tampeii Settlement. The two bot types share the kill counter. Only a hostile human copy,
    /// summoned by a Reconstructor in combat, can supply Dalton's samples. The player's own clones
    /// and the Wardens have no claim on the DNA drop.
    /// </summary>
    public static class AbyssSettlementV1
    {
        private const uint Map = AbyssMissionDataV1.MapContextId;
        public const uint Tooflas = 810030, Parmo = 810031, Marzo = 810032, Monlo = 510054, Dalton = 510059;
        public const uint Warden = 810033, Reconstructor = 810034, HumanClone = 810035, Nyogthu = 810036;
        public const uint TwistedMetal = 1441, CloneFall = 1932, LurkingFear = 1343;
        private const uint CopyTarget = 810034, CloneRifle = 810035;
        internal const string ListPage = "Tampeii_Settlement_mission_list";

        public static readonly ScenePosition Lair = new(334, 536.64f, -333);
        public static readonly ScenePosition[] Bots =
        {
            new(471, 568.97f, 42), new(573, 566.15f, -39),
            new(519, 567.28f, -90), new(546, 576.62f, 44)
        };

        // ESTIMATE. Brann outfits from the two existing Zupas/traders. The normal bots use
        // Crucible's two Warden attacks and Reconstructor weapon. Nyogthu uses the Lasher bite.
        private static AbyssEncounterV1 Actors => new(Map)
        {
            Contacts =
            {
                new(Tooflas, "Labbna Zupa Tooflas - Tampeii", 9619, 510053, new(356, 528.28f, -112)),
                new(Parmo, "Top Khana Enforcer Parmo - Tampeii", 9618, Monlo, new(350, 529.03f, -104)),
                new(Marzo, "Larai Enforcer Marzo - Tampeii", 9695, Monlo, new(342, 527.72f, -114))
            },
            Enemies =
            {
                new(Warden, "Neobot Warden - Tampeii", 9370, 6961, 45, 12200, 380, 53035, 53036),
                new(Reconstructor, "Neobot Reconstructor - Tampeii", 9371, 6960, 45, 11500, 360, CopyTarget, 770015),
                new(HumanClone, "Human Clone - Tampeii", 9126, 10610, 45, 7800, 280, CloneRifle),
                new(Nyogthu, "Nyogthu - Tampeii Cavern", 9694, 7477, 46, 29000, 600, 770008)
            },
            Groups =
            {
                new(810037, Reconstructor, Bots[0], 2), new(810038, Reconstructor, Bots[1], 2),
                new(810039, Warden, Bots[2], 3), new(810040, Warden, Bots[3], 3),
                new(Nyogthu, Nyogthu, Lair, Seconds: 90)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            migration.Sql(CrucibleSql.Guard(PlateauCreatureSqlV1.Action(CopyTarget, "Neobot scan and clone", 444, 1, 0, 40,
                60000, 3000, 0, 0, 0)));
            migration.Sql(CrucibleSql.Guard(PlateauCreatureSqlV1.Action(CloneRifle, "Hostile clone fallback pistol", 1, 133,
                0.5, 24, 1300, 0, 260, 390, 1)));
            Actors.Up(migration);
            Hunt(migration);
            Samples(migration);
            Token(migration);
        }

        private static void Hunt(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, TwistedMetal, "Twisted Metal", 12606, Tooflas, Tooflas, 45);
            mission.Reward(110000, 6600, new uint[] { 12045, 11997, 11917, 122801 });
            mission.Objective(1, 13817, 13818, 0, MissionObjectiveState.Incomplete, counterTextId: 13819);
            mission.Transition(1);
            mission.CountKills(1, 20, Warden, Reconstructor);
            mission.Action(1, 1, MissionActionKind.GrantReward, reward: 1);
            for (var i = 0U; i < Bots.Length; i++)
                mission.Mark(1, Bots[i], i + 1, 12);
            mission.Sources(TwistedMetal, "Twisted Metal 12606, kill 20 Neobots near the ruins, objective 13817/13818, counter 13819. " +
                "Creature names 9619, 9370 and 9371.", ListPage, "Zupa Tooflas offers Twisted Metal.",
                "Level 45, 110000 XP, 6600 credits and a weapon. Both bot types count. Four groups inside the perimeter, " +
                "45 s refill. Model, armour, attacks and exact positions reconstructed from the client map and Crucible bots.");
            mission.Enable(new MissionSceneDefinition { Credit = { [1] = new(MissionCreditMode.NearbyParty, 200) } });
        }

        private static void Samples(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, CloneFall, "Obscene Clone Fall", 20132, Dalton, Dalton, 45);
            mission.Reward(110000, 6600, new uint[] { 19435, 24235, 33362, 39489 });
            mission.Objective(1, 20137, 20138, 0, MissionObjectiveState.Incomplete);
            mission.Transition(1);
            mission.Progress(1, MissionProgressEventKind.ItemAcquired, 29094, 5);
            mission.Action(1, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Mark(1, Bots[0], 1, 12);
            mission.Mark(1, Bots[1], 2, 12);
            mission.Sources(CloneFall, "20132 and 20137/20138. Reconstructors scan their enemies and make hostile copies. " +
                "Clone DNA Sample 29094/121897. Actions 443 and 444, name 9126.", ListPage, "Dalton offers Obscene Clone Fall.",
                "Level 45, 110000 XP, 6600 credits and armour. One copy at a time per Reconstructor, human clone models, " +
                "the scanned appearance, a fallback pistol and one personal sample per corpse, retained on abandon.");
            mission.Enable(new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { 1 },
                Items = new() { AbyssObjectivesV1.Drop("clone-dna", 121897, 5, HumanClone) }
            });
        }

        private static void Token(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, LurkingFear, "The Lurking Fear", 10967, Marzo, Marzo, 46);
            mission.Reward(120000, 6900, new uint[] { 12129, 12057, 12013, 11957 });
            mission.Objective(1, 13336, 13337, 0, MissionObjectiveState.Incomplete);
            mission.Transition(1);
            mission.Progress(1, MissionProgressEventKind.ItemAcquired, 26391, 1);
            mission.Action(1, 1, MissionActionKind.GrantReward, reward: 1);
            mission.NamedIndicator(1, 233, Lair.X, Lair.Y, Lair.Z, 10);
            mission.Sources(LurkingFear, "10967, 13336/13337. Nyogthu 9694 is a mutated Lasher. Marzo 9695 wants his Larai Token " +
                "26391/111138. Indicator 233 names the lair.", ListPage, "Enforcer Marzo offers The Lurking Fear.",
                "Level 46, 120000 XP, 6900 credits and a weapon. Caves southwest of the waypoint. Lasher stats and exact spot, " +
                "90 s respawn, one personal token, kept on abandon.");
            mission.Enable(new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { 1 },
                Items = new() { AbyssObjectivesV1.Drop("larai-token", 111138, 1, Nyogthu) }
            });
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var mission in new[] { LurkingFear, CloneFall, TwistedMetal })
                AbyssMissionDataV1.Remove(migration, mission);
            Actors.Down(migration);
            migration.Sql($"DELETE FROM creature_action WHERE id IN ({CopyTarget}, {CloneRifle});");
        }
    }
}
