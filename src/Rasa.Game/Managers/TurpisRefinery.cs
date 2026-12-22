using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Packets.MapChannel.Server;
    using Structures;

    /// <summary>
    /// The Turpis Refinery's (1429) holding cells, in each copy of it, as Ten Ton Hammer's walkthrough tells them: "In the
    /// Chemical Research room, you can fiddle with a panel of switches to unlock the holding cells. There are two holding
    /// cells in particular that have canisters to destroy."
    ///
    /// The four cells off the experimentation wing (the .map's service rooms at x -72 and -48, z 176 and 272) are each
    /// reached down a ramp from the corridor between them; a sealed Bane field (ForceFields, the minor entrance's) shuts each
    /// ramp's mouth. Cost of Doing Business's lab table and security machine stand at the foot of two of the ramps. The
    /// panel - a pedestal switch on the console pedestal of the Information Extraction room, the experimentation control
    /// room - is anyone's to throw (a <see cref="UseMs"/> use) while the cells are shut, and takes all four fields down
    /// for good in the copy. Kept by the copy and not saved.
    /// </summary>
    public static class TurpisRefinery
    {
        public const uint Refinery = 1429;
        public const uint UseMs = 2_000;

        public const uint PanelClass = 4424;     // UsableTwoStateBanePedastalSwitchV01

        public static readonly Vector3 PanelAt = new(-91.1f, 97.6f, 176.2f);
        public const float PanelYaw = -1.6f;

        /// <summary>A cell's field: across its ramp's mouth, the minor entrance's sheet (local x -10.85 to 2.85) on the ramp's 6 m.</summary>
        public sealed record Cell(string Name, Vector3 Mouth, Vector3 Inside)
        {
            /// <summary>Where the field stands: the sheet's middle on the ramp's middle.</summary>
            public Vector3 At => Mouth + new Vector3(4f, 0, 0);
        }

        public static readonly Cell[] Cells =
        {
            new("the south-west cell", new Vector3(-72f, 99.47f, 217f), new Vector3(-72f, 91f, 184f)),
            new("the south-east cell", new Vector3(-48f, 99.46f, 217f), new Vector3(-48f, 91f, 184f)),
            new("the north-west cell", new Vector3(-72f, 99.43f, 231f), new Vector3(-72f, 91f, 264f)),
            new("the north-east cell", new Vector3(-48f, 99.33f, 231f), new Vector3(-48f, 91f, 264f))
        };

        public const float CellYaw = 0f;

        internal sealed class State
        {
            public bool Set, Open;
            public DynamicObject Panel;
            public readonly ForceFields.Field[] Fields = new ForceFields.Field[Cells.Length];
        }

        private static readonly ConditionalWeakTable<MapChannel, State> States = new();

        public static bool IsRefinery(MapChannel map) => map?.MapInfo?.MapContextId == Refinery;

        internal static State StateOf(MapChannel map) => IsRefinery(map) ? States.GetValue(map, _ => new State()) : null;

        public static DynamicObject Panel(MapChannel map) => StateOf(map)?.Panel;

        public static IReadOnlyList<ForceFields.Field> Fields(MapChannel map) => StateOf(map)?.Fields ?? Array.Empty<ForceFields.Field>();

        public static bool CellsOpen(MapChannel map) => StateOf(map)?.Open ?? false;

        /// <summary>From the map channel worker.</summary>
        public static void Worker(MapChannel map)
        {
            var state = StateOf(map);

            if (state == null || state.Set)
                return;

            state.Set = true;

            var fieldClass = ForceFields.ClassOf("baneminor");
            for (var i = 0; i < Cells.Length; i++)
            {
                var field = ForceFields.Place(map, fieldClass, ForceFields.Side.B, Cells[i].At, CellYaw, ForceFields.DefaultHealth);
                if (field != null)
                    field.Sealed = true;
                state.Fields[i] = field;
            }

            const string key = "turpis:cell-panel";
            state.Panel = map.DynamicObjects.FirstOrDefault(obj => obj.ScenarioKey == key);
            if (state.Panel == null)
            {
                var panel = DynamicObjectManager.Instance.CreateScenarioDynamicObject(map, (EntityClasses)PanelClass, PanelAt, PanelYaw, key, true, UseMs);
                panel.StateId = UseObjectState.TsState0;
                map.DynamicObjects.Add(panel);
                CellManager.Instance.AddToWorld(map, panel);
                panel.IsInWorld = true;
                state.Panel = panel;
            }

            Logger.WriteLog(LogType.Debug, $"Turpis Refinery {map.InstanceId}: {state.Fields.Count(field => field != null)} holding cells shut, the panel put down.");
        }

        /// <summary>Whether a finished action is a use of the copy's panel (ActorActionManager).</summary>
        public static bool IsUseOf(MapChannel map, ActionData action) =>
            action != null && StateOf(map)?.Panel is { } panel && panel.EntityId == action.SourceId;

        /// <summary>A use about to start (DynamicObjectManager.RequestUseObjectPacket): the panel is refused once the cells are open.</summary>
        public static PlayerMessage? Refusal(Client client, DynamicObject obj)
        {
            var state = StateOf(client?.Player?.MapChannel);

            if (state?.Panel == null || obj != state.Panel)
                return null;

            return state.Open ? PlayerMessage.PmUseObjectNotUsable : null;
        }

        /// <summary>A finished use of the panel: the cells open.</summary>
        public static void UseRecovery(MapChannel map, ActionData action)
        {
            var state = StateOf(map);
            var panel = state?.Panel;

            if (panel == null || panel.EntityId != action.SourceId)
                return;

            var client = panel.TriggeredByPlayers.FirstOrDefault(c => c.Player == action.Actor);

            if (client == null)
                return;

            panel.TriggeredByPlayers.Remove(client);

            if (action.IsInrerrupted || Refusal(client, panel) != null)
                return;

            if (!MapInstanceScope.Share(map, client.Player, panel) ||
                Vector3.Distance(client.Player.Position, panel.Position) > DynamicObjectManager.MaxUseDistance)
            {
                Logger.WriteLog(LogType.Security, $"{client.Player.FamilyName} was no longer at object {panel.EntityId} when the use finished; nothing done.");
                return;
            }

            Open(map, state, client.Player);
        }

        internal static void Open(MapChannel map, State state, Actor by)
        {
            if (state.Open)
                return;

            state.Open = true;

            foreach (var field in state.Fields)
                if (field is { IsDestroyed: false })
                    ForceFields.Damage(field, field.Health, by?.EntityId ?? 0);

            if (state.Panel != null && state.Panel.StateId != UseObjectState.TsState1)
            {
                state.Panel.StateId = UseObjectState.TsState1;
                CellManager.Instance.CellCallMethod(map, state.Panel, new UsePacket(by?.EntityId ?? 0, UseObjectState.TsState1, 0));
            }

            Logger.WriteLog(LogType.Debug, $"Turpis Refinery {map.InstanceId}: the holding cells are open.");
        }

        public static void Reset() => States.Clear();
    }
}
