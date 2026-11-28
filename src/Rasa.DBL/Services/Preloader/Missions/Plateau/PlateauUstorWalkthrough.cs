using System.Collections.Generic;

namespace Rasa.Services.Preloader.Missions.Plateau
{
    /// <summary>
    /// Ustor Yard's missions as Ten Ton Hammer's walkthrough has them: Interception!, Monkey Wrench and Out of Thin Air
    /// written again as their V2 classes (Ustor_walkthrough_missions), as plain SQL (MigrationSql). Down writes the V1
    /// missions back.
    /// </summary>
    public static class PlateauUstorWalkthrough
    {
        public static IEnumerable<string> Up(string provider) => MigrationSql.Of(provider,
            PlateauInterceptionV1.Down, PlateauInterceptionV2.Up,
            PlateauMonkeyWrenchV1.Down, PlateauMonkeyWrenchV2.Up,
            PlateauOutOfThinAirV1.Down, PlateauOutOfThinAirV2.Up);

        public static IEnumerable<string> Down(string provider) => MigrationSql.Of(provider,
            PlateauOutOfThinAirV2.Down, PlateauOutOfThinAirV1.Up,
            PlateauMonkeyWrenchV2.Down, PlateauMonkeyWrenchV1.Up,
            PlateauInterceptionV2.Down, PlateauInterceptionV1.Up);
    }
}
