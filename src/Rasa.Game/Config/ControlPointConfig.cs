namespace Rasa.Config
{
    /// <summary>
    /// appsettings.json's ControlPoints: clan-owned control points (Managers.ControlPoints). Every
    /// value has a default, so a file without the section has them on.
    /// </summary>
    public class ControlPointConfig
    {
        /// <summary>Hourly attacks on the public Wilderness Landing Zone. Private instances and other points are unaffected.</summary>
        public bool LandingZoneAssaultEnabled { get; set; } = true;
        /// <summary>Delay after startup or AFS recapture, and between assault starts.</summary>
        public int LandingZoneAssaultPeriodSeconds { get; set; } = 3600;
        /// <summary>Fixed interval between the three waves, independent of surviving attackers.</summary>
        public int LandingZoneAssaultWaveSeconds { get; set; } = 180;
        /// <summary>Survivor cleanup deadline; at least one minute after wave three.</summary>
        public int LandingZoneAssaultLifetimeSeconds { get; set; } = 900;
        /// <summary>
        /// Timed Bane assaults on the other public points with a plan (DynamicDropshipsContent: Valverde Plateau, Valverde Pools, Valverde Marshes, Ligo Crucible, Ligo Ashen Desert, Ligo Thunderhead).
        /// Each plan has its own delay, period and waves, so a zone's points are not attacked at once.
        /// </summary>
        public bool ControlPointAssaultEnabled { get; set; } = true;
        /// <summary>Uninterrupted boss claim duration after the AFS combat garrison falls.</summary>
        public int LandingZoneAssaultCaptureSeconds { get; set; } = 10;

        /// <summary>
        /// How near a point's object, in metres, an enemy of its holder sets the point's defenders
        /// on them as they come in (ControlPoints.Alerts). 0 or less: nobody is alerted.
        /// </summary>
        public float DefenderAlertRadius { get; set; } = 40f;

        /// <summary>The hate each defender in reach takes for an enemy coming into the point's alert radius.</summary>
        public int DefenderAlertHate { get; set; } = 500;

        /// <summary>The hate each defender in reach takes for a player who begins the use that captures the point.</summary>
        public int CaptureAlarmHate { get; set; } = 2500;

        /// <summary>Metres from a point within which friendly service NPC pools belong to it. 0 disables proximity matching; explicit links still apply.</summary>
        public float ServiceNpcRadius { get; set; } = 130f;

        /// <summary>
        /// Whether a point taken from the Bane by a player in a clan is that clan's. Off, every
        /// capture is the AFS's, as before, and a point a clan holds goes back to the AFS.
        /// </summary>
        public bool ClanOwnership { get; set; } = true;

        /// <summary>Prestige paid into a clan's lockbox for each point it holds, every ClanPrestigeMinutes. 0 or less: none.</summary>
        public int ClanPrestige { get; set; } = 100;

        /// <summary>How often a held point pays, in minutes by the clock on the wall. 0 or less: never.</summary>
        public int ClanPrestigeMinutes { get; set; } = 60;

        /// <summary>How long the use takes that takes a point from the clan holding it, for a member of a clan at feud with it, in seconds.</summary>
        public int ClanCaptureSeconds { get; set; } = 30;

        /// <summary>
        /// Whether every point a clan holds goes back to the AFS at the weekly reset: on
        /// SquadInstances' WeeklyResetDay at its WeeklyResetTime, whether or not the squad
        /// instances have their reset on.
        /// </summary>
        public bool ClanWeeklyReset { get; set; } = true;
    }
}
