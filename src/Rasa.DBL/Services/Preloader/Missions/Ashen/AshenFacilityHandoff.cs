using System;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Structures;
using C = Rasa.Services.Preloader.ConscriptionFacilityContent;
using Entry = Rasa.Services.Preloader.Missions.Ashen.AshenConscriptionEntryNpcsV1;
using Queen = Rasa.Services.Preloader.Missions.Ashen.AshenConscriptionQueenNpcsV1;
using Lead = Rasa.Services.Preloader.Missions.Ashen.AshenLeadInNpcsV1;

namespace Rasa.Services.Preloader.Missions.Ashen
{
    // Keep the published Ashen migrations replayable on existing worlds. Retire only sets 19 and 20
    // before installing the upstream facility. Never delete rows by mission ID alone.
    internal static class AshenFacilityHandoff
    {
        internal static void Retire(MigrationBuilder db, bool up)
        {
            if (!up)
            {
                foreach (var sql in Entry.Up().Concat(Queen.Up()))
                    db.Sql(Crucible.CrucibleSql.Guard(sql));
                foreach (var sql in Entry.PadsUp().Concat(Queen.PadsUp()))
                    db.Sql(sql);
                AshenLockdownTheConscriptionFacilityV1.Up(db);
                AshenRaidTheConscriptionFacilityV1.Up(db);
                AshenBlastTheBiolabV1.Up(db);
                AshenWhatMakesThemTickV1.Up(db);
                AshenIntoTheLionsDenV1.Up(db);
                AshenSaveTheQueenV1.Up(db);
                // The original fixes guard their inserts and updates against the old values.
                AshenFixLV1.Up(db);
                AshenFixMV1.Up(db);
                foreach (var sql in AshenCreatureTintsV1.Up())
                    db.Sql(sql);
                AshenFixSV1.Up(db);
                AshenFixS2V1.Up(db);
                AshenFixTV1.Up(db);
                AshenFixVV1.Up(db);
                AshenFixV2V1.Up(db);
                AshenFixWV1.Up(db);
                return;
            }

            AshenFixTV1.Down(db);
            db.Sql(AshenFixLV1.PartsPoolSql(AshenFixLV1.PartsPoolYBefore, AshenFixLV1.PartsPoolY));
            foreach (var mission in C.Missions)
                AshenMissionDataV1.Remove(db, mission);
            db.Sql("DELETE FROM creature_tint WHERE id IN (790662,790664,790666) AND hue IS NULL AND hue2 IS NULL;");
            foreach (var sql in Queen.PadsDown().Concat(Entry.PadsDown()))
                db.Sql(sql);
            // Thunderhead also uses Commander Jawan.
            foreach (var sql in Queen.Down(keepJawan: true).Concat(Entry.Down()))
                db.Sql(Crucible.CrucibleSql.Guard(sql));
            db.Sql("DELETE FROM creature_action WHERE (id = 790244 AND action_id = 174 AND action_arg_id = 25) " +
                   "OR (id = 790245 AND action_id = 1 AND action_arg_id = 241);");
        }

        // The two outdoor officers also handle the Ligo chains. Give them the facility missions
        // and move their markers together, leaving one spawned copy of each officer.
        internal static void Share(MigrationBuilder db, bool up)
        {
            foreach (var p in C.Pools.Where(p => p.Id == C.YamamotoPool || p.Id == C.JawanPool))
                db.Sql(up ? $"DELETE FROM spawnpool WHERE id = {p.Id} AND creature_1_Id = {p.Slots[0].Creature};"
                    : C.SpawnPool(p.Id, p.Map, p.X, p.Y, p.Z, p.Rotation, p.RespawnTenths, p.Radius, p.Slots));

            foreach (var (creature, package, comment) in C.Packages.Where(p => p.Creature == C.Yamamoto || p.Creature == C.Jawan))
                db.Sql(up ? $"DELETE FROM npc_package WHERE id = {creature} AND package_id = {package};"
                    : $"INSERT INTO npc_package (id, package_id, comment) SELECT {creature}, {package}, {AliaDasNpcs.S(comment)} " +
                      $"FROM creature c WHERE c.id = {creature} AND NOT EXISTS (SELECT 1 FROM npc_package x WHERE x.id = {creature});");

            Officer(C.Lockdown, "giver_id", C.Yamamoto, Lead.Yamamoto);
            Officer(C.WhatMakesThemTick, "receiver_id", C.Yamamoto, Lead.Yamamoto);
            Officer(C.SaveTheQueen, "receiver_id", C.Jawan, Queen.Jawan);
            Marker(C.WhatMakesThemTick, C.KillAttaQueen, 2, C.YamamotoAt, Lead.YamamotoAt);
            Marker(C.SaveTheQueen, C.ToYamamoto, 1, C.YamamotoAt, Lead.YamamotoAt);
            Marker(C.SaveTheQueen, C.ToJawan, 1, C.JawanAt, Queen.JawanAt);

            void Officer(uint mission, string column, uint original, uint shared) =>
                db.Sql($"UPDATE mission_content_definition SET {column} = {(up ? shared : original)} " +
                       $"WHERE content_revision = '{C.Revision}' AND mission_id = {mission} AND {column} = {(up ? original : shared)};");

            void Marker(uint mission, uint objective, uint n, System.Numerics.Vector3 original, (double X, double Y, double Z) shared)
            {
                var (x, y, z) = up ? shared : ((double)original.X, (double)original.Y, (double)original.Z);
                var id = MissionIndicator.UnnamedFrom + objective * 10 + n;
                db.Sql(FormattableString.Invariant($"UPDATE mission_indicator SET pos_x = {x}, pos_y = {y}, pos_z = {z} WHERE content_revision = '{C.Revision}' AND mission_id = {mission} AND objective_id = {objective} AND indicator_id = {id};"));
            }
        }
    }
}
