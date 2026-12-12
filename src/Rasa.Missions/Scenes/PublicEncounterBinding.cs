using System.Text.Json.Serialization;

namespace Rasa.Missions.Scenes
{
    public sealed record PublicEncounterBinding(
        uint MissionId, uint SpawnId, string Role, string ScriptKey,
        string OwnerLossPolicy = "Reset", bool IncludeEligibleParty = false,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool AllowPartyJoin = false,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool ManualCombat = false,
        // ManualCombat only while a run holds the actor: unreserved, it is an ordinary creature
        // that fights and can be killed by anyone (PublicActorLeaseService.BindCombatGate).
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool FreeWhenUnreserved = false,
        // In a squad's instance, once the run's owner has this objective open, the owner's squad mates on the map are
        // offered the mission by radio (SquadFollowKey) and join the run at the owner's objectives
        // (PublicActorLeaseService.SquadFollowFor): the actor is busy with one of them, so none could take it from her.
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] uint SquadFollowObjective = 0)
    {
        /// <summary>The ServerEvent radio source a squad-follow offer comes from: the mission authors it, on the encounter's map.</summary>
        public const string SquadFollowKey = "squad.follow";
    }
}
