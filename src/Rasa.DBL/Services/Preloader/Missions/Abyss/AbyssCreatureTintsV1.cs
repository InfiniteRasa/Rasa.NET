using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Services.Preloader.Missions.Crucible;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss and its three squad maps. See NOTES-mob-skins.md §§11.2–11.5 for the client
    /// textures, shader masks, rank rule and player footage. An explicit NULL pair keeps
    /// the stock texture. A missing row preserves the server's random tint at spawn.
    /// </summary>
    public static class AbyssCreatureTintsV1
    {
        public sealed record Row(uint Id, uint ClassId, uint Level, uint? Hue, string Name, string Evidence);

        // AABBGGRR, as Color.Hue. Both channels use the same estimate, as on Ashen.
        private const uint Red = 0xff00086e, White = 0xffffffff;
        private static readonly uint? Stock = null;
        private const string Shared = "ESTIMATE. 110,8,0 for this Thrax rank, as 531008. Shared Abyss and Dybukkar models. " +
            "The Dybukkar account describes mostly black armour, possibly due to lighting.";
        private const string Officer = "ESTIMATE. 255,255,255 by the Thrax officer rank rule, section 11.4.";
        private const string Machina = "Stock. Weathered metal and cyan lights in the Section Five and Omega Labs footage (YT-OL).";
        private const string Model = "Stock. Use the client family texture and its own mask, sections 11.2–11.4.";
        private const string Unmasked = "Stock. The client material has no hue shader.";
        private const string Clone = "Stock. The hostile clone wears the scanned character's own appearance.";
        private const string Tampeii = "ESTIMATE. Stock Warden, Brann and Flaregasher families, section 11.4.";
        private const string Omega = "ESTIMATE. Stock human appearance with Sandorf's mission face and weapon, section 11.4.";

        public static readonly IReadOnlyList<Row> Rows = new Row[]
        {
            new(520001, 24085, 46, Stock, "DY incubation supersoldier", Machina),
            new(531001, 20757, 41, Red, "Thrax Soldier Mark IX", Shared),
            new(531002, 9354, 41, Red, "Thrax Grenadier", Shared),
            new(531003, 7043, 42, Red, "Thrax Technician Major", Shared),
            new(531004, 9244, 42, Stock, "Caretaker Surgeon", Model),
            new(531005, 10504, 44, White, "Thrax Commander", Officer),
            new(531006, 7233, 42, Stock, "Shield Drone Aggressor", Unmasked),
            new(531007, 9751, 42, Stock, "Linker Grand Master", Model),
            new(540031, 10164, 42, Stock, "Granitour", Model),
            new(540032, 7338, 42, Stock, "Flaregasher", Model),
            new(540033, 6032, 42, Stock, "Amoeboid Sleaze", Model),
            new(551012, 7482, 46, Stock, "Bane Turret", Unmasked),
            new(592013, 7482, 44, Stock, "Bane Mortar", Unmasked),

            // Hostiles introduced by the quests, including the personal encounter actors.
            new(810011, 7722, 45, Stock, "Juggernaut", Model),
            new(810017, 23125, 45, Stock, "Section Five Berserk Thraxus Machina", Machina),
            new(810018, 24085, 46, Stock, "Section Five supersoldier", Machina),
            new(810026, 6441, 44, Stock, "Beam Manta Soarer", Model),
            new(810029, 23125, 45, Stock, "Brimstone Berserk Thraxus Machina", Machina),
            new(810033, 6961, 45, Stock, "Neobot Warden", Tampeii),
            new(810034, 6960, 45, Stock, "Neobot Reconstructor", Tampeii),
            new(810035, 10610, 45, Stock, "Human Clone", Clone),
            new(810044, 21882, 46, White, "Overfiend Grimor", Officer),
            new(810045, 21882, 46, White, "Overseer Hoktul", Officer),
            new(810046, 21882, 46, White, "Maxxum Lagrotz", Officer),
            new(810048, 7236, 44, Stock, "Platinum Barb Tick", Model),
            new(810057, 20757, 50, Red, "Dybukkar Guard", Shared),
            new(810058, 20757, 50, Red, "Dybukkar Enhanced Thrax", Shared),
            new(810064, 10315, 48, Stock, "The Sweeper", Tampeii),
            new(810065, 7253, 48, Stock, "Sundeen", Tampeii),
            new(810066, 7253, 47, Stock, "Cla'yjo", Tampeii),
            new(810067, 7253, 47, Stock, "Psychotic Elite Brann Soldier", Tampeii),
            new(810071, 7338, 47, Stock, "Flaregasher", Tampeii),
            new(810074, 6961, 48, Stock, "Glytch", Tampeii),
            new(810075, 6961, 48, Stock, "Amp", Tampeii),
            new(810076, 6961, 48, Stock, "Switch", Tampeii),
            new(810077, 6961, 48, Stock, "Current", Tampeii),
            new(810078, 10315, 48, Stock, "Interface", Tampeii),
            new(810079, 6961, 47, Stock, "Warden Bot", Tampeii),
            new(810083, 3846, 50, Stock, "Dr. Mathias Sandorf", Omega),
            new(810084, 24085, 50, Stock, "Omega Thraxus Supersoldier", Machina),
        };

        // No reliable image of their individual colours. Preserve random tint as for
        // the named bosses without evidence in Ashen (section 10.9).
        public static readonly IReadOnlyDictionary<uint, string> Unconfirmed = new Dictionary<uint, string>
        {
            [810002] = "Granitour Colony King",
            [810004] = "Mustang Sally",
            [810036] = "Nyogthu",
            [810047] = "Tormenter Gnull",
            [810053] = "Lethazee",
            [810054] = "Illthar",
            [810055] = "General Bravak",
            [810056] = "Drug Lord Darkthresh"
        };

        public static void Up(MigrationBuilder migration)
        {
            foreach (var row in Rows)
            {
                var hue = row.Hue?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "NULL";
                migration.Sql(CrucibleSql.Guard($"INSERT INTO creature_tint (id, hue, hue2) VALUES ({row.Id}, {hue}, {hue});"));
            }
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var row in Rows)
            {
                var same = row.Hue is { } hue ? $"hue = {hue} AND hue2 = {hue}" : "hue IS NULL AND hue2 IS NULL";
                migration.Sql($"DELETE FROM creature_tint WHERE id = {row.Id} AND {same};");
            }
        }
    }
}
