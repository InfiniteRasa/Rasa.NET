using System.Collections.Generic;
using System.Globalization;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 2, Icarus Post to Penumbra (map 2028 adv_arieki_torden_abyss): the rows of Robocrusty (1420), The Belly Of The
    /// Beast (1319), The Human Factor (1333) and Section Two (1432).
    ///  - 810006 Penumbra Administrator Alexander (creature, look, spawn pool, package 1357) in Section One;
    ///  - 810007 Penumbra Administrator Pearce (creature, look, spawn pool, package 1349) in Section Two;
    ///  - 810008 Robo, the 1420 escort's Thraxus Machina (creature and stats only: the scene makes him, per player);
    ///  - The Director (510060) moved from the Tantalus waypoint into Penumbra HQ's main building.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9231 "Penumbra Administrator Alexander", 9232 "Penumbra Administrator
    ///    Pearce", 9412 "Thraxus Machina" (Robo has no name of his own). Packages (client objectiveconversation): 1319,3
    ///    Alexander 1357, 1432,2 Pearce 1349 (no World DB rows), 1420,1 and 1432,1 The Director 1346 (510060 has it).
    ///  - Places: The Director (-537.8, 534.0, -152.5) "as you go in the main building" and Alexander (-601.4, 536.5, -256.5)
    ///    in Section One (TaRapedia NPC pages, research group 1; Section One's pad B 560 is 30 m away). Upstream had The Director
    ///    at the Tantalus waypoint (-434.2, -141.6), 100 m east of the HQ (triage D5).
    ///  - Robo: a Thraxus Machina (the client's 1420 texts), level 45, fragile (research group 1, Ellatha); the client class
    ///    25884 NPC_Bane_Thrax_Machina (entityclass, the NPC kind of the Machina model).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Alexander and Pearce copy The Director's row (AFS class 3846, faction, level, look) with their names; pools of one, as
    ///    upstream's NPCs (20 tenths, radius 0). Pearce in Section Two (the room upstream's map_region rows name "Section 2:
    ///    Covert Surveillance", pad B 559 at (-575.7, -64.0)) at (-601.8, 537.51, -60.4), the navmesh floor at the room's first
    ///    region point.
    ///  - Robo: class 25884, faction 1 (AFS), level 45, the Marshes escorts' stats and speeds (4000 hit points, 300 armour, run 7,
    ///    walk 2; MarshesEscortsNpcsV1), the first action of the Abyss Thraxus Machina boss row 520001.
    ///
    /// Plain SQL, valid on SQLite and MySQL; Down takes out only these rows and puts The Director back where upstream had him.
    /// </summary>
    public static class AbyssPenumbraNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Director = 510060, DirectorPackage = 1346;
        public const uint Alexander = 810006, AlexanderName = 9231, AlexanderPackage = 1357;
        public const uint Pearce = 810007, PearceName = 9232, PearcePackage = 1349;
        public const uint Robo = 810008, RoboName = 9412, RoboClass = 25884, RoboCopy = 520001, RoboLevel = 45;
        public const uint RoboHitPoints = Marshes.MarshesEscortsNpcsV1.EscortHealth, RoboArmor = Marshes.MarshesEscortsNpcsV1.EscortArmor;
        public const uint RoboRun = Marshes.MarshesEscortsNpcsV1.EscortRun, RoboWalk = Marshes.MarshesEscortsNpcsV1.EscortWalk;
        public const uint NpcRespawnTenths = 20;
        public const uint NextFreeId = 810009;

        public static readonly (double X, double Y, double Z) DirectorBefore = (-434.20001220703125, 532.03, -141.60000610351562);
        public static readonly (double X, double Y, double Z) DirectorAt = (-537.8, 534.11, -152.5);
        public static readonly (double X, double Y, double Z) AlexanderAt = (-601.4, 536.51, -256.5);
        public static readonly (double X, double Y, double Z) PearceAt = (-601.8, 537.51, -60.4);
        /// <summary>Robo stands by Private Heard at Icarus Post until the player is ready (1420 objective 2).</summary>
        public static readonly (double X, double Y, double Z) RoboAt = (-33.0, 535.96, -544.0);

        public static IEnumerable<string> Up()
        {
            foreach (var (id, name, comment, package, at) in Administrators)
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, {S(comment)}, class_id, faction, level, max_hp, {name}, run_speed, walk_speed, " +
                             $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {Director};";
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                             $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Director};";
                yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({id}, {package}, {S(comment)});";
                yield return Plateau.PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, MapContextId, id, 1, 1, NpcRespawnTenths, 0);
            }

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Robo}, 'Robo, Thraxus Machina - Abyss, 1420 escort', {RoboClass}, 1, " +
                         $"{RoboLevel}, {RoboHitPoints}, {RoboName}, {RoboRun}, {RoboWalk}, action1, 0, 0, 0, 0, 0, 0, 0 " +
                         $"FROM creature WHERE id = {RoboCopy};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Robo}, body, mind, spirit, {RoboHitPoints}, {RoboArmor} FROM creature_stat WHERE id = {RoboCopy};";

            yield return Place(Director, DirectorAt) + At(DirectorBefore);
        }

        public static IEnumerable<string> Down()
        {
            // Only while The Director still stands where set 2 put him: a later move of his pool is not undone.
            yield return Place(Director, DirectorBefore) + At(DirectorAt);
            yield return $"DELETE FROM creature_stat WHERE id = {Robo};";
            yield return $"DELETE FROM spawnpool WHERE id IN ({Alexander}, {Pearce});";
            yield return $"DELETE FROM npc_package WHERE id IN ({Alexander}, {Pearce});";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({Alexander}, {Pearce});";
            yield return $"DELETE FROM creature WHERE id IN ({Alexander}, {Pearce}, {Robo});";
        }

        public static uint[] Creatures => new[] { Alexander, Pearce, Robo };

        public static uint[] Pools => new[] { Alexander, Pearce };

        private static readonly (uint Id, uint Name, string Comment, uint Package, (double X, double Y, double Z) At)[] Administrators =
        {
            (Alexander, AlexanderName, "Administrator Alexander - Abyss, Penumbra Section One", AlexanderPackage, AlexanderAt),
            (Pearce, PearceName, "Administrator Pearce - Abyss, Penumbra Section Two", PearcePackage, PearceAt)
        };

        private static string Place(uint pool, (double X, double Y, double Z) at) =>
            $"UPDATE spawnpool SET pos_x = {D(at.X)}, pos_y = {D(at.Y)}, pos_z = {D(at.Z)} WHERE id = {pool}";

        private static string At((double X, double Y, double Z) at) =>
            $" AND ABS(pos_x - {D(at.X)}) < 0.01 AND ABS(pos_y - {D(at.Y)}) < 0.01 AND ABS(pos_z - {D(at.Z)}) < 0.01;";

        private static string D(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string S(string value) => "'" + value.Replace("'", "''") + "'";
    }
}
