using System.Collections.Generic;
using System.Globalization;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 4, Penumbra three (map 2028 adv_arieki_torden_abyss): the new NPCs of The General Will See You Now (1517) and
    /// Section Four (1530). The Goggles That Do Nothing (1524), Viral Marketing (1337) and Case In Point (1916) use upstream's
    /// Zupa Monlo (510054, package 1703, Tampeii) and set 1-3's NPCs.
    ///  - 810009 Sergeant Hayes (creature, look, spawn pool; no package: he gives 1517 by id);
    ///  - 810010 Agent Earhardt (creature, look, spawn pool, package 1344) in Section Four.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9748 "Sergeant Hayes", 9234 "Agent Earhardt". Package (client
    ///    objectiveconversation): 1530,1 Earhardt 1344 (no World DB row). Hayes has no objective conversation.
    ///  - Places: Hayes at Tantalus Base (research group 1: "Tantalus Base: ... Sergeant Hayes (1517)"); Earhardt the head of
    ///    Section Four (research group 2), the room behind the pad pair 553 (A, by the HQ) / 558 (B, (-667.1, 544.5, -23.8)).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Hayes copies Heard's row (AFS class 3846, faction, level, look), Earhardt The Director's (a Penumbra agent), each with
    ///    his name; pools of one, as upstream's NPCs (20 tenths, radius 0).
    ///  - Hayes at (-430.0, 532.11, -150.0), on the Tantalus Base floor (navmesh region 10) 16 m south of waypoint 373 and clear of
    ///    the waypoint's NPCs; Earhardt at (-667.0, 544.21, -40.0) in Section Four (region 4), 16 m from pad B (probe of
    ///    2026-12-06). No NPC page names either spot.
    ///
    /// Plain SQL, valid on SQLite and MySQL; Down takes out only these rows.
    /// </summary>
    public static class AbyssPenumbraThreeNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Hayes = 810009, HayesName = 9748, HayesCopy = AbyssIcarusNpcsV1.Heard;
        public const uint Earhardt = 810010, EarhardtName = 9234, EarhardtPackage = 1344, EarhardtCopy = AbyssPenumbraNpcsV1.Director;
        public const uint Monlo = 510054, MonloPackage = 1703;
        public const uint NpcRespawnTenths = 20;
        public const uint NextFreeId = 810011;

        public static readonly (double X, double Y, double Z) HayesAt = (-430.0, 532.11, -150.0);
        public static readonly (double X, double Y, double Z) EarhardtAt = (-667.0, 544.21, -40.0);
        /// <summary>Upstream's Zupa Monlo, Tampeii (World DB, not moved).</summary>
        public static readonly (double X, double Y, double Z) MonloAt = (350.0, 528.58, -110.0999984741211);

        /// <summary>
        /// Professor Whitney (upstream's 510057) moved off the Icarus Post infirmary's point (500064, Doctor Flynn): the two stood
        /// in one body (to-fix row 3, real client 2026-12-06). Her new place is outside the hospital tent's south side, 4 m east of
        /// Stanzler, on the client floor both ways to the tent's south route (probe of 2026-12-06; ESTIMATE: no source names her spot).
        /// </summary>
        public const uint Whitney = AbyssIcarusNpcsV1.Whitney;
        public static readonly (double X, double Y, double Z) WhitneyBefore = AbyssIcarusNpcsV1.WhitneyAt;
        public static readonly (double X, double Y, double Z) WhitneyAt = (-2.0, 535.76, -545.0);

        public static IEnumerable<string> Up()
        {
            foreach (var (id, name, copy, comment, at) in Npcs)
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, {S(comment)}, class_id, faction, level, max_hp, {name}, run_speed, walk_speed, " +
                             $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {copy};";
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                             $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {copy};";
                yield return Plateau.PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, MapContextId, id, 1, 1, NpcRespawnTenths, 0);
            }
            yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({Earhardt}, {EarhardtPackage}, 'Agent Earhardt - Abyss, Section Four');";
            yield return Place(Whitney, WhitneyAt) + At(WhitneyBefore);
        }

        public static IEnumerable<string> Down()
        {
            yield return Place(Whitney, WhitneyBefore) + At(WhitneyAt);
            yield return $"DELETE FROM spawnpool WHERE id IN ({Hayes}, {Earhardt});";
            yield return $"DELETE FROM npc_package WHERE id = {Earhardt};";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({Hayes}, {Earhardt});";
            yield return $"DELETE FROM creature WHERE id IN ({Hayes}, {Earhardt});";
        }

        public static uint[] Creatures => new[] { Hayes, Earhardt };

        public static uint[] Pools => new[] { Hayes, Earhardt };

        /// <summary>The pools this set moves.</summary>
        public static uint[] Moved => new[] { Whitney };

        private static string Place(uint pool, (double X, double Y, double Z) at) =>
            $"UPDATE spawnpool SET pos_x = {D(at.X)}, pos_y = {D(at.Y)}, pos_z = {D(at.Z)} WHERE id = {pool}";

        private static string At((double X, double Y, double Z) at) =>
            $" AND ABS(pos_x - {D(at.X)}) < 0.01 AND ABS(pos_y - {D(at.Y)}) < 0.01 AND ABS(pos_z - {D(at.Z)}) < 0.01;";

        private static string D(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static readonly (uint Id, uint Name, uint Copy, string Comment, (double X, double Y, double Z) At)[] Npcs =
        {
            (Hayes, HayesName, HayesCopy, "Sergeant Hayes - Abyss, Tantalus Base (1517)", HayesAt),
            (Earhardt, EarhardtName, EarhardtCopy, "Agent Earhardt - Abyss, Section Four", EarhardtAt)
        };

        private static string S(string value) => "'" + value.Replace("'", "''") + "'";
    }
}
