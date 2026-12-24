using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Officers by the door, the two surviving Brann, and their opponents.
    /// All coordinates and combat tuning are estimates on the 1.16.5.0 interior.</summary>
    public static class AbyssTampeiiV1
    {
        public const uint Map = 2155;
        public const uint Keys = 1350, Open = 1365, Warhead = 1364, Poison = 1362, Patch = 1363;
        public const uint Mikan = 810059, Schayes = 810060, Gervin = 810061, Danaher = 810062, Arizin = 810063;
        public const uint Sweeper = 810064, Sundeen = 810065, Clayjo = 810066, Elite = 810067;
        public const uint MobileDanaher = 810068, MobileArizin = 810069;
        public static readonly ScenePosition DanaherAt = new(116, 48.5f, -87);
        public static readonly ScenePosition Hall = new(75, 32.53f, -24);
        public static readonly ScenePosition Threshold = new(-3, 31.81f, -24);
        public static readonly ScenePosition ArizinAt = new(-51, 3.8f, 26);
        public static readonly ScenePosition Seal = new(-63, 1.28f, 176);
        public static readonly ScenePosition Missile = new(-151, 8.18f, 120);
        public static readonly ScenePosition ClayjoAt = new(-133, 3.93f, 44);
        public static readonly ScenePosition[] Patrols = { new(-39, 3.18f, 136), new(-111, 4.18f, 136) };

        // Give the follow actors their own walking templates. Their stationary counterparts
        // are still the officer, giver or reward NPC whenever the player speaks to them.
        private static AbyssEncounterV1 Actors => new(Map)
        {
            Contacts =
            {
                new(Mikan, "Colonel Mikan - Ruins of Tampeii", 9434, 810049, new(139, 56, 136)),
                new(Schayes, "Colonel Schayes - Ruins of Tampeii", 9435, 810050, new(142, 56, 136)),
                new(Gervin, "Major Gervin - Ruins of Tampeii", 9436, 810009, new(139, 56, 133)),
                new(Danaher, "Danaher - Ruins of Tampeii", 9432, 810030, DanaherAt, 1547),
                new(Arizin, "Arizin - Ruins of Tampeii", 9437, 810032, ArizinAt, 1552),
                new(MobileDanaher, "Danaher - through the Lava Fields", 9432, 810030, null),
                new(MobileArizin, "Arizin - to the warhead", 9437, 810032, null)
            },
            Enemies =
            {
                new(Sweeper, "The Sweeper - Tampeii", 9438, 10315, 48, 22500, 540, 53035, 53036),
                new(Sundeen, "Sundeen - Tampeii warhead", 9455, 7253, 48, 18000, 420, 53001, 53002, Appearance: 810031),
                new(Clayjo, "Cla'yjo - Tampeii safety chip", 9459, 7253, 47, 14500, 400, 53001, 53002, Appearance: 810032),
                new(Elite, "Psychotic Elite Brann Soldier - Tampeii", 9478, 7253, 47, 11600, 380, 53001, 53002, Appearance: 810031)
            },
            Groups =
            {
                new(Clayjo, Clayjo, ClayjoAt),
                new(Elite, Elite, Patrols[0], Seconds: 35),
                new(810070, Elite, Patrols[1], Seconds: 35)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            Actors.Up(migration);
            migration.Sql($"UPDATE creature SET run_speed = 9, walk_speed = 5 WHERE id IN ({MobileDanaher}, {MobileArizin});");
            AbyssKeysToTheCityV1.Add(migration);
            AbyssOpenSaysMeV1.Add(migration);
            AbyssWarheadV1.Add(migration);
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var mission in new[] { Warhead, Open, Keys })
                AbyssMissionDataV1.Remove(migration, mission);
            Actors.Down(migration);
        }

        // Stages have distinct roles so a saved scene can restore the NPC at the correct
        // stop without replaying the walk, even after changing squad instances.
        internal static void Escort(MissionSceneDefinition scene, string role, uint contact, uint template, ScenePosition at,
            uint sequence, string previous = null, bool follows = false)
        {
            scene.Actors.Add(role, new SceneActorDefinition(role, SceneActorKind.Creature, template, at,
                GameplayPolicy: new ActorGameplayPolicy { Invulnerable = true }, OwnerOnly: true,
                ReplacesPublicSpawnId: contact, ReplaceWhilePresent: true));
            if (!scene.Sequences.TryGetValue(sequence, out var stage))
                scene.Sequences[sequence] = stage = new SceneSequenceDefinition();
            if (previous != null)
                stage.World.Add(new RemoveActorIntent($"leave-{previous}", previous));
            stage.World.Add(new EnsureActorIntent($"arrive-{role}", role));
            if (follows)
                stage.World.Add(new FollowActorIntent($"follow-{role}", role, 0));
        }
    }
}
