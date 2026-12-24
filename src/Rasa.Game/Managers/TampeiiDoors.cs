using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Rasa.Data;
using Rasa.Game;
using Rasa.Packets.MapChannel.Server;
using Rasa.Structures;
using Rasa.Structures.World;
using T = Rasa.Services.Preloader.Missions.Abyss.AbyssTampeiiV1;

namespace Rasa.Managers
{
    /// <summary>Progress belongs to the player. A door opened by any member stays open for
    /// that squad copy, including when its opener abandons or leaves. Rebuild from journals
    /// on a new visit. The 14 May 2008 patch allows any of the three officers at the entrance.</summary>
    internal static class TampeiiDoors
    {
        private sealed record Door(string Name, uint Template, Vector3 At, double Yaw, Func<Manifestation, bool> Opens);

        // Estimates on the client corridor thresholds. The doors are driven by the missions.
        private static readonly Door[] Doors =
        {
            new("entry", 10749, new(140.6f, 56, 128), 0, p => Has(p, T.Keys) || Has(p, T.Warhead) || Has(p, T.Patch)),
            new("smoke", 10749, new(188, 48.5f, 38), 0, p => Done(p, T.Keys, 6)),
            new("monitors", 10749, new(142, 40.04f, -24), Math.PI / 2, p => Done(p, T.Keys, 8)),
            new("hall", 10749, new(48, 32.53f, -24), Math.PI / 2, p => Done(p, T.Keys)),
            new("seal", 26493, new(-64, 1.28f, 184), 0, p => Done(p, T.Open))
        };

        private static readonly ConditionalWeakTable<MapChannel, DynamicObject[]> Copies = new();

        private static bool Has(Manifestation player, uint mission) =>
            Done(player, mission) || player.Missions.TryGetValue(mission, out var log) && log.State == MissionState.Active;

        private static bool Done(Manifestation player, uint mission, uint objective = 0) =>
            player.MissionSuccessHistory.Contains(mission) ||
            player.MissionHistory.TryGetValue(mission, out var state) && state is MissionState.Success or MissionState.Completed ||
            player.Missions.TryGetValue(mission, out var log) && (log.State is MissionState.Success or MissionState.Completed ||
                log.State == MissionState.Active && log.Objectives.TryGetValue(objective, out var row) && row.State == MissionObjectiveState.Completed);

        private static DynamicObject[] Place(MapChannel map)
        {
            var result = new DynamicObject[Doors.Length];
            for (var i = 0; i < Doors.Length; i++)
            {
                var door = Doors[i];
                var obj = DynamicObjectManager.Instance.CreateScenarioDynamicObject(map, (EntityClasses)door.Template,
                    door.At, door.Yaw, $"tampeii-{door.Name}", false);
                obj.StateId = UseObjectState.DoorStateClosed;
                map.DynamicObjects.Add(obj);
                CellManager.Instance.AddToWorld(map, obj);
                obj.IsInWorld = true;
                result[i] = obj;
            }
            return result;
        }

        internal static bool SealOpen(MapChannel map) =>
            Copies.TryGetValue(map, out var objects) && objects[^1].StateId == UseObjectState.DoorStateOpen;

        public static void Worker(MapChannel map)
        {
            if (map?.MapInfo?.MapContextId != T.Map || !map.IsSquadInstance)
                return;
            var objects = Copies.GetValue(map, Place);
            foreach (var client in map.ClientList)
            {
                if (client?.Player is not { } player || player.MapChannel != map || client.State != ClientState.Ingame)
                    continue;
                for (var i = 0; i < objects.Length; i++)
                {
                    var obj = objects[i];
                    if (obj.StateId == UseObjectState.DoorStateOpen || !Doors[i].Opens(player))
                        continue;
                    obj.StateId = UseObjectState.DoorStateOpen;
                    CellManager.Instance.CellCallMethod(map, obj, new UsePacket(0, obj.StateId, 0));
                }
            }
        }
    }
}
