using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Rasa.Data;
using Rasa.Game;
using Rasa.Structures;
using O = Rasa.Services.Preloader.Missions.Abyss.AbyssOmegaV1;

namespace Rasa.Managers
{
    internal static class OmegaLabs
    {
        // The Section Five link leads straight into the instance. Its return link
        // must always work, including for a character already inside on upgrade.
        internal static bool MayEnter(Client client, uint destination)
        {
            if (destination != O.Map || client?.Player == null || Cleared(client.Player) ||
                ChatCommandsManager.HasLevel(client, GmLevel.GameMaster))
                return true;
            CommunicatorManager.Instance.DisplaySystemMessage(client, PlayerMessage.PmMissionAccessDenied);
            return false;
        }

        internal static bool Cleared(Manifestation player) =>
            player.MissionHistory.TryGetValue(O.Clearance, out var state) && state == MissionState.Completed ||
            player.Missions.TryGetValue(O.Clearance, out var log) && log.State == MissionState.Completed;

        private sealed class Encounter
        {
            internal Creature Mutant;
            internal readonly List<Creature> Guards = new();
            internal readonly HashSet<string> Fighters = new();
            internal bool Defeated;
        }

        private static readonly ConditionalWeakTable<MapChannel, Encounter> Fights = new();

        // Before his speech each player sees the public doctor, even if a squad
        // member has already started the fight. Keep him phased out after the kill.
        internal static bool HasSpoken(Manifestation player) =>
            player.MissionSuccessHistory.Contains(O.Doctor) ||
            player.Missions.TryGetValue(O.Doctor, out var log) && log.State is MissionState.Active or MissionState.Completed &&
            log.Objectives.TryGetValue(2, out var speech) && speech.State == MissionObjectiveState.Completed;

        private static bool InOffice(Manifestation player) =>
            player.Position is { X: >= -55 and <= -33, Y: >= 190 and <= 205, Z: >= 34 and <= 56 };

        private static bool Fighting(Client client, MapChannel map) =>
            client?.State == ClientState.Ingame && client.Player?.MapChannel == map &&
            client.Player.Missions.TryGetValue(O.Doctor, out var log) && log.State == MissionState.Active &&
            !log.Completeable && log.Objectives.TryGetValue(3, out var kill) && kill.State == MissionObjectiveState.Incomplete;

        private static void Office(MapChannel map, MissionApplication missions)
        {
            Fights.TryGetValue(map, out var fight);
            if (fight?.Mutant?.State == CharacterState.Dead && !fight.Defeated)
            {
                fight.Defeated = true;
                foreach (var guard in fight.Guards)
                    AbyssInstanceCombat.Remove(map, guard);
            }
            if (fight?.Defeated == true)
            {
                // Retry a failed character save without a new kill. Neither a late
                // conversation nor a new assignment can collect this victory.
                var waiting = false;
                foreach (var client in map.ClientList)
                    if (Fighting(client, map) && fight.Fighters.Contains(client.Player.Missions[O.Doctor].AssignmentId) &&
                        !missions.TryEmitScenarioProgressEvent(client, O.Doctor, 1, 1))
                        waiting = true;
                if (!waiting)
                    Fights.Remove(map);
                return;
            }
            Client target = null;
            var present = false;
            foreach (var client in map.ClientList)
            {
                if (!Fighting(client, map) || !InOffice(client.Player))
                    continue;
                fight ??= Fights.GetValue(map, _ => new Encounter());
                present = true;
                fight.Fighters.Add(client.Player.Missions[O.Doctor].AssignmentId);
                if (target == null && client.Player.State is not (CharacterState.Dead or CharacterState.Dying))
                    target = client;
            }
            if (fight == null)
                return;
            if (!present)
            {
                AbyssInstanceCombat.Remove(map, fight.Mutant);
                foreach (var guard in fight.Guards)
                    AbyssInstanceCombat.Remove(map, guard);
                Fights.Remove(map);
                return;
            }
            if (fight.Mutant != null || target == null)
                return;
            fight.Mutant = AbyssInstanceCombat.Spawn(map, O.Mutant, O.Office, target);
            if (fight.Mutant == null)
                return;
            foreach (var at in O.Bodyguards)
                if (AbyssInstanceCombat.Spawn(map, O.Soldier, at, target) is { } guard)
                    fight.Guards.Add(guard);
        }

        // Only the console choice changes a player's journal. Everyone in the
        // squad sees the actual missile launch once. A reload in another copy
        // reconstructs the effect without completing a second player's task.
        internal static void Worker(MapChannel map, MissionApplication missions = null)
        {
            if (map?.MapInfo?.MapContextId != O.Map)
                return;
            Office(map, missions ?? MissionApplication.Instance);
            foreach (var client in map.ClientList)
            {
                if (client?.Player is not { } player || player.MapChannel != map || client.State != ClientState.Ingame ||
                    !player.Missions.TryGetValue(O.Countdown, out var log) || log.State != MissionState.Active ||
                    !log.Objectives.TryGetValue(1, out var launch) || launch.State != MissionObjectiveState.Completed)
                    continue;
                if (PlacedUsables.LiveOf(map, O.Missile) is { State: UseObjectState.TsState0 } missile)
                    PlacedUsables.Switch(missile, UseObjectState.TsState1, player.EntityId);
                break;
            }
        }
    }
}
