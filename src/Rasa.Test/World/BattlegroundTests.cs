extern alias RasaGame;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.World
{
    using ClientState = RasaGame::Rasa.Data.ClientState;
    using Rasa.Config;
    using Rasa.Context.World;
    using Rasa.Data;
    using Rasa.Game;
    using Rasa.Managers;
    using Rasa.Memory;
    using Rasa.Packets;
    using Rasa.Packets.ClientMethod.Server;
    using Rasa.Packets.Communicator.Server;
    using Rasa.Packets.Game.Server;
    using Rasa.Packets.MapChannel.Client;
    using Rasa.Packets.MapChannel.Server;
    using Rasa.Packets.Protocol;
    using Rasa.Packets.Team.Server;
    using Rasa.Services.Preloader;
    using Rasa.Structures;
    using Rasa.Structures.Char;
    using Rasa.Structures.World;
    using Rasa.Test.Database;

    /// <summary>
    /// The Edmund Range match (Battlegrounds): joining and leaving a team, the phases of a match,
    /// who may be where, who is whose enemy, the control points, how a match is won, and what
    /// the clients are told of it.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class BattlegroundTests
    {
        private const uint MapId = 1220;    // WorldTestContext's map
        private const uint Whiskey = 101;
        private const uint Charlie = 102;
        private const uint Echo = 103;
        private const uint BlueHospital = 404;
        private const uint RedHospital = 405;
        private const uint WhiskeyHospital = 533;
        private const uint EchoHospital = 526;

        private static readonly Vector3 RedBase = new Vector3(400, 100, 0);
        private static readonly Vector3 BlueBase = new Vector3(-400, 100, 0);
        private static readonly Vector3 Staging = new Vector3(0, 0, -30);
        private static readonly Vector3 Field = new Vector3(0, 100, 0);
        private static readonly Vector3 UpperFloor = new Vector3(5, 16, -25);

        #region Teams

        [TestMethod]
        public void WalkingIntoATeamsTeleporterJoinsItAndGoesToItsBase()
        {
            using var f = new Fixture();
            var red = f.Player();
            var onlooker = f.Player();

            Assert.IsTrue(f.Grounds.TakeLink(red, f.RedDoor));

            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(red.Player));
            Assert.AreEqual(RedBase, red.Player.Position);
            Assert.AreEqual(1, f.Match.Count(Battlegrounds.Red));

            var packets = Packets(red);
            var joined = packets.OfType<JoinedTeamPacket>().Single();

            Assert.AreEqual(Battlegrounds.Red, joined.TeamId);
            CollectionAssert.AreEqual(new[] { red.Player.EntityId }, joined.Members);
            Assert.AreEqual(PlayerMessage.PmPvpRedTeam, Messages(packets).Single());
            Assert.AreEqual(PlayerMessage.PmPvpRedTeam, Messages(Packets(onlooker)).Single(), "everyone on the map is told");

            // A second for Red, once Blue has somebody: the first is told, and the second has both.
            var blue = f.Join(Battlegrounds.Blue);
            Drain(red);

            var second = f.Player();
            Assert.IsTrue(f.Grounds.TakeLink(second, f.RedDoor));

            Assert.AreEqual(second.Player.EntityId, Packets(red).OfType<AddTeamMemberPacket>().Single().EntityId);
            CollectionAssert.AreEquivalent(new[] { red.Player.EntityId, second.Player.EntityId },
                Packets(second).OfType<JoinedTeamPacket>().Single().Members);
            Assert.IsFalse(Packets(blue).OfType<AddTeamMemberPacket>().Any(), "the other team is not");
        }

        [TestMethod]
        public void ATeamHasAChatChannelOfItsOwnFromJoiningItToLeavingIt()
        {
            using var f = new Fixture();
            var chat = CommunicatorManager.Instance;
            var red = f.Player();
            var second = f.Player();
            var blue = f.Player();

            // Joining a team puts them in its channel, and tells their client it holds it.
            Assert.IsTrue(f.Grounds.TakeLink(red, f.RedDoor));
            Assert.AreEqual(ChatChannelId.Team, Packets(red).OfType<ChatChannelJoinedPacket>().Single().ChannelId);

            Assert.IsTrue(f.Grounds.Join(blue, Battlegrounds.Blue, force: true));
            Assert.IsTrue(f.Grounds.Join(second, Battlegrounds.Red, force: true));
            Assert.HasCount(1, Packets(second).OfType<ChatChannelJoinedPacket>().ToList());
            Assert.HasCount(1, Packets(blue).OfType<ChatChannelJoinedPacket>().ToList());

            CollectionAssert.AreEquivalent(new[] { red.Player.EntityId, second.Player.EntityId }, chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Red).ToArray());
            CollectionAssert.AreEqual(new[] { blue.Player.EntityId }, chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Blue).ToArray());

            // A game master moves one across: out of the one channel and into the other.
            foreach (var client in new[] { red, second, blue })
                Drain(client);

            Assert.IsTrue(f.Grounds.Join(second, Battlegrounds.Blue, force: true));

            var moved = Packets(second);

            Assert.HasCount(1, moved.OfType<ChatChannelLeftPacket>().ToList());
            Assert.HasCount(1, moved.OfType<ChatChannelJoinedPacket>().ToList());
            CollectionAssert.AreEqual(new[] { red.Player.EntityId }, chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Red).ToArray());
            CollectionAssert.AreEquivalent(new[] { blue.Player.EntityId, second.Player.EntityId }, chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Blue).ToArray());

            // Taken off the team: out of its channel, and told.
            Assert.IsTrue(f.Grounds.LeaveTeam(second));
            Assert.AreEqual(ChatChannelId.Team, Packets(second).OfType<ChatChannelLeftPacket>().Single().ChannelId);
            CollectionAssert.AreEqual(new[] { blue.Player.EntityId }, chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Blue).ToArray());

            // Leaving the map is leaving the team, and its channel.
            Drain(red);
            Drain(blue);
            f.Grounds.PlayerLeft(red);
            Assert.HasCount(1, Packets(red).OfType<ChatChannelLeftPacket>().ToList());
            Assert.IsEmpty(chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Red));

            // And a connection that dropped is taken out with nothing sent to it.
            blue.State = ClientState.Disconnected;
            f.Grounds.PlayerLeft(blue);
            Assert.IsEmpty(Packets(blue).OfType<ChatChannelLeftPacket>().ToList());
            Assert.IsEmpty(chat.TeamChannelPlayers(f.World.Map, Battlegrounds.Blue));
        }

        [TestMethod]
        public void ATeamWithMorePlayersThanTheOtherCannotBeJoined()
        {
            using var f = new Fixture();

            f.Join(Battlegrounds.Red);

            var second = f.Player();
            Assert.IsTrue(f.Grounds.TakeLink(second, f.RedDoor), "the link is the battleground's whatever comes of it");

            Assert.AreEqual(0u, f.Grounds.TeamOf(second.Player));
            Assert.AreEqual(1, f.Teleports.Count, "and went nowhere");

            var packets = Packets(second);
            Assert.AreEqual(PlayerMessage.EdmundrangeCanNotJoinRedTeamBigtext, packets.OfType<DisplaySystemMessagePacket>().Single().MsgId);
            StringAssert.Contains(packets.OfType<SystemMessagePacket>().Single().TextMessage, "join Blue Team");

            Assert.IsTrue(f.Grounds.TakeLink(second, f.BlueDoor));
            Assert.AreEqual(Battlegrounds.Blue, f.Grounds.TeamOf(second.Player));

            // Level: either may be joined.
            var third = f.Player();
            f.Grounds.TakeLink(third, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(third.Player));

            // With a player's leeway a team may be two up, and no more.
            f.Grounds.Config.MaxImbalance = 1;

            var fourth = f.Player();
            f.Grounds.TakeLink(fourth, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(fourth.Player), "3 against 1");

            var fifth = f.Player();
            f.Grounds.TakeLink(fifth, f.RedDoor);
            Assert.AreEqual(0u, f.Grounds.TeamOf(fifth.Player));
        }

        [TestMethod]
        public void ALowLevelPlayerDoesNotEnterTheMap()
        {
            using var f = new Fixture();
            var player = f.Player();

            player.Player.Level = 44;
            Assert.IsFalse(f.Grounds.MayEnter(player, MapId));
            CollectionAssert.AreEqual(
                new[] { PlayerMessage.EdmundrangeNotHighEnoughLevelBigtext, PlayerMessage.EdmundrangeNotHighEnoughLevelInfo },
                Packets(player).OfType<DisplaySystemMessagePacket>().Select(p => p.MsgId).ToArray());

            Assert.IsTrue(f.Grounds.MayEnter(player, 999), "a map with no match");

            player.Player.Level = 45;
            Assert.IsTrue(f.Grounds.MayEnter(player, MapId));

            player.Player.Level = 1;
            f.Exempt.Add(player);
            Assert.IsTrue(f.Grounds.MayEnter(player, MapId), "a game master");
        }

        [TestMethod]
        public void StandingInTheWayOutOfABaseLeavesTheTeam()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var mate = f.Join(Battlegrounds.Blue);
            var other = f.Join(Battlegrounds.Red);

            // Walked into it and out again.
            red.Player.Position = f.RedExit.Position;
            Assert.IsTrue(f.Grounds.TakeLink(red, f.RedExit));
            StringAssert.Contains(Packets(red).OfType<SystemMessagePacket>().Single().TextMessage, "5 seconds");

            red.Player.Position = RedBase;
            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(red.Player));
            Assert.IsTrue(Packets(red).OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("You stay")));

            // Walked into it and stayed.
            red.Player.Position = f.RedExit.Position;
            f.Grounds.TakeLink(red, f.RedExit);
            f.Tick(4000);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(red.Player), "not yet");
            Drain(red);
            Drain(other);

            f.Tick(1000);

            Assert.AreEqual(0u, f.Grounds.TeamOf(red.Player));
            Assert.AreEqual(f.RedExit.DestPosition, red.Player.Position, "in the staging area");
            Assert.AreEqual(0u, f.Grounds.DesertedTeamOf(red.Player.Id), "no match was being played");

            var packets = Packets(red);
            Assert.AreEqual(1, packets.OfType<LeftTeamPacket>().Count());
            CollectionAssert.Contains(Messages(packets), PlayerMessage.PmPvpRedTeamLeave);
            Assert.AreEqual(red.Player.EntityId, Packets(other).OfType<RemoveTeamMemberPacket>().Single().EntityId);
            Assert.IsNotNull(mate);
        }

        [TestMethod]
        public void LeavingAMatchThatIsBeingPlayedIsDesertion()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var stays = f.Join(Battlegrounds.Red);

            f.Begin();

            // Another map, a logout, a lost connection: all come through here.
            f.Grounds.PlayerLeft(red);

            Assert.AreEqual(0u, f.Grounds.TeamOf(red.Player));
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.DesertedTeamOf(red.Player.Id));
            Assert.AreEqual(0, f.Grounds.WargameDataOf(red.Player).Count, "nobody's enemy now");
            Assert.AreEqual(0, Packets(red).OfType<SetNumberOfTeamsPacket>().Single().Teams);
            Assert.IsFalse(f.Match.Scores[red.Player.Id].Active, "their row is hidden");

            // Back on the map: Blue is closed to them, in the client's words, and Red is not.
            red.Player.Position = Staging;
            f.Grounds.TakeLink(red, f.BlueDoor);

            Assert.AreEqual(0u, f.Grounds.TeamOf(red.Player));
            CollectionAssert.AreEqual(
                new[] { PlayerMessage.EdmundrangeCanNotJoinBlueTeamBigtext, PlayerMessage.EdmundrangeCanNotJoinBlueTeamInfo },
                Packets(red).OfType<DisplaySystemMessagePacket>().Select(p => p.MsgId).ToArray());

            f.Grounds.TakeLink(red, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(red.Player));
            Assert.IsTrue(f.Match.Scores[red.Player.Id].Active, "and their row is back, with what was on it");

            // Seen through to its end, the desertion is forgiven.
            f.Grounds.End(f.Match, Battlegrounds.Blue);
            Assert.AreEqual(0u, f.Grounds.DesertedTeamOf(red.Player.Id));
            Assert.IsNotNull(blue);
            Assert.IsNotNull(stays);
        }

        [TestMethod]
        public void APlayerWhoHasGoneWithoutAWordIsTakenOffTheirTeam()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            Drain(red);
            red.State = ClientState.Disconnected;
            f.Tick(1000);

            Assert.AreEqual(0, f.Match.Count(Battlegrounds.Red));
            Assert.AreEqual(1, f.Match.Count(Battlegrounds.Blue));
            Assert.AreEqual(0, Packets(red).Count, "nothing is said to a connection that is gone");
            Assert.IsNotNull(blue);
        }

        #endregion

        #region The leaver's lockout

        [TestMethod]
        public void LeavingAMatchThatIsBeingPlayedKeepsThePlayerToItsInstance()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var stays = f.Join(Battlegrounds.Red);
            var copy = new MapChannel { MapInfo = f.World.Map.MapInfo, InstanceId = 5, ClientList = new List<Client>(), IsSharedInstance = true };

            f.Begin();
            Assert.IsNull(f.Grounds.LockoutOf(red.Player.Id));

            f.Grounds.PlayerLeft(red);

            var lockout = f.Grounds.LockoutOf(red.Player.Id);
            Assert.AreEqual(MapId, lockout.MapContextId);
            Assert.AreEqual(f.World.Map.InstanceId, lockout.InstanceId);
            Assert.AreEqual(f.Now + 15 * 60000L, lockout.Until);

            Assert.AreSame(lockout, f.Grounds.LockoutFor(red, MapId));
            Assert.IsNull(f.Grounds.LockoutFor(red, 999), "another map is none of its business");
            Assert.IsNull(f.Grounds.LockoutFor(blue, MapId));

            Assert.IsFalse(f.Grounds.BarredFrom(red, f.World.Map, out _), "the one they left");
            Assert.IsTrue(f.Grounds.BarredFrom(red, copy, out var barring), "any other");
            Assert.AreSame(lockout, barring);
            Assert.IsFalse(f.Grounds.BarredFrom(blue, copy, out _));
            Assert.IsFalse(f.Grounds.BarredFrom(red, null, out _));

            // Back in the one they left: their team takes them as before.
            Drain(red);
            red.Player.Position = Staging;
            f.Grounds.TakeLink(red, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(red.Player));
            Assert.IsFalse(Packets(red).OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("instance you left")));

            // Seen through to its end, the desertion is forgiven. The fifteen minutes are not.
            f.Grounds.End(f.Match, Battlegrounds.Blue);
            Assert.AreEqual(0u, f.Grounds.DesertedTeamOf(red.Player.Id));
            Assert.IsTrue(f.Grounds.BarredFrom(red, copy, out _));

            f.Now += 15 * 60000L - 1;
            Assert.IsTrue(f.Grounds.BarredFrom(red, copy, out _));

            f.Now += 1;
            Assert.IsFalse(f.Grounds.BarredFrom(red, copy, out _));
            Assert.IsNull(f.Grounds.LockoutOf(red.Player.Id));
            Assert.IsNotNull(stays);
        }

        [TestMethod]
        public void EveryWayOutOfARunningMatchLocksAndNoneBeforeItBegins()
        {
            using var f = new Fixture();
            var early = f.Join(Battlegrounds.Red);
            var walker = f.Join(Battlegrounds.Red);
            var dropped = f.Join(Battlegrounds.Red);
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            // The staging area and the preparation: nothing is being played.
            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);
            f.Grounds.PlayerLeft(early);
            Assert.IsNull(f.Grounds.LockoutOf(early.Player.Id));

            f.Begin();

            // Under the sign in the base, for its five seconds.
            walker.Player.Position = f.RedExit.Position;
            Assert.IsTrue(f.Grounds.TakeLink(walker, f.RedExit));
            f.Tick(Battlegrounds.LeaveDwellMs);
            Assert.AreEqual(0u, f.Grounds.TeamOf(walker.Player));
            Assert.AreEqual(f.World.Map.InstanceId, f.Grounds.LockoutOf(walker.Player.Id).InstanceId);

            // A connection that is gone.
            dropped.State = ClientState.Disconnected;
            f.Tick(1000);
            Assert.IsNotNull(f.Grounds.LockoutOf(dropped.Player.Id));

            // A game master taking somebody off a team is nobody's desertion.
            Assert.IsTrue(f.Grounds.LeaveTeam(red));
            Assert.IsNull(f.Grounds.LockoutOf(red.Player.Id));
            Assert.IsNull(f.Grounds.LockoutOf(blue.Player.Id));
        }

        [TestMethod]
        public void EveryArrivalOnTheMapIsShownTheMatchsRules()
        {
            using var f = new Fixture();
            var player = f.Player();
            Drain(player);

            // BATTLEGROUND_RULES_INTRO is always-display: on every arrival, not once.
            for (var arrival = 0; arrival < 2; arrival++)
            {
                f.Grounds.PlayerEntered(player);
                Assert.AreEqual(TutorialId.BattlegroundRulesIntro,
                    Packets(player).OfType<DisplayPlayerTutorialNotificationPacket>().Single().TutorialId, $"arrival {arrival + 1}");
            }
        }

        [TestMethod]
        public void NoTeamOfAnotherInstanceTakesALockedOutPlayer()
        {
            using var f = new Fixture();
            var player = f.Player();
            var blue = f.Join(Battlegrounds.Blue);

            // They left a match on another copy of the map; this is not it.
            f.Grounds.Lock(player.Player.Id, MapId, f.World.Map.InstanceId + 5);

            // Arriving here some way that is not the door, they hear of it.
            f.Grounds.PlayerEntered(player);
            var told = Packets(player).OfType<SystemMessagePacket>().Single().TextMessage;
            StringAssert.Contains(told, "for 15 more minutes you can only play in the instance you left");
            StringAssert.Contains(told, "Leave by the door");

            f.Grounds.TakeLink(player, f.RedDoor);

            Assert.AreEqual(0u, f.Grounds.TeamOf(player.Player));
            Assert.AreEqual(0, f.Teleports.Count(t => t.Client == player));

            var packets = Packets(player);
            Assert.AreEqual(PlayerMessage.EdmundrangeCanNotJoinRedTeamBigtext, packets.OfType<DisplaySystemMessagePacket>().Single().MsgId);
            StringAssert.Contains(packets.OfType<SystemMessagePacket>().Single().TextMessage, "15 more minutes");

            // By the minute begun.
            f.Now += 14 * 60000L + 1000;
            f.Grounds.TakeLink(player, f.RedDoor);
            StringAssert.Contains(Packets(player).OfType<SystemMessagePacket>().Single().TextMessage, "for 1 more minute you");
            Assert.AreEqual(0u, f.Grounds.TeamOf(player.Player));

            // And when it has run out, as anybody.
            f.Now += 59000;
            f.Grounds.PlayerEntered(player);
            Assert.IsFalse(Packets(player).OfType<SystemMessagePacket>().Any());

            f.Grounds.TakeLink(player, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(player.Player));
            Assert.IsNotNull(blue);
        }

        [TestMethod]
        public void TheLockoutIsNotForAGameMasterNorForACommand()
        {
            using var f = new Fixture();
            var master = f.Player();
            var moved = f.Player();
            var other = f.World.Map.InstanceId + 5;
            var copy = new MapChannel { MapInfo = f.World.Map.MapInfo, InstanceId = 9, ClientList = new List<Client>(), IsSharedInstance = true };

            f.Grounds.Lock(master.Player.Id, MapId, other);
            f.Grounds.Lock(moved.Player.Id, MapId, other);
            f.Exempt.Add(master);

            Assert.IsNull(f.Grounds.LockoutFor(master, MapId));
            Assert.IsFalse(f.Grounds.BarredFrom(master, copy, out _));
            Assert.IsNotNull(f.Grounds.LockoutOf(master.Player.Id), "it is kept, and counts once they are no game master");

            f.Grounds.TakeLink(master, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(master.Player));

            // .bg team, which refuses nothing.
            Assert.IsTrue(f.Grounds.BarredFrom(moved, f.World.Map, out _));
            Assert.IsTrue(f.Grounds.Join(moved, Battlegrounds.Blue, force: true));
        }

        [TestMethod]
        public void ADeserterMayGoBackToTheirOwnTeamWhenItIsTheBiggerOne()
        {
            using var f = new Fixture();
            var deserter = f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Red);
            var blueOne = f.Join(Battlegrounds.Blue);
            var blueTwo = f.Join(Battlegrounds.Blue);
            f.Join(Battlegrounds.Blue);

            f.Begin();

            // Red deserted by one, then Blue by two: Red is the bigger team when the deserter
            // comes back, and Blue is closed to them.
            f.Grounds.PlayerLeft(deserter);
            f.Grounds.PlayerLeft(blueOne);
            f.Grounds.PlayerLeft(blueTwo);
            Assert.AreEqual(2, f.Match.Count(Battlegrounds.Red));
            Assert.AreEqual(1, f.Match.Count(Battlegrounds.Blue));

            deserter.Player.Position = Staging;
            Drain(deserter);

            f.Grounds.TakeLink(deserter, f.BlueDoor);
            Assert.AreEqual(0u, f.Grounds.TeamOf(deserter.Player), "the team they left is the only one");
            Drain(deserter);

            // Their own team takes them back, two up or not, with nothing said about joining Blue.
            f.Grounds.TakeLink(deserter, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(deserter.Player));

            var packets = Packets(deserter);
            CollectionAssert.DoesNotContain(packets.OfType<DisplaySystemMessagePacket>().Select(p => p.MsgId).ToArray(), PlayerMessage.EdmundrangeCanNotJoinRedTeamBigtext);
            Assert.IsFalse(packets.OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("join Blue Team")));

            // Anyone else is still held to the balance.
            var newcomer = f.Player();
            f.Grounds.TakeLink(newcomer, f.RedDoor);
            Assert.AreEqual(0u, f.Grounds.TeamOf(newcomer.Player), "3 against 1");
        }

        [TestMethod]
        public void AGroupTakingTurnsAtOnePlaceCannotComeBackToItAllTogether()
        {
            using var f = new Fixture();
            f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Blue);
            f.Begin();

            // Each joins Red while the teams are even, and deserts it: one place, taken in turn.
            var group = new[] { f.Player(), f.Player(), f.Player() };

            foreach (var member in group)
            {
                f.Grounds.TakeLink(member, f.RedDoor);
                Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(member.Player));

                f.Grounds.PlayerLeft(member);
                member.Player.Position = Staging;
                Drain(member);
            }

            Assert.AreEqual(1, f.Match.Count(Battlegrounds.Red));
            Assert.AreEqual(1, f.Match.Count(Battlegrounds.Blue));

            // Back all together: the first takes the place back, and the rest are weighed like
            // anyone. Before, all three were let in past the balance, four against one.
            f.Grounds.TakeLink(group[0], f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(group[0].Player));

            f.Grounds.TakeLink(group[1], f.RedDoor);
            f.Grounds.TakeLink(group[2], f.RedDoor);

            Assert.AreEqual(0u, f.Grounds.TeamOf(group[1].Player));
            Assert.AreEqual(0u, f.Grounds.TeamOf(group[2].Player));
            Assert.AreEqual(2, f.Match.Count(Battlegrounds.Red), "two against one, as far as the balance lets anyone");

            var said = Packets(group[1]).OfType<SystemMessagePacket>().Select(m => m.TextMessage).ToList();
            Assert.IsTrue(said.Any(m => m.Contains("wait for a place on Red Team")), "told to wait");
            Assert.IsFalse(said.Any(m => m.Contains("join Blue Team")), "not to join the team that is closed to them");
        }

        [TestMethod]
        public void ADeserterWhosePlaceWasFilledIsWeighedLikeAnyone()
        {
            using var f = new Fixture();
            var deserter = f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            f.Join(Battlegrounds.Blue);
            f.Begin();

            f.Grounds.PlayerLeft(deserter);
            deserter.Player.Position = Staging;
            Drain(deserter);

            // A newcomer fills the place on Red, and Blue loses one.
            var newcomer = f.Player();
            f.Grounds.TakeLink(newcomer, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(newcomer.Player));
            f.Grounds.PlayerLeft(blue);

            // Two against one, and no place of theirs left open: they wait.
            f.Grounds.TakeLink(deserter, f.RedDoor);
            Assert.AreEqual(0u, f.Grounds.TeamOf(deserter.Player));
            Drain(deserter);

            // Blue gets one back, and there is room on Red by the balance.
            f.Grounds.TakeLink(f.Player(), f.BlueDoor);
            Assert.AreEqual(2, f.Match.Count(Battlegrounds.Blue));

            f.Grounds.TakeLink(deserter, f.RedDoor);
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(deserter.Player));
        }

        [TestMethod]
        public void ALaterDesertionReplacesTheLockoutAndForgivingClearsIt()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Grounds.Lock(red.Player.Id, MapId, f.World.Map.InstanceId + 5);
            f.Begin();
            f.Now += 10 * 60000L;
            f.Grounds.PlayerLeft(red);

            var lockout = f.Grounds.LockoutOf(red.Player.Id);
            Assert.AreEqual(f.World.Map.InstanceId, lockout.InstanceId, "the one left last");
            Assert.AreEqual(f.Now + 15 * 60000L, lockout.Until, "and its time from then");

            Assert.IsTrue(f.Grounds.Forgive(red.Player.Id));
            Assert.IsNull(f.Grounds.LockoutOf(red.Player.Id));
            Assert.AreEqual(0u, f.Grounds.DesertedTeamOf(red.Player.Id));
            Assert.IsFalse(f.Grounds.Forgive(red.Player.Id), "nothing left to forgive");

            f.Grounds.Lock(blue.Player.Id, MapId, 5);
            f.Grounds.Reset();
            Assert.IsNull(f.Grounds.LockoutOf(blue.Player.Id));
        }

        [TestMethod]
        public void ALockoutOfNoMinutesIsNoLockout()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Grounds.Config.LeaverLockoutMinutes = 0;
            f.Begin();
            f.Grounds.PlayerLeft(red);

            Assert.IsNull(f.Grounds.LockoutOf(red.Player.Id));
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.DesertedTeamOf(red.Player.Id), "a deserter all the same");
            Assert.AreEqual(15, new BattlegroundConfig().LeaverLockoutMinutes);
            Assert.IsNotNull(blue);
        }

        #endregion

        #region The match

        [TestMethod]
        public void AMatchWaitsForBothTeamsPreparesAndBegins()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);

            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase);
            Assert.AreEqual(0, f.Grounds.WargameDataOf(red.Player).Count);

            var blue = f.Join(Battlegrounds.Blue);
            Drain(red);

            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);

            var packets = Packets(red);
            StringAssert.Contains(packets.OfType<SystemMessagePacket>().Single().TextMessage, "60 seconds");
            Assert.AreEqual(60, packets.OfType<ScoreBoardGameScorePacket>().Single().RemainingSeconds);

            f.Tick(59000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);
            Assert.IsFalse(Pvp.AreEnemies(red.Player, blue.Player), "not until it begins");

            Drain(red);
            f.Tick(1000);

            Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase);
            Assert.AreEqual(7001u, f.Match.WargameId);
            Assert.IsTrue(Pvp.AreEnemies(red.Player, blue.Player));
            Assert.IsTrue(f.Grounds.WargameDataOf(red.Player)[7001], "Red is the side that is true");
            Assert.IsFalse(f.Grounds.WargameDataOf(blue.Player)[7001]);

            packets = Packets(red);
            Assert.IsTrue(packets.OfType<ScoreBoardActivePacket>().Single().Active);
            Assert.AreEqual(2, packets.OfType<ScoreBoardIndividualUpdatePacket>().Count(), "a row each");
            Assert.AreEqual(20 * 60, packets.OfType<ScoreBoardGameScorePacket>().Single().RemainingSeconds);
            CollectionAssert.IsSubsetOf(new[] { PlayerMessage.PmEdmundrangeBattlegroundStart, PlayerMessage.PmBattlegroundBegins }, Messages(packets));
        }

        [TestMethod]
        public void APreparationWithATeamGoneShortGoesBackToWaiting()
        {
            using var f = new Fixture();

            f.Grounds.Config.MinPlayersPerTeam = 2;

            var reds = new[] { f.Join(Battlegrounds.Red), null };
            f.Join(Battlegrounds.Blue);
            reds[1] = f.Join(Battlegrounds.Red);

            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase, "Blue has one");

            var blue = f.Join(Battlegrounds.Blue);
            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);

            f.Grounds.PlayerLeft(blue);
            Assert.AreEqual(0u, f.Grounds.DesertedTeamOf(blue.Player.Id), "nothing was being played");

            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase);

            f.Tick(120000);
            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase);
        }

        [TestMethod]
        public void TheDoorsAreShutUntilTheMatchBeginsAndTheOtherBaseAlways()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Teleports.Clear();

            // Out on the field before the match: back behind the doors.
            red.Player.Position = Field;
            f.Tick(1000);
            Assert.AreEqual(RedBase, red.Player.Position);
            Assert.IsTrue(Packets(red).OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("doors open")));

            // Anywhere in their own base they are left alone.
            red.Player.Position = RedBase + new Vector3(-40, 0, 0);
            var before = f.Teleports.Count;
            f.Tick(1000);
            Assert.AreEqual(before, f.Teleports.Count);

            f.Begin();
            f.Teleports.Clear();

            // The field is theirs now.
            red.Player.Position = Field;
            blue.Player.Position = Field + new Vector3(10, 0, 0);
            f.Tick(1000);
            Assert.AreEqual(0, f.Teleports.Count);

            // The other team's base never is.
            red.Player.Position = BlueBase + new Vector3(30, 0, 0);
            f.Tick(1000);
            Assert.AreEqual(RedBase, red.Player.Position);
            Assert.IsTrue(Packets(red).OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("Blue Team's base")));

            // The dead lie where they fell.
            blue.Player.Position = RedBase;
            blue.Player.State = CharacterState.Dead;
            f.Tick(1000);
            Assert.AreEqual(RedBase, blue.Player.Position);
        }

        [TestMethod]
        public void APlayerWithNoTeamIsKeptToTheStagingArea()
        {
            using var f = new Fixture();
            var stray = f.Player();
            var master = f.Player();

            f.Exempt.Add(master);
            stray.Player.Position = Field;
            master.Player.Position = Field;

            f.Tick(1000);

            Assert.AreEqual(Staging, stray.Player.Position);
            Assert.AreEqual(Field, master.Player.Position, "a game master goes where they like");

            f.Teleports.Clear();
            f.Tick(1000);
            Assert.AreEqual(0, f.Teleports.Count, "in the staging area they are left alone");
        }

        [TestMethod]
        public void NobodyIsHurtOrHurtsFromInsideTheirOwnBase()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();

            red.Player.Position = Field;
            blue.Player.Position = Field;
            Assert.IsFalse(f.Grounds.Sheltered(red.Player, blue.Player), "on the field");

            blue.Player.Position = BlueBase + new Vector3(44, 0, 0);
            Assert.IsTrue(f.Grounds.Sheltered(red.Player, blue.Player), "hit in their base");
            Assert.IsTrue(f.Grounds.Sheltered(blue.Player, red.Player), "hitting from it");
            Assert.IsTrue(Pvp.Shielded(red.Player, blue.Player));

            blue.Player.Position = BlueBase + new Vector3(46, 0, 0);
            Assert.IsFalse(f.Grounds.Sheltered(red.Player, blue.Player), "past its edge");

            var stray = f.Player();
            Assert.IsFalse(f.Grounds.Sheltered(red.Player, stray.Player), "nobody's business but the match's");
        }

        [TestMethod]
        public void HoldingEveryPointWinsOnceTheMinimumTimeHasPassed()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();
            f.TakeAll(Battlegrounds.Red);

            f.Tick(9 * 60000);
            Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase, "all three, and not ten minutes");

            Drain(red);
            Drain(blue);
            f.Tick(60000);

            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase);
            Assert.AreEqual(1, f.Ended.Count);

            var redPackets = Packets(red);
            var bluePackets = Packets(blue);

            Assert.AreEqual(1, redPackets.OfType<WonBattlegroundPacket>().Count());
            Assert.AreEqual(1, bluePackets.OfType<LostBattlegroundPacket>().Count());
            Assert.IsFalse(redPackets.OfType<ScoreBoardActivePacket>().Single().Active);
            CollectionAssert.IsSubsetOf(
                new[] { PlayerMessage.PmBattlegroundMinimumTimeExpired, PlayerMessage.PmCocpTestMatchOverRedWin, PlayerMessage.PmBattlegroundEnds, PlayerMessage.PmEdmundrangeBattlegroundEnd },
                Messages(redPackets));

            Assert.AreEqual(200, f.Prestige[red], "the win's");
            Assert.AreEqual(50, f.Prestige[blue], "the loss's");
            Assert.IsFalse(Pvp.AreEnemies(red.Player, blue.Player), "the wargame was the match");

            // The field is as a match finds it, and the teams have broken up: the winners on the
            // staging area's upper floor, the losers at its entrance.
            Assert.IsTrue(f.Match.Points.All(p => p.Owner == 0 && p.Object.StateId == UseObjectState.OcpStateUncontrolled));
            Assert.AreEqual(UpperFloor, red.Player.Position);
            Assert.AreEqual(Staging, blue.Player.Position);
            Assert.AreEqual(0u, f.Grounds.TeamOf(red.Player));
            Assert.AreEqual(0u, f.Grounds.TeamOf(blue.Player));

            // The next waits for whoever chooses a team again.
            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Waiting, f.Match.Phase);
            Assert.AreEqual(UpperFloor, red.Player.Position, "the upper floor is the staging area's");

            f.Grounds.Join(red, Battlegrounds.Red, force: false);
            f.Grounds.Join(blue, Battlegrounds.Blue, force: false);
            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);
        }

        [TestMethod]
        public void WhenAMatchEndsTheTeamsBreakUpTheWinnersUpstairsAndTheRestAtTheEntrance()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var mate = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var fallen = f.Join(Battlegrounds.Blue);

            f.Begin();
            fallen.Player.Position = Field;
            fallen.Player.State = CharacterState.Dead;

            foreach (var client in new[] { red, mate, blue, fallen })
                Drain(client);

            f.Grounds.End(f.Match, Battlegrounds.Red);

            Assert.AreEqual(UpperFloor, red.Player.Position);
            Assert.AreEqual(UpperFloor, mate.Player.Position);
            Assert.AreEqual(Staging, blue.Player.Position);
            Assert.AreEqual(Field, fallen.Player.Position, "a body is left where it lies, to revive");
            Assert.AreEqual(0, f.Match.Members.Count, "nobody is on a team");

            foreach (var client in new[] { red, mate, blue, fallen })
            {
                var packets = Packets(client);

                Assert.AreEqual(1, packets.OfType<LeftTeamPacket>().Count());

                // The match's end says it for everyone: nobody is told of each departure.
                CollectionAssert.DoesNotContain(Messages(packets), PlayerMessage.PmPvpRedTeamLeave);
                CollectionAssert.DoesNotContain(Messages(packets), PlayerMessage.PmPvpBlueTeamLeave);
                Assert.IsTrue(packets.OfType<SystemMessagePacket>().Any(m => m.TextMessage.Contains("Choose a team")));
            }

            // Nobody deserted: either team can be joined.
            Assert.IsTrue(f.Grounds.Join(blue, Battlegrounds.Red, force: false));
        }

        [TestMethod]
        public void ADrawPutsEveryoneAtTheEntrance()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();
            f.Grounds.End(f.Match, 0);

            Assert.AreEqual(Staging, red.Player.Position);
            Assert.AreEqual(Staging, blue.Player.Position);
        }

        [TestMethod]
        public void WithNoPlaceForTheWinnersTheyGoToTheEntranceToo()
        {
            using var f = new Fixture(winnersLink: false);
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            Assert.IsNull(f.Grounds.WinnersArrival(f.Match));

            f.Begin();
            f.Grounds.End(f.Match, Battlegrounds.Red);

            Assert.AreEqual(Staging, red.Player.Position);
            Assert.AreEqual(Staging, blue.Player.Position);
        }

        [TestMethod]
        public void TheWinnersArrivalIsNoWayAnywhere()
        {
            using var f = new Fixture();
            var player = f.Player();

            Assert.AreEqual((UpperFloor, 3.1416f), f.Grounds.WinnersArrival(f.Match));
            Assert.IsTrue(f.Grounds.TakeLink(player, f.Winners), "a battleground's link, and nothing happens");
            Assert.AreEqual(0u, f.Grounds.TeamOf(player.Player));
            Assert.AreEqual(0, f.Teleports.Count);
        }

        [TestMethod]
        public void AtTheMaximumTimeTheMostPointsWinThenTheMostKills()
        {
            using (var f = new Fixture())
            {
                f.Join(Battlegrounds.Red);
                f.Join(Battlegrounds.Blue);
                f.Begin();

                f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
                f.Grounds.SetOwner(f.Match, f.Point(Charlie), Battlegrounds.Blue);
                f.Grounds.SetOwner(f.Match, f.Point(Echo), Battlegrounds.Red);

                f.Tick(20 * 60000 - 1000);
                Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase);

                f.Tick(1000);
                CollectionAssert.AreEqual(new[] { Battlegrounds.Blue }, f.Ended);
            }

            using (var f = new Fixture())
            {
                var red = f.Join(Battlegrounds.Red);
                var blue = f.Join(Battlegrounds.Blue);
                f.Begin();

                f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
                f.Grounds.SetOwner(f.Match, f.Point(Echo), Battlegrounds.Red);
                f.Grounds.Kill(red, blue);

                Assert.AreEqual(Battlegrounds.Red, Battlegrounds.Leader(f.Match));

                f.Tick(20 * 60000);
                CollectionAssert.AreEqual(new[] { Battlegrounds.Red }, f.Ended);
            }

            using (var f = new Fixture())
            {
                var red = f.Join(Battlegrounds.Red);
                var blue = f.Join(Battlegrounds.Blue);
                f.Begin();
                Drain(red);

                f.Tick(20 * 60000 - 30000);
                f.Tick(30000);

                CollectionAssert.AreEqual(new[] { 0u }, f.Ended, "level on both: nobody's");
                Assert.AreEqual(50, f.Prestige[red]);
                Assert.AreEqual(50, f.Prestige[blue]);

                var packets = Packets(red);
                Assert.IsFalse(packets.OfType<WonBattlegroundPacket>().Any() || packets.OfType<LostBattlegroundPacket>().Any());
                CollectionAssert.IsSubsetOf(new[] { PlayerMessage.PmBattleground5MinuteWarning, PlayerMessage.PmBattleground1MinuteWarning }, Messages(packets));
            }
        }

        [TestMethod]
        public void ATeamWithNobodyLeftHasLostUnlessAGameMasterStartedIt()
        {
            using (var f = new Fixture())
            {
                var red = f.Join(Battlegrounds.Red);
                var blue = f.Join(Battlegrounds.Blue);
                f.Begin();

                f.Grounds.PlayerLeft(blue);
                f.Tick(1000);

                CollectionAssert.AreEqual(new[] { Battlegrounds.Red }, f.Ended);
                Assert.IsFalse(f.Prestige.ContainsKey(red), "a match cut short is worth nothing");
                Assert.AreEqual(1, Packets(red).OfType<WonBattlegroundPacket>().Count(), "won all the same");
            }

            using (var f = new Fixture())
            {
                var red = f.Join(Battlegrounds.Red);
                var blue = f.Join(Battlegrounds.Blue);
                f.Begin();
                f.Tick(10 * 60000);

                f.Grounds.PlayerLeft(blue);
                f.Tick(1000);

                Assert.AreEqual(200, f.Prestige[red], "past its minimum time it is a match played");
            }

            using (var f = new Fixture())
            {
                f.Join(Battlegrounds.Red);

                f.Grounds.Start(f.Match, forced: true);
                f.Tick(60000);

                Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase);
                Assert.AreEqual(0, f.Ended.Count);
            }
        }

        #endregion

        #region Control points

        [TestMethod]
        public void APointIsTakenByUsingItOnceItsBaneAreDeadAndTheMatchIsRunning()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var stray = f.Player();
            var point = f.Point(Whiskey);

            f.Garrison[Whiskey] = ControlPoints.Garrison.Down;
            f.Tick(1000);
            Assert.IsFalse(point.Object.IsEnabled, "out of service before the match");
            Assert.IsFalse(f.Grounds.MayCapture(red, point));

            f.Begin();
            f.Garrison[Whiskey] = ControlPoints.Garrison.Standing;
            f.Tick(1000);
            Assert.IsFalse(point.Object.IsEnabled, "its Bane stand");
            Assert.IsFalse(f.Grounds.MayCapture(red, point));

            f.Garrison[Whiskey] = ControlPoints.Garrison.Down;
            f.Tick(1000);
            Assert.IsTrue(point.Object.IsEnabled);
            Assert.IsTrue(f.Grounds.MayCapture(red, point));
            Assert.IsFalse(f.Grounds.MayCapture(stray, point), "no team");
            Assert.AreSame(point, f.Grounds.PointOf(point.Object));
            Assert.AreEqual(10000u, f.Grounds.CaptureMsOf(point));

            Drain(red);
            f.Grounds.Claiming(red, point);
            var told = Packets(red);
            var claiming = told.OfType<DisplayClientMessagePacket>().Single();
            Assert.AreEqual(PlayerMessage.PmControlpointClaiming, claiming.MsgId);
            Assert.AreEqual("Red Team", claiming.Args["faction"]);
            Assert.AreEqual("Whiskey", claiming.Args["cpName"]);

            // Across the middle of the screen too, as the open world's points are (bigtexttype
            // CONTROL_POINT_CLAIMING).
            var banner = told.OfType<DisplayPlayerNotificationPacket>().Single();
            Assert.AreEqual((PlayerNotificationType.Big, PlayerMessage.PmControlpointClaiming), (banner.NotificationType, banner.MsgId));
            Assert.AreEqual("Red Team", banner.Args["faction"]);
            Assert.AreEqual("Whiskey", banner.Args["cpName"]);

            // Begun again within ControlPoints.ClaimAnnounceGapMs: the match is not told again;
            // past it, it is.
            f.Grounds.Claiming(red, point);
            Assert.AreEqual(0, Packets(red).OfType<DisplayClientMessagePacket>().Count(m => m.MsgId == PlayerMessage.PmControlpointClaiming));

            // The gap is the team's: the other team starting on the point inside it is told, and
            // so is the first team starting again after them.
            f.Grounds.Claiming(blue, point);
            Assert.AreEqual("Blue Team", Packets(red).OfType<DisplayClientMessagePacket>().Single(m => m.MsgId == PlayerMessage.PmControlpointClaiming).Args["faction"]);
            f.Grounds.Claiming(red, point);
            Assert.AreEqual("Red Team", Packets(red).OfType<DisplayClientMessagePacket>().Single(m => m.MsgId == PlayerMessage.PmControlpointClaiming).Args["faction"]);
            f.Grounds.Claiming(red, point);
            Assert.AreEqual(0, Packets(red).OfType<DisplayClientMessagePacket>().Count(m => m.MsgId == PlayerMessage.PmControlpointClaiming));

            f.Now += ControlPoints.ClaimAnnounceGapMs;
            f.Grounds.Claiming(red, point);
            Assert.AreEqual(1, Packets(red).OfType<DisplayClientMessagePacket>().Count(m => m.MsgId == PlayerMessage.PmControlpointClaiming));

            Assert.IsTrue(f.Grounds.Captured(red, point));

            Assert.AreEqual(Battlegrounds.Red, point.Owner);
            Assert.AreEqual(UseObjectState.OcpStateTeamControlled, point.Object.StateId);
            Assert.AreEqual(1, f.Match.Scores[red.Player.Id].Captures);
            Assert.AreEqual(50, f.Prestige[red]);
            Assert.AreEqual(50, f.Match.Scores[red.Player.Id].Prestige);

            var packets = Packets(blue);
            var score = packets.OfType<ScoreBoardGameScorePacket>().Last();
            Assert.AreEqual(Battlegrounds.Red, score.ControlPoints[12], "by the client's id for Whiskey");
            Assert.AreEqual(0u, score.ControlPoints[10]);
            Assert.AreEqual(0u, score.ControlPoints[11]);
            CollectionAssert.IsSubsetOf(new[] { PlayerMessage.PmBattlegroundCpTaken, PlayerMessage.PmControlpointOwned }, Messages(packets));
            var taken = packets.OfType<DisplayPlayerNotificationPacket>().Single(p => p.MsgId == PlayerMessage.PmControlpointOwned);
            Assert.AreEqual(PlayerNotificationType.Big, taken.NotificationType, "bigtexttype CONTROL_POINT_OWNED");
            Assert.AreEqual("Red Team", taken.Args["faction"]);

            var marker = packets.OfType<UpdateMapMarkerPacket>().First(p => p.MarkerEntityId == 9101);
            Assert.IsTrue(marker.State.TeamOwned);
            Assert.AreEqual(Battlegrounds.Red, marker.State.OwnerTeamId);

            // Theirs: not for them to take again, and Blue's to take from them.
            Assert.IsFalse(f.Grounds.MayCapture(red, point));
            Assert.IsFalse(f.Grounds.Captured(red, point));
            Assert.IsTrue(f.Grounds.Captured(blue, point));
            Assert.AreEqual(Battlegrounds.Blue, point.Owner);
            Assert.AreEqual(UseObjectState.OcpStateTeamControlled, point.Object.StateId);

            // Taken back: counted, and worth nothing the second time.
            Assert.IsTrue(f.Grounds.Captured(red, point));
            Assert.AreEqual(2, f.Match.Scores[red.Player.Id].Captures);
            Assert.AreEqual(50, f.Prestige[red]);
        }

        [TestMethod]
        public void AMatchIsClosedToEveryoneButAPlayersOwnTeam()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var mate = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var onlooker = f.Player();

            Assert.IsTrue(Pvp.MayHelp(onlooker.Player, red.Player), "until the match runs anyone may");
            Assert.IsTrue(Pvp.MayHelp(blue.Player, red.Player));

            f.Begin();

            Assert.IsTrue(Pvp.MayHelp(mate.Player, red.Player), "their team");
            Assert.IsFalse(Pvp.MayHelp(blue.Player, red.Player), "the other team");
            Assert.IsFalse(Pvp.MayHelp(onlooker.Player, red.Player), "on no team");
            Assert.IsTrue(Pvp.MayTrade(red.Player, mate.Player));
            Assert.IsFalse(Pvp.MayTrade(red.Player, onlooker.Player));

            red.Player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 1000, 1000, 400, 0, 0);

            Assert.AreEqual(0, ActorManager.Instance.Heal(red.Player, 200, onlooker.Player.EntityId));
            Assert.AreEqual(200, ActorManager.Instance.Heal(red.Player, 200, mate.Player.EntityId));

            // Dead in the match: revived by their team, and by nobody else.
            red.Player.State = CharacterState.Dead;
            Assert.IsFalse(PlayerDeath.OfferRevive(f.World.Map, onlooker.Player, red.Player, 100));
            Assert.IsTrue(PlayerDeath.OfferRevive(f.World.Map, mate.Player, red.Player, 100));
            red.Player.State = CharacterState.Idle;
        }

        [TestMethod]
        public void TheMedicalMarkerOverADeadPlayerIsInTheirTeamsColour()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();

            foreach (var (client, level) in new[] { (red, PlayerDeath.RezMeRed), (blue, PlayerDeath.RezMeBlue) })
            {
                client.Player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 1000, 1000, 0, 0, 0);
                PlayerDeath.AtZero(f.World.Map, client.Player, null);

                // OVERHEAD_MEDICAL_PVP_RED at 2, _BLUE at 1.
                Assert.AreEqual(level, client.Player.ActiveEffects.Values.Single(e => e.TypeId == PlayerDeath.RezMeTypeId).EffectLevel);
            }
        }

        [TestMethod]
        public void AUseOfAPointsObjectThatRunsItsTimeTakesThePoint()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var point = f.Point(Charlie);

            f.Begin();
            red.Player.Position = point.Object.Position;
            blue.Player.Position = point.Object.Position;

            // Interrupted: nothing.
            point.Object.TriggeredByPlayers.Add(red);
            DynamicObjectManager.Instance.CaptureControlPointRecovery(f.World.Map,
                new ActionData(red.Player, ActionId.UseObject, DynamicObjectManager.ControlPointUseArgId, 10000) { IsInrerrupted = true });
            Assert.AreEqual(0u, point.Owner);
            Assert.AreEqual(0, point.Object.TriggeredByPlayers.Count);

            // Run to its end.
            point.Object.TriggeredByPlayers.Add(red);
            DynamicObjectManager.Instance.CaptureControlPointRecovery(f.World.Map,
                new ActionData(red.Player, ActionId.UseObject, DynamicObjectManager.ControlPointUseArgId, 10000));
            Assert.AreEqual(Battlegrounds.Red, point.Owner);
            Assert.AreEqual(UseObjectState.OcpStateTeamControlled, point.Object.StateId, "not flipped as a scene's object is");

            // Their own already: a second use changes nothing.
            point.Object.TriggeredByPlayers.Add(red);
            DynamicObjectManager.Instance.CaptureControlPointRecovery(f.World.Map,
                new ActionData(red.Player, ActionId.UseObject, DynamicObjectManager.ControlPointUseArgId, 10000));
            Assert.AreEqual(Battlegrounds.Red, point.Owner);
            Assert.AreEqual(1, f.Match.Scores[red.Player.Id].Captures);

            // Walked off before it was up.
            blue.Player.Position = point.Object.Position + new Vector3(50, 0, 0);
            point.Object.TriggeredByPlayers.Add(blue);
            DynamicObjectManager.Instance.CaptureControlPointRecovery(f.World.Map,
                new ActionData(blue.Player, ActionId.UseObject, DynamicObjectManager.ControlPointUseArgId, 10000));
            Assert.AreEqual(Battlegrounds.Red, point.Owner);
        }

        [TestMethod]
        public void TheSimulatedBaneStandOnceAMatchAndComeBackForTheNext()
        {
            using var f = new Fixture();
            var pool = new SpawnPool { DbId = 9201, Mode = SpawnPoolManager.ModeControlPoint, RespawnTime = 60000, SpawnSlot = new List<SpawnPoolSlot>() };

            f.World.Map.SpawnPools.Add(pool);
            f.Grounds.Reset();

            var match = f.Match;

            Assert.IsTrue(pool.IsGarrison && !pool.Suspended && !pool.HasSpawned, "a match finds them due");
            Assert.AreEqual(pool.RespawnTime, pool.UpdateTimer, "at once");

            f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Blue);

            // The spawn worker has set them down.
            pool.HasSpawned = true;
            pool.AliveCreatures = 3;
            f.Tick(1000);
            Assert.IsTrue(pool.Suspended, "and sets down no more");

            f.Begin();
            pool.AliveCreatures = 0;
            f.Tick(60000);
            Assert.IsTrue(pool.Suspended, "dead for the match");

            f.Grounds.End(match, Battlegrounds.Red);
            Assert.IsTrue(!pool.Suspended && !pool.HasSpawned && pool.UpdateTimer == pool.RespawnTime, "and back for the next");
        }

        [TestMethod]
        public void APointsObjectIsToldWhoseItIs()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var point = f.Point(Echo);

            Assert.AreEqual(UseObjectState.OcpStateUncontrolled, point.Object.StateId);
            Assert.AreEqual(-1, Battlegrounds.OwnerIdOf(0), "nobody's has no effect on it");

            Drain(red);
            f.Grounds.ShowTo(red, point.Object);
            Assert.AreEqual(-1, Packets(red).OfType<SetOwnerIdPacket>().Single().OwnerId);

            f.Grounds.SetOwner(f.Match, point, Battlegrounds.Blue);
            f.Grounds.ShowTo(red, point.Object);
            Assert.AreEqual(2, Packets(red).OfType<SetOwnerIdPacket>().Last().OwnerId);

            f.Grounds.ShowTo(red, new DynamicObject());
            Assert.AreEqual(0, Packets(red).Count, "no point of a match's");

            Assert.IsTrue(f.Grounds.MarkerStateOf(f.World.Map, point.Source).TeamOwned);
            Assert.AreEqual(Battlegrounds.Blue, f.Grounds.MarkerStateOf(f.World.Map, point.Source).OwnerTeamId);
        }

        [TestMethod]
        public void TheWorldsControlPointRulesLeaveABattlegroundsPointsAlone()
        {
            using var f = new Fixture();
            var points = new ControlPoints();

            points.Load(
                new[]
                {
                    new ControlPointEntry { Id = 7, MapContextId = MapId, Name = "Whiskey", ClassId = 10000071, PosX = 10, PosZ = 10, DefaultOwner = ControlPointEntry.OwnerBane },
                    new ControlPointEntry { Id = 8, MapContextId = 999, Name = "Elsewhere", ClassId = 3814, DefaultOwner = ControlPointEntry.OwnerBane }
                },
                new[]
                {
                    new ControlPointLinkEntry { ControlPointId = 7, Kind = ControlPointLinkEntry.KindBanePool, ObjectId = 9201 },
                    new ControlPointLinkEntry { ControlPointId = 7, Kind = ControlPointLinkEntry.KindHospital, ObjectId = WhiskeyHospital },
                    new ControlPointLinkEntry { ControlPointId = 8, Kind = ControlPointLinkEntry.KindHospital, ObjectId = 9302 }
                },
                null);

            var ours = points.ById(7);

            Assert.IsTrue(ours.IsBattleground);
            Assert.IsFalse(points.ById(8).IsBattleground);
            CollectionAssert.Contains(ours.BanePools.ToArray(), 9201u);
            CollectionAssert.Contains(ours.Hospitals.ToArray(), WhiskeyHospital);

            Assert.IsTrue(points.IsOpen(WhiskeyHospital), "its hospital is not the Bane's to shut");
            Assert.IsFalse(points.IsOpen(9302), "as another point's is");
            Assert.IsFalse(points.HoldsBack(new SpawnPool { DbId = 9201, HasSpawned = true }));

            points.Place(f.World.Map);
            Assert.IsNull(ours.Object, "the match sets its own down");
            Assert.IsFalse(points.SetOwner(ours, ControlPoints.Afs, null));
        }

        #endregion

        #region A point's defences

        /// <summary>The ownable force field (OWNABLEFORCEFIELD), as Edmund_range_defenses puts one in each gate.</summary>
        private const EntityClasses OwnableField = (EntityClasses)10000083;

        /// <summary>One of the point's turret pools, on the fixture's map, with a turret of it standing.</summary>
        private static (SpawnPool Pool, Creature Turret) Turret(Fixture f, uint point, uint poolId)
        {
            var pool = new SpawnPool
            {
                DbId = poolId,
                Mode = SpawnPoolManager.ModeControlPoint,
                RespawnTime = 180_000,
                MapContextId = MapId,
                RuntimeMapChannel = f.World.Map,
                Position = f.Point(point).Source.Position,
                SpawnSlot = new List<SpawnPoolSlot>()
            };

            f.World.Map.SpawnPools.Add(pool);
            f.Point(point).Source.AfsPools.Add(poolId);

            var turret = new Creature { SpawnPool = pool, RuntimeMapChannel = f.World.Map, TargetCategory = TargetCategory.Friendly };

            return (pool, turret);
        }

        /// <summary>A gate's field of the point: a world_destructible row of the ownable field, put down on the fixture's map.</summary>
        private static PlacedDestructibles.Live Gate(Fixture f, uint point, uint rowId)
        {
            var classes = EntityClassManager.Instance.LoadedEntityClasses;

            if (!classes.ContainsKey(OwnableField))
                classes[OwnableField] = new EntityClass((uint)OwnableField, "UsableOwnableForceFieldHumOutpostV01", 0, 1,
                    new List<AugmentationType> { AugmentationType.OwnableForceField }, true);

            PlacedDestructibles.Load(new[]
            {
                new WorldDestructibleEntry
                {
                    Id = rowId, MapContextId = MapId, ClassId = (uint)OwnableField, PosX = -100, PosY = 100, PosZ = 30,
                    Side = WorldDestructibleEntry.SideBane, Comment = "fixture gate"
                }
            });
            PlacedDestructibles.Place(f.World.Map);
            f.Point(point).Source.Fields.Add(rowId);

            return PlacedDestructibles.LiveOf(f.World.Map, rowId);
        }

        private static void ForgetGates(Fixture f)
        {
            PlacedDestructibles.Forget(f.World.Map);
            PlacedDestructibles.Load(null);
            PlacedDestructibles.Reset();
        }

        [TestMethod]
        public void APointsTurretsStandForItsHolderAndFightTheOtherTeam()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var stray = f.Player();
            var (pool, turret) = Turret(f, Whiskey, 9301);

            f.Begin();
            Assert.AreEqual(0u, f.Grounds.TeamOf(turret), "nobody holds it");
            Assert.IsFalse(Pvp.IsEnemySummon(blue.Player, turret));

            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Red);
            Assert.IsTrue(pool.IsGarrison, "set down for Red Team");
            Assert.IsFalse(pool.Suspended);
            Assert.IsFalse(pool.HasSpawned);
            Assert.AreEqual(pool.RespawnTime, pool.UpdateTimer, "at once, not a respawn time later");

            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(turret));
            Assert.IsTrue(Pvp.IsEnemySummon(blue.Player, turret), "Blue Team's to shoot");
            Assert.IsFalse(Pvp.IsEnemySummon(red.Player, turret), "not its own team's");
            Assert.IsFalse(Pvp.IsEnemySummon(stray.Player, turret), "nor anyone on no team");
            Assert.AreEqual(TargetCategory.Hostile, Pvp.CategoryFor(turret, blue.Player));
            Assert.AreEqual(TargetCategory.Friendly, Pvp.CategoryFor(turret, red.Player));
            Assert.IsTrue(Pvp.SummonMayFight(turret, blue.Player.EntityId), "it goes for Blue Team");
            Assert.IsFalse(Pvp.SummonMayFight(turret, red.Player.EntityId));
            Assert.IsFalse(Pvp.SummonMayFight(turret, stray.Player.EntityId));

            // Taken by Blue Team: Red's turret goes, and Blue's is set down at once.
            pool.HasSpawned = true;
            pool.UpdateTimer = 0;
            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
            Assert.IsFalse(pool.HasSpawned);
            Assert.AreEqual(pool.RespawnTime, pool.UpdateTimer);
            Assert.AreEqual(Battlegrounds.Blue, f.Grounds.TeamOf(turret));
            Assert.IsTrue(Pvp.SummonMayFight(turret, red.Player.EntityId));
            Assert.IsFalse(Pvp.SummonMayFight(turret, blue.Player.EntityId));

            // The match over: nobody's, and no turret stands.
            f.Grounds.End(f.Match, Battlegrounds.Blue);
            Assert.AreEqual(0u, f.Grounds.TeamOf(turret));
            Assert.IsTrue(pool.Suspended);
            Assert.IsFalse(pool.IsGarrison);
            Assert.IsFalse(Pvp.SummonMayFight(turret, red.Player.EntityId));
        }

        [TestMethod]
        public void APointsFieldsStopEveryoneUntilATeamHoldsItAndThenTheOtherTeam()
        {
            using var f = new Fixture();
            var now = PlacedDestructibles.Now;
            PlacedDestructibles.Now = () => f.Now;

            try
            {
                var red = f.Join(Battlegrounds.Red);
                var blue = f.Join(Battlegrounds.Blue);
                var stray = f.Player();
                var gate = Gate(f, Whiskey, 9401);
                var field = gate.Field;

                Assert.IsNotNull(field);
                f.Tick(1000);
                field = gate.Field;
                Assert.IsTrue(field.IsTeamField, "the match makes a point's field a team's");
                Assert.AreEqual(0u, field.Team);
                Assert.AreEqual(ForceFields.Side.B, field.Side, "the Bane's to creatures");
                foreach (var client in new[] { red, blue, stray })
                {
                    Assert.IsTrue(ForceFields.StopsPlayer(field, client.Player), "nobody's stops every player");
                    Assert.IsTrue(ForceFields.MayShoot(field, client.Player));
                }

                f.Begin();
                f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Red);
                field = gate.Field;
                Assert.AreEqual(Battlegrounds.Red, field.Team);
                Assert.AreEqual(ForceFields.Side.A, field.Side);
                Assert.IsFalse(ForceFields.StopsPlayer(field, red.Player), "Red Team walks through");
                Assert.IsFalse(ForceFields.MayShoot(field, red.Player));
                Assert.IsTrue(ForceFields.StopsPlayer(field, blue.Player), "Blue Team is stopped");
                Assert.IsTrue(ForceFields.MayShoot(field, blue.Player), "and may shoot it down");
                Assert.IsTrue(ForceFields.StopsPlayer(field, stray.Player));
                Assert.AreEqual(TargetCategory.Friendly, ForceFields.CategoryFor(field, red.Player));
                Assert.AreEqual(TargetCategory.Hostile, ForceFields.CategoryFor(field, blue.Player));
                Assert.AreEqual(((byte)255, (byte)48, (byte)32, (byte)96), ForceFields.HueOf(field), "red");

                // Stepping through it is Red Team's alone (MovementChecks).
                var outside = field.Position + new Vector3(0, 2, -2);
                var inside = field.Position + new Vector3(0, 2, 2);
                Assert.IsNull(MovementChecks.CrossedField(new[] { field }, outside, inside, red.Player));
                Assert.AreSame(field, MovementChecks.CrossedField(new[] { field }, outside, inside, blue.Player));

                // Shot down by Blue Team, it is back the match's time later while Red holds the point.
                Assert.IsTrue(PlacedDestructibles.Destroy(gate, blue.Player));
                Assert.IsFalse(ForceFields.StopsPlayer(field, blue.Player), "down");
                PlacedDestructibles.Worker(f.World.Map);
                Assert.AreEqual(f.Now + f.Grounds.FieldRespawnMs, gate.RespawnAt);
                Assert.AreEqual(180_000L, f.Grounds.FieldRespawnMs, "three minutes");
                f.Now += f.Grounds.FieldRespawnMs;
                PlacedDestructibles.Worker(f.World.Map);
                Assert.IsFalse(gate.IsDown, "back up");

                // Down again and the point taken: up at once, and Blue Team's.
                Assert.IsTrue(PlacedDestructibles.Destroy(gate, blue.Player));
                f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
                field = gate.Field;
                Assert.IsFalse(gate.IsDown, "the new holder's at once");
                Assert.AreEqual(Battlegrounds.Blue, field.Team);
                Assert.IsTrue(ForceFields.StopsPlayer(field, red.Player));
                Assert.IsFalse(ForceFields.StopsPlayer(field, blue.Player));
                Assert.AreEqual(((byte)48, (byte)96, (byte)255, (byte)96), ForceFields.HueOf(field), "blue");

                // The match over: nobody's again.
                f.Grounds.End(f.Match, Battlegrounds.Blue);
                field = gate.Field;
                Assert.AreEqual(0u, field.Team);
                Assert.IsTrue(ForceFields.StopsPlayer(field, blue.Player));
            }
            finally
            {
                PlacedDestructibles.Now = now;
                ForgetGates(f);
            }
        }

        /// <summary>A point's medic's pool, as Edmund_range_medics links one (kind 7), with the medic standing.</summary>
        private static (SpawnPool Pool, Creature Medic) Medic(Fixture f, uint point, uint poolId)
        {
            var pool = new SpawnPool
            {
                DbId = poolId,
                Mode = SpawnPoolManager.ModeControlPoint,
                RespawnTime = 300_000,
                MapContextId = MapId,
                RuntimeMapChannel = f.World.Map,
                Position = f.Point(point).Source.Position,
                SpawnSlot = new List<SpawnPoolSlot>()
            };

            f.World.Map.SpawnPools.Add(pool);
            f.Point(point).Source.ServicePools.Add(poolId);

            return (pool, new Creature { SpawnPool = pool, RuntimeMapChannel = f.World.Map, TargetCategory = TargetCategory.Friendly });
        }

        private static List<string> SystemLines(Client client) =>
            Packets(client).OfType<SystemMessagePacket>().Select(p => p.TextMessage).ToList();

        [TestMethod]
        public void APointsMedicIsItsHoldersAndWhileHeIsDeadItsHospitalIsClosed()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var (pool, medic) = Medic(f, Whiskey, 9501);

            f.Begin();
            Assert.AreEqual(0u, f.Grounds.TeamOf(medic));
            CollectionAssert.DoesNotContain(f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToList(), WhiskeyHospital);

            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Red);
            Assert.IsTrue(pool.IsGarrison, "set down for Red Team");
            Assert.IsFalse(pool.Suspended);
            Assert.AreEqual(pool.RespawnTime, pool.UpdateTimer, "at once");
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(medic));
            Assert.IsTrue(Pvp.IsEnemySummon(blue.Player, medic), "Blue Team's to kill");
            Assert.AreEqual(TargetCategory.Hostile, Pvp.CategoryFor(medic, blue.Player));
            Assert.AreEqual(TargetCategory.Friendly, Pvp.CategoryFor(medic, red.Player));
            Assert.IsFalse(f.Grounds.FightsForTeam(medic), "a medic fights nobody");
            Assert.IsFalse(Pvp.SummonMayFight(medic, blue.Player.EntityId));
            Assert.IsTrue(f.Grounds.MedicUp(f.Match, f.Point(Whiskey)), "on his way");
            CollectionAssert.Contains(f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToList(), WhiskeyHospital);

            // Killed: the hospital is closed to Red Team, who are told.
            pool.HasSpawned = true;
            pool.AliveCreatures = 0;
            Drain(red);
            Drain(blue);
            f.Tick(1000);
            Assert.IsFalse(f.Grounds.MedicUp(f.Match, f.Point(Whiskey)));
            CollectionAssert.DoesNotContain(f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToList(), WhiskeyHospital);
            CollectionAssert.Contains(f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToList(), RedHospital, "their base's stays");
            Assert.IsTrue(SystemLines(red).Any(t => t.Contains("Whiskey's medic is dead")));
            Assert.IsFalse(SystemLines(blue).Any(t => t.Contains("medic")), "the other team is not told");

            // His pool brings him back: open again.
            pool.AliveCreatures = 1;
            f.Tick(1000);
            CollectionAssert.Contains(f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToList(), WhiskeyHospital);
            Assert.IsTrue(SystemLines(red).Any(t => t.Contains("Whiskey's medic is back")));

            // Dead, and the point taken: Blue Team's medic is set down at once, and their hospital open.
            pool.AliveCreatures = 0;
            f.Tick(1000);
            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
            Assert.IsFalse(pool.HasSpawned);
            Assert.AreEqual(Battlegrounds.Blue, f.Grounds.TeamOf(medic));
            CollectionAssert.Contains(f.Grounds.HospitalsFor(blue.Player).Select(h => h.TeleporterId).ToList(), WhiskeyHospital);

            f.Grounds.End(f.Match, Battlegrounds.Blue);
            Assert.IsTrue(pool.Suspended, "nobody's: no medic");
            Assert.AreEqual(0u, f.Grounds.TeamOf(medic));
        }

        [TestMethod]
        public void APointsWaypointIsClosedAndShownDark()
        {
            using var f = new Fixture();
            const uint waypointId = 528, otherId = 9999;
            var info = new WaypointInfo(waypointId, false, WaypointType.Waypoint);
            var pad = new DynamicObject
            {
                MapContextId = MapId, DynamicObjectType = DynamicObjectType.Waypoint, ObjectData = info,
                StateId = UseObjectState.TsState1, EntityClassId = (EntityClasses)Battlegrounds.BlueTeleporterClassId
            };

            f.Grounds.PointsOn(MapId).Single(p => p.Id == Whiskey).Waypoints.Add(waypointId);
            f.World.Map.Teleporters[waypointId] = pad;

            Assert.IsNotNull(f.Match);
            Assert.IsTrue(info.Contested, "closed: neither gained, listed nor answered");
            Assert.AreEqual(UseObjectState.TsState0, pad.StateId, "the pad without its field");
            Assert.IsTrue(f.Grounds.IsClosedWaypoint(pad));
            Assert.IsTrue(f.Grounds.IsPointWaypoint(MapId, waypointId));
            Assert.IsFalse(f.Grounds.IsPointWaypoint(MapId, otherId));
            Assert.IsFalse(f.Grounds.IsPointWaypoint(999, waypointId), "no battleground there");
            Assert.IsFalse(f.Grounds.IsClosedWaypoint(new DynamicObject
            {
                MapContextId = MapId, ObjectData = new WaypointInfo(otherId, false, WaypointType.Waypoint)
            }), "a waypoint no point has");

            // Through a whole match and its end, still closed.
            f.Join(Battlegrounds.Red);
            f.Join(Battlegrounds.Blue);
            f.Begin();
            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Red);
            Assert.IsTrue(info.Contested, "a team holding the point opens nothing");
            f.Grounds.End(f.Match, Battlegrounds.Red);
            Assert.IsTrue(info.Contested);
            Assert.AreEqual(UseObjectState.TsState0, pad.StateId);
        }

        #endregion

        #region Fighting

        [TestMethod]
        public void AKillBetweenTheTeamsIsCountedAndGeneratesPrestige()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var mate = f.Join(Battlegrounds.Red);

            red.Player.Level = 50;
            blue.Player.Level = 50;

            f.Grounds.Kill(red, blue);
            Assert.IsTrue(f.Match.Scores.Values.All(s => s.Kills == 0 && s.Deaths == 0), "nothing is being played");

            f.Begin();
            Drain(blue);

            f.Grounds.Kill(red, blue);
            f.Grounds.Kill(red, mate);

            var killer = f.Match.Scores[red.Player.Id];
            var victim = f.Match.Scores[blue.Player.Id];

            Assert.AreEqual(1, killer.Kills);
            Assert.AreEqual(1, victim.Deaths);
            Assert.AreEqual(0, f.Match.Scores[mate.Player.Id].Deaths, "their own team's is not");
            Assert.AreEqual(PvpPrestige.BaseGenerated, killer.Prestige);
            Assert.AreEqual(PvpPrestige.BaseGenerated, f.Prestige[red]);
            Assert.IsFalse(f.Prestige.ContainsKey(blue), "nothing is stolen");
            Assert.AreEqual(1, f.Match.Kills(Battlegrounds.Red));

            // The killer's row has prestige to tell of and goes whole; the victim's has a death and nothing else.
            var packets = Packets(blue);
            var row = packets.OfType<ScoreBoardIndividualUpdatePacket>().Single();
            var tracker = packets.OfType<ScoreBoardTrackerUpdatePacket>().Single();

            Assert.AreEqual((red.Player.EntityId, 1, PvpPrestige.BaseGenerated), (row.EntityId, row.Kills, row.Prestige));
            Assert.AreEqual((blue.Player.EntityId, 0, 1), (tracker.EntityId, tracker.Kills, tracker.Deaths));

            // Once from one victim in the interval: no prestige this time, and both go as the two numbers.
            f.Grounds.Kill(red, blue);
            Assert.AreEqual(2, killer.Kills);
            Assert.AreEqual(PvpPrestige.BaseGenerated, f.Prestige[red]);

            packets = Packets(mate);
            Assert.AreEqual(1, packets.OfType<ScoreBoardIndividualUpdatePacket>().Count(), "the first kill's, and none for the second");
            CollectionAssert.AreEqual(
                new[] { (blue.Player.EntityId, 0, 1), (red.Player.EntityId, 2, 0), (blue.Player.EntityId, 0, 2) },
                packets.OfType<ScoreBoardTrackerUpdatePacket>().Select(t => (t.EntityId, t.Kills, t.Deaths)).ToArray(),
                "to everyone on the map, in the order they happened");
            Assert.IsFalse(packets.OfType<ScoreBoardFullUpdatePacket>().Any());
        }

        [TestMethod]
        public void AKillSendsARowWholeWhenItHasDamageOrHealingWaiting()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();

            // Blue has hurt red since the rows last went out: the death goes with the damage, not ahead of it.
            f.Grounds.Damaged(blue.Player, red.Player, 75);
            f.Grounds.Kill(red, blue);

            var packets = Packets(red);

            Assert.IsFalse(packets.OfType<ScoreBoardTrackerUpdatePacket>().Any(r => r.EntityId == blue.Player.EntityId));

            var row = packets.OfType<ScoreBoardIndividualUpdatePacket>().Single(r => r.EntityId == blue.Player.EntityId);

            Assert.AreEqual((1, 75), (row.Deaths, row.Damage));

            // Sent, so the clock has nothing left to send for it.
            f.Tick(Battlegrounds.ScoreRefreshMs);
            Assert.IsFalse(Packets(red).OfType<ScoreBoardIndividualUpdatePacket>().Any(r => r.EntityId == blue.Player.EntityId));
        }

        [TestMethod]
        public void DamageToTheOtherTeamAndHealingOfTheirOwnGoOnAPlayersRow()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var mate = f.Join(Battlegrounds.Red);

            f.Begin();

            f.Grounds.Damaged(red.Player, blue.Player, 120);
            f.Grounds.Damaged(red.Player, mate.Player, 500);
            f.Grounds.Damaged(red.Player, blue.Player, -5);
            f.Grounds.Healed(red.Player.EntityId, mate.Player, 80);
            f.Grounds.Healed(red.Player.EntityId, red.Player, 20);
            f.Grounds.Healed(red.Player.EntityId, blue.Player, 999);
            f.Grounds.Healed(0, mate.Player, 999);

            Assert.AreEqual(120, f.Match.Scores[red.Player.Id].Damage);
            Assert.AreEqual(100, f.Match.Scores[red.Player.Id].Healing);
        }

        [TestMethod]
        public void DamageAndHealingAreSentOnTheClockWithNoKillToCarryThem()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var watcher = f.Player();

            f.Begin();

            f.Grounds.Damaged(red.Player, blue.Player, 120);
            f.Grounds.Healed(blue.Player.EntityId, blue.Player, 40);

            f.Tick(Battlegrounds.ScoreRefreshMs - 1);
            Assert.AreEqual(0, Rows(watcher).Count, "not a row a hit");

            f.Tick(1);

            var rows = Rows(watcher);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(120, rows.Single(r => r.EntityId == red.Player.EntityId).Damage);
            Assert.AreEqual(40, rows.Single(r => r.EntityId == blue.Player.EntityId).Healing);

            // Nothing has changed since: nothing is sent.
            f.Tick(Battlegrounds.ScoreRefreshMs);
            Assert.AreEqual(0, Rows(watcher).Count);

            // Only the rows that have changed, and not one a kill has sent already.
            f.Grounds.Damaged(red.Player, blue.Player, 30);
            f.Tick(Battlegrounds.ScoreRefreshMs);
            Assert.AreEqual(150, Rows(watcher).Single().Damage);

            red.Player.Level = 50;
            blue.Player.Level = 50;
            f.Grounds.Damaged(red.Player, blue.Player, 50);
            f.Grounds.Kill(red, blue);
            Assert.AreEqual(200, Rows(watcher).Single(r => r.EntityId == red.Player.EntityId).Damage);

            f.Tick(Battlegrounds.ScoreRefreshMs);
            Assert.AreEqual(0, Rows(watcher).Count);
        }

        [TestMethod]
        public void TheTeamsAreListedOnTheScoreboardBeforeAMatch()
        {
            using var f = new Fixture();
            var watcher = f.Player();
            var red = f.Join(Battlegrounds.Red);

            var packets = Packets(watcher);
            var row = packets.OfType<ScoreBoardIndividualUpdatePacket>().Single();
            Assert.AreEqual(red.Player.EntityId, row.EntityId);
            Assert.AreEqual(Battlegrounds.Red, row.TeamId);
            Assert.IsTrue(row.Active);
            Assert.AreEqual(0, row.Kills + row.Deaths + row.Damage + row.Healing + row.Captures + row.Prestige);
            Assert.IsFalse(packets.OfType<ScoreBoardActivePacket>().Any(), "nothing is being played");

            var blue = f.Join(Battlegrounds.Blue);
            Assert.AreEqual(blue.Player.EntityId, Rows(watcher).Single().EntityId);
            Assert.AreEqual(blue.Player.EntityId, Rows(red).Single().EntityId);

            // Off their team, off the list.
            f.Grounds.PlayerLeft(red);
            row = Rows(watcher).Single();
            Assert.AreEqual(red.Player.EntityId, row.EntityId);
            Assert.IsFalse(row.Active);

            // Whoever arrives is sent the list as it stands.
            var arrival = f.Player();
            f.Grounds.PlayerEntered(arrival);
            packets = Packets(arrival);
            Assert.IsFalse(packets.OfType<ScoreBoardActivePacket>().Any());
            CollectionAssert.AreEquivalent(
                new[] { (red.Player.EntityId, false), (blue.Player.EntityId, true) },
                packets.OfType<ScoreBoardIndividualUpdatePacket>().Select(r => (r.EntityId, r.Active)).ToArray());

            Assert.IsTrue(f.Grounds.Join(red, Battlegrounds.Red, force: true));
            Assert.IsTrue(Rows(watcher).Single().Active);

            // The match begins on a board that is cleared: its own rows follow.
            f.Grounds.Start(f.Match, forced: false);

            packets = Packets(watcher).Where(p => p is ScoreBoardActivePacket || p is ScoreBoardIndividualUpdatePacket).ToList();
            Assert.AreEqual(3, packets.Count);
            Assert.IsTrue(((ScoreBoardActivePacket)packets[0]).Active);
            Assert.AreEqual(2, f.Match.Scores.Count);
        }

        [TestMethod]
        public void AMatchsResultStaysOnTheScoreboardAndThenTheNextTeamsAreListed()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var watcher = f.Player();

            red.Player.Level = 50;
            blue.Player.Level = 50;

            f.Begin();
            f.Grounds.Kill(red, blue);
            f.Grounds.End(f.Match, Battlegrounds.Red);
            Drain(watcher);

            // The teams change under the result, and it stays as it was: the teams broke up as it
            // ended, and the winner and a newcomer choose theirs again.
            Assert.AreEqual(0, f.Match.Members.Count);
            Assert.IsTrue(f.Grounds.Join(red, Battlegrounds.Red, force: true));
            var late = f.Join(Battlegrounds.Blue);
            f.Grounds.PlayerLeft(blue);
            f.Tick(1000);

            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);
            Assert.AreEqual(0, Rows(watcher).Count);

            // Whoever arrives now is sent it.
            var arrival = f.Player();
            f.Grounds.PlayerEntered(arrival);

            var packets = Packets(arrival);
            var rows = packets.OfType<ScoreBoardIndividualUpdatePacket>().ToList();
            Assert.IsFalse(packets.OfType<ScoreBoardActivePacket>().Any());
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(1, rows.Single(r => r.EntityId == red.Player.EntityId).Kills);
            Assert.AreEqual(1, rows.Single(r => r.EntityId == blue.Player.EntityId).Deaths);

            f.Tick(Battlegrounds.ResultMs - 1001);
            Assert.AreEqual(0, Rows(watcher).Count);

            // Its time is up: every row emptied, whoever has left hidden, the teams as they are now.
            f.Tick(1);

            rows = Rows(watcher);
            Assert.AreEqual(3, rows.Count);
            Assert.IsTrue(rows.All(r => r.Kills + r.Deaths + r.Damage + r.Healing + r.Captures + r.Prestige == 0));
            CollectionAssert.AreEquivalent(
                new[] { (red.Player.EntityId, true), (blue.Player.EntityId, false), (late.Player.EntityId, true) },
                rows.Select(r => (r.EntityId, r.Active)).ToArray());
            Assert.AreEqual(Battlegrounds.Blue, rows.Single(r => r.EntityId == late.Player.EntityId).TeamId);

            // And a player who joins is listed again.
            var another = f.Join(Battlegrounds.Red);
            Assert.AreEqual(another.Player.EntityId, Rows(watcher).Single().EntityId);

            f.Tick(60000);
            Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase);
            Assert.AreEqual(3, f.Match.Scores.Count, "the match's own rows: nobody who is not in it");
        }

        [TestMethod]
        public void AMatchThatBeginsBeforeTheResultsTimeIsUpTakesItsPlace()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            f.Begin();
            f.Grounds.End(f.Match, Battlegrounds.Red);
            f.Grounds.Start(f.Match, forced: true);
            Drain(red);

            // Nothing of the last match's is left to give way to anything.
            f.Tick(Battlegrounds.ResultMs);
            Assert.AreEqual(0, Rows(red).Count);
            Assert.IsTrue(f.Match.Scores.Values.All(s => s.Active));
            Assert.IsNotNull(blue);
        }

        [TestMethod]
        public void APlayerBackFromALogoutHasOneRowOnTheScoreboard()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var mate = f.Join(Battlegrounds.Red);

            red.Player.Level = 50;
            blue.Player.Level = 50;

            f.Begin();
            f.Grounds.Kill(red, blue);

            var before = red.Player.EntityId;

            f.Grounds.PlayerLeft(red);
            f.World.Map.ClientList.Remove(red);

            // The same character, another entity.
            var back = f.Player();
            back.Player.Id = red.Player.Id;
            Assert.AreNotEqual(before, back.Player.EntityId);

            Drain(blue);
            Assert.IsTrue(f.Grounds.Join(back, Battlegrounds.Red, force: true));

            // The row the clients have under the old id first: no name, not shown, nothing on
            // it. Then theirs, with what they had scored.
            var rows = Rows(blue);
            Assert.AreEqual(2, rows.Count);

            Assert.AreEqual(before, rows[0].EntityId);
            Assert.AreEqual("", rows[0].Name);
            Assert.IsFalse(rows[0].Active);
            Assert.AreEqual(Battlegrounds.Red, rows[0].TeamId, "a team the client has a kills counter for");
            Assert.AreEqual(0, rows[0].Kills + rows[0].Deaths + rows[0].Damage + rows[0].Healing + rows[0].Captures + rows[0].Prestige);

            Assert.AreEqual(back.Player.EntityId, rows[1].EntityId);
            Assert.AreEqual("Fixture", rows[1].Name);
            Assert.IsTrue(rows[1].Active);
            Assert.AreEqual(1, rows[1].Kills);

            Assert.AreEqual(3, f.Match.Scores.Count);
            Assert.AreEqual(1, f.Match.Kills(Battlegrounds.Red));

            // Whoever arrives later is sent one row for them.
            var arrival = f.Player();
            f.Grounds.PlayerEntered(arrival);

            rows = Rows(arrival);
            Assert.AreEqual(3, rows.Count);
            Assert.IsFalse(rows.Any(r => r.EntityId == before));

            // The same entity coming back - the way out of the base and in again - has nothing to take off.
            f.Grounds.PlayerLeft(mate);
            Drain(blue);
            Assert.IsTrue(f.Grounds.Join(mate, Battlegrounds.Red, force: true));
            Assert.AreEqual(mate.Player.EntityId, Rows(blue).Single().EntityId);
        }

        [TestMethod]
        public void TheDeadGoBackToTheirTeamsHospitalsAtNoCost()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var stray = f.Player();

            CollectionAssert.AreEqual(new[] { RedHospital }, f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToArray());
            CollectionAssert.AreEqual(new[] { BlueHospital }, Hospitals.AvailableTo(blue.Player, MapId).Select(h => h.TeleporterId).ToArray());
            Assert.IsNull(f.Grounds.HospitalsFor(stray.Player), "anybody else has the map's");

            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Red);
            f.Grounds.SetOwner(f.Match, f.Point(Echo), Battlegrounds.Blue);

            CollectionAssert.AreEquivalent(new[] { RedHospital, WhiskeyHospital }, f.Grounds.HospitalsFor(red.Player).Select(h => h.TeleporterId).ToArray());
            CollectionAssert.AreEquivalent(new[] { BlueHospital, EchoHospital }, f.Grounds.HospitalsFor(blue.Player).Select(h => h.TeleporterId).ToArray());

            Assert.IsTrue(f.Grounds.NoDeathPenalty(red.Player));
            Assert.IsFalse(f.Grounds.NoDeathPenalty(stray.Player));

            Assert.IsTrue(f.Grounds.OwnsTeleporter(MapId, RedHospital));
            Assert.IsTrue(f.Grounds.OwnsTeleporter(MapId, WhiskeyHospital));
            Assert.IsFalse(f.Grounds.OwnsTeleporter(MapId, 77));
            Assert.IsFalse(f.Grounds.OwnsTeleporter(999, RedHospital));
        }

        // The client's own check (temporarywormhole.py CheckAction) refuses the ability to a
        // player with no team on a map that has teams. The server refuses it to everyone there.
        [TestMethod]
        public void APersonalWaypointIsNotPutDownOnABattleground()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var watcher = f.Player();

            Assert.AreEqual(PlayerMessage.PmCannotPerformActionNow, PersonalWaypoints.Refusal(watcher.Player));
            Assert.AreEqual(PlayerMessage.PmCannotPerformActionNow, PersonalWaypoints.Refusal(red.Player));

            // Off it, no rule.
            watcher.Player.MapChannel = new MapChannel { MapInfo = new MapInfo(999, "elsewhere", 1, 0), ClientList = new List<Client>() };
            Assert.IsNull(PersonalWaypoints.Refusal(watcher.Player));
        }

        [TestMethod]
        public void NoSquadHoldsBothTeams()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var mate = f.Join(Battlegrounds.Red);
            var stray = f.Player();

            Assert.IsTrue(f.Grounds.OnDifferentTeams(new[] { red }, new[] { blue }));
            Assert.IsTrue(f.Grounds.OnDifferentTeams(new[] { red, stray }, new[] { stray, blue }));
            Assert.IsFalse(f.Grounds.OnDifferentTeams(new[] { red }, new[] { mate }));
            Assert.IsFalse(f.Grounds.OnDifferentTeams(new[] { red }, new[] { stray }));
            Assert.IsFalse(f.Grounds.OnDifferentTeams(new[] { stray }, null));
        }

        #endregion

        #region What the clients are told

        [TestMethod]
        public void AServerSetToSendsTheWholeBoardAsOneMessage()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var watcher = f.Player();

            red.Player.Level = 50;
            blue.Player.Level = 50;

            // As it ships: a retail client has nothing that receives one, and is never sent one.
            Assert.IsFalse(new Rasa.Config.BattlegroundConfig().ScoreBoardFullUpdate);

            f.Grounds.PlayerEntered(watcher);
            Assert.IsFalse(Packets(watcher).OfType<ScoreBoardFullUpdatePacket>().Any());

            f.Grounds.Config.ScoreBoardFullUpdate = true;

            // To an arrival: the board as it stands, in one.
            f.Grounds.PlayerEntered(watcher);

            var packets = Packets(watcher);
            var board = packets.OfType<ScoreBoardFullUpdatePacket>().Single();

            Assert.IsFalse(packets.OfType<ScoreBoardIndividualUpdatePacket>().Any());
            CollectionAssert.AreEquivalent(new[] { red.Player.EntityId, blue.Player.EntityId }, board.Rows.Select(r => r.EntityId).ToArray());
            Assert.AreEqual(Battlegrounds.Red, board.Rows.Single(r => r.EntityId == red.Player.EntityId).TeamId);
            Assert.IsTrue(board.Rows.All(r => r.Active && r.Name == "Fixture"));

            // At the start of a match: to everyone here, after the scoreboard is made active.
            Drain(red);
            f.Grounds.Start(f.Match, forced: false);

            foreach (var client in new[] { red, blue, watcher })
            {
                packets = Packets(client).Where(p => p is ScoreBoardActivePacket || p is ScoreBoardFullUpdatePacket || p is ScoreBoardIndividualUpdatePacket).ToList();

                Assert.AreEqual(2, packets.Count);
                Assert.IsTrue(((ScoreBoardActivePacket)packets[0]).Active);
                Assert.AreEqual(2, ((ScoreBoardFullUpdatePacket)packets[1]).Rows.Count);
            }

            // What changes one row is still that row, or its two numbers.
            f.Grounds.Kill(red, blue);

            packets = Packets(watcher);
            Assert.IsFalse(packets.OfType<ScoreBoardFullUpdatePacket>().Any());
            Assert.AreEqual(red.Player.EntityId, packets.OfType<ScoreBoardIndividualUpdatePacket>().Single().EntityId);
            Assert.AreEqual(blue.Player.EntityId, packets.OfType<ScoreBoardTrackerUpdatePacket>().Single().EntityId);

            // And when the next match's teams are listed: every row emptied, in one. The teams broke
            // up as it ended; the winner chooses theirs again.
            f.Grounds.End(f.Match, Battlegrounds.Red);
            Assert.IsTrue(f.Grounds.Join(red, Battlegrounds.Red, force: true));
            Drain(watcher);
            f.Grounds.PlayerLeft(blue);
            Drain(watcher);
            f.Tick(Battlegrounds.ResultMs);

            packets = Packets(watcher);
            board = packets.OfType<ScoreBoardFullUpdatePacket>().Single();

            Assert.IsFalse(packets.OfType<ScoreBoardIndividualUpdatePacket>().Any());
            CollectionAssert.AreEquivalent(
                new[] { (red.Player.EntityId, true), (blue.Player.EntityId, false) },
                board.Rows.Select(r => (r.EntityId, r.Active)).ToArray());
            Assert.IsTrue(board.Rows.All(r => r.Kills + r.Deaths + r.Prestige == 0));
        }

        [TestMethod]
        public void APlayerArrivingIsShownTheMatchAsItStands()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var arrival = f.Player();

            f.Grounds.PlayerEntered(arrival);

            var packets = Packets(arrival);
            Assert.AreEqual(2, packets.OfType<SetNumberOfTeamsPacket>().Single().Teams);
            Assert.AreEqual(0, packets.OfType<ScoreBoardGameScorePacket>().Single().RemainingSeconds, "waiting");
            Assert.AreEqual(3, packets.OfType<ScoreBoardGameScorePacket>().Single().ControlPoints.Count);
            Assert.IsFalse(packets.OfType<ScoreBoardActivePacket>().Any());
            Assert.AreEqual(2, packets.OfType<ScoreBoardIndividualUpdatePacket>().Count(), "the teams as they stand");

            f.Begin();
            f.Grounds.SetOwner(f.Match, f.Point(Charlie), Battlegrounds.Blue);
            f.Now += 30000;
            Drain(arrival);

            f.Grounds.PlayerEntered(arrival);

            packets = Packets(arrival);
            Assert.IsTrue(packets.OfType<ScoreBoardActivePacket>().Single().Active);
            Assert.AreEqual(2, packets.OfType<ScoreBoardIndividualUpdatePacket>().Count());
            Assert.AreEqual(20 * 60 - 30, packets.OfType<ScoreBoardGameScorePacket>().Single().RemainingSeconds);
            Assert.AreEqual(Battlegrounds.Blue, packets.OfType<ScoreBoardGameScorePacket>().Single().ControlPoints[10]);

            var row = packets.OfType<ScoreBoardIndividualUpdatePacket>().Single(r => r.EntityId == red.Player.EntityId);
            Assert.AreEqual("Fixture", row.Name);
            Assert.AreEqual(Battlegrounds.Red, row.TeamId);
            Assert.IsTrue(row.Active);

            // A map with no match says nothing.
            var elsewhere = f.Player();
            elsewhere.Player.MapChannel = new MapChannel { MapInfo = new MapInfo(999, "elsewhere", 1, 0), ClientList = new List<Client>() };
            Drain(elsewhere);
            f.Grounds.PlayerEntered(elsewhere);
            f.Grounds.PlayerLeft(elsewhere);
            Assert.AreEqual(0, Packets(elsewhere).Count);
            Assert.IsNotNull(blue);
        }

        [TestMethod]
        public void ThePacketsAreWhatTheClientReads()
        {
            Read(new JoinedTeamPacket(2, new List<ulong> { 11, 12 }), r =>
            {
                Assert.AreEqual(2, r.ReadTuple());
                Assert.AreEqual(2, r.ReadInt());
                Assert.AreEqual(2, r.ReadList());
                Assert.AreEqual(11UL, r.ReadULong());
                Assert.AreEqual(12UL, r.ReadULong());
            });

            Read(new LeftTeamPacket(), r => Assert.AreEqual(0, r.ReadTuple()));
            Read(new AddTeamMemberPacket(31), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.AreEqual(31UL, r.ReadULong()); });
            Read(new RemoveTeamMemberPacket(32), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.AreEqual(32UL, r.ReadULong()); });
            Read(new SetNumberOfTeamsPacket(2), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.AreEqual(2, r.ReadInt()); });
            Read(new ScoreBoardActivePacket(true), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.IsTrue(r.ReadBool()); });
            Read(new SetOwnerIdPacket(-1), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.AreEqual(-1, r.ReadInt()); });
            Read(new WonBattlegroundPacket(), r => Assert.AreEqual(0, r.ReadTuple()));
            Read(new LostBattlegroundPacket(), r => Assert.AreEqual(0, r.ReadTuple()));

            Read(new ScoreBoardGameScorePacket(90, new Dictionary<uint, uint> { [12] = 1, [10] = 0 }), r =>
            {
                Assert.AreEqual(2, r.ReadTuple());
                Assert.AreEqual(90, r.ReadInt());
                Assert.AreEqual(2, r.ReadDictionary());
                Assert.AreEqual(12, r.ReadInt());
                Assert.AreEqual(1, r.ReadInt());
                Assert.AreEqual(10, r.ReadInt());
                r.ReadNoneStruct();
            });

            Read(new ScoreBoardIndividualUpdatePacket(77) { Name = "Ward", ClassId = 4, TeamId = 1, Active = true, Kills = 3, Deaths = 2, Damage = 900, Healing = 40, Captures = 1, Prestige = 80 }, r =>
            {
                Assert.AreEqual(2, r.ReadTuple());
                Assert.AreEqual(77UL, r.ReadULong());
                Assert.AreEqual(10, r.ReadList(), "a list: the client's tracker writes into it");
                Assert.AreEqual("Ward", r.ReadUnicodeString());
                Assert.AreEqual(4, r.ReadInt());
                Assert.AreEqual(1, r.ReadInt());
                Assert.IsTrue(r.ReadBool());
                CollectionAssert.AreEqual(new[] { 3, 2, 900, 40, 1, 80 }, Enumerable.Range(0, 6).Select(_ => r.ReadInt()).ToArray());
            });

            // The tracker's update: the entity, and (kills, deaths) as the client unpacks them.
            Read(new ScoreBoardTrackerUpdatePacket(77, 4, 2), r =>
            {
                Assert.AreEqual(2, r.ReadTuple());
                Assert.AreEqual(77UL, r.ReadULong());
                Assert.AreEqual(2, r.ReadTuple());
                Assert.AreEqual(4, r.ReadInt());
                Assert.AreEqual(2, r.ReadInt());
            });

            // The whole board: {entityId: row}, each row the list a single row is; one a player, the last said of them.
            var board = new ScoreBoardFullUpdatePacket(new[]
            {
                new ScoreBoardIndividualUpdatePacket(77) { Name = "Ward", ClassId = 4, TeamId = 1, Active = true, Kills = 1 },
                new ScoreBoardIndividualUpdatePacket(78) { Name = "Holt", ClassId = 2, TeamId = 2, Active = false, Deaths = 5, Prestige = 60 },
                null,
                new ScoreBoardIndividualUpdatePacket(77) { Name = "Ward", ClassId = 4, TeamId = 1, Active = true, Kills = 3, Deaths = 2, Damage = 900, Healing = 40, Captures = 1, Prestige = 80 }
            });

            Assert.AreEqual(2, board.Rows.Count);

            Read(board, r =>
            {
                Assert.AreEqual(1, r.ReadTuple());
                Assert.AreEqual(2, r.ReadDictionary());

                Assert.AreEqual(77UL, r.ReadULong());
                Assert.AreEqual(10, r.ReadList());
                Assert.AreEqual("Ward", r.ReadUnicodeString());
                Assert.AreEqual(4, r.ReadInt());
                Assert.AreEqual(1, r.ReadInt());
                Assert.IsTrue(r.ReadBool());
                CollectionAssert.AreEqual(new[] { 3, 2, 900, 40, 1, 80 }, Enumerable.Range(0, 6).Select(_ => r.ReadInt()).ToArray());

                Assert.AreEqual(78UL, r.ReadULong());
                Assert.AreEqual(10, r.ReadList());
                Assert.AreEqual("Holt", r.ReadUnicodeString());
                Assert.AreEqual(2, r.ReadInt());
                Assert.AreEqual(2, r.ReadInt());
                Assert.IsFalse(r.ReadBool());
                CollectionAssert.AreEqual(new[] { 0, 5, 0, 0, 0, 60 }, Enumerable.Range(0, 6).Select(_ => r.ReadInt()).ToArray());
            });

            Read(new ScoreBoardFullUpdatePacket(null), r => { Assert.AreEqual(1, r.ReadTuple()); Assert.AreEqual(0, r.ReadDictionary()); });

            Assert.AreEqual(GameOpcode.JoinedTeam, new JoinedTeamPacket(1, null).Opcode);
            Assert.AreEqual(GameOpcode.ScoreBoardGameScore, new ScoreBoardGameScorePacket(0, null).Opcode);
            Assert.AreEqual(GameOpcode.ScoreBoardTrackerUpdate, new ScoreBoardTrackerUpdatePacket(1, 0, 0).Opcode);
            Assert.AreEqual(GameOpcode.ScoreBoardFullUpdate, new ScoreBoardFullUpdatePacket(null).Opcode);
            Assert.AreEqual(876, (int)GameOpcode.ScoreBoardTrackerUpdate);
            Assert.AreEqual(874, (int)GameOpcode.ScoreBoardFullUpdate);
            Assert.AreEqual(GameOpcode.SetOwnerId, new SetOwnerIdPacket(1).Opcode);
        }

        [TestMethod]
        public void ATeamsControlPointMarkerIsTeamOwned()
        {
            byte[] Bytes(MapMarkerState state)
            {
                using var stream = new MemoryStream();
                using (var binary = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
                using (var writer = new PythonWriter(binary))
                    state.Write(writer);

                return stream.ToArray();
            }

            using (var reader = new PythonReader(new BinaryReader(new MemoryStream(Bytes(MapMarkerState.TeamControlPoint(Battlegrounds.Blue))))))
            {
                Assert.AreEqual(2, reader.ReadTuple());
                Assert.AreEqual(3, reader.ReadInt(), "TEAM_OWNED");
                Assert.AreEqual(2, reader.ReadInt());
            }

            using (var reader = new PythonReader(new BinaryReader(new MemoryStream(Bytes(MapMarkerState.TeamControlPoint(0))))))
            {
                Assert.AreEqual(2, reader.ReadTuple());
                Assert.AreEqual(3, reader.ReadInt());
                reader.ReadNoneStruct();
            }

            using (var reader = new PythonReader(new BinaryReader(new MemoryStream(Bytes(MapMarkerState.ControlPoint(true))))))
            {
                Assert.AreEqual(2, reader.ReadTuple());
                Assert.AreEqual(6, reader.ReadInt(), "FACTION_OWNED, as before");
                Assert.IsTrue(reader.ReadBool());
            }
        }

        [TestMethod]
        public void TeamMatesAcrossTheFieldStayOnEachOthersClients()
        {
            // The map and the radar draw a team member from their entity (FarAllies).
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var mate = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            // In their bases as the cells have it too.
            foreach (var client in new[] { red, mate, blue })
            {
                CellManager.Instance.UpdateVisibility(client);
                Drain(client);
            }

            // Out of the base and far down the field: the cells part them, and they keep each other.
            mate.Player.Position = RedBase + new Vector3(0, 0, 600);
            CellManager.Instance.UpdateVisibility(mate);

            Assert.IsFalse(Packets(red).OfType<DestroyPhysicalEntityPacket>().Any());
            Assert.IsFalse(Packets(mate).OfType<DestroyPhysicalEntityPacket>().Any());
            Assert.IsTrue(FarAllies.Holds(red, mate));
            Assert.IsTrue(FarAllies.Holds(mate, red));

            // The other team is nobody's to be given.
            FarAllies.Sync(blue);
            FarAllies.Sync(red);
            Assert.IsFalse(FarAllies.Holds(blue, red));
            Assert.IsFalse(FarAllies.Holds(red, blue));
            Assert.IsFalse(Packets(blue).OfType<CreatePhysicalEntityPacket>().Any());

            // Off the team, and put back in the staging area: a team mate no longer.
            Drain(red);
            Assert.IsTrue(f.Grounds.LeaveTeam(mate));
            FarAllies.Sync(red);
            FarAllies.Sync(mate);

            Assert.AreEqual(mate.Player.EntityId, Packets(red).OfType<DestroyPhysicalEntityPacket>().Single().EntityId);
            Assert.IsFalse(FarAllies.Holds(red, mate));
            Assert.IsFalse(FarAllies.Holds(mate, red));
        }

        [TestMethod]
        public void TheControlPointStatusAskedForIsTheMatchsPointsWithTheirHoldersAndItsPhase()
        {
            using var f = new Fixture();
            var red = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);

            // The request is one the server has a packet and a handler for: unhandled, it closed the connection.
            Assert.AreEqual(typeof(RequestControlPointStatusPacket), Client.GetPacketType(GameOpcode.RequestControlPointStatus));

            List<ControlPointStatus> Ask(Client client)
            {
                Drain(client);
                f.Grounds.RequestControlPointStatus(client);

                var message = WorldTestContext.Drain(client).Select(packet => packet.Message).OfType<CallMethodMessage>().Single();

                Assert.AreEqual((ulong)SysEntity.ClientControlPointManagerId, message.EntityId, "on the client's control point manager");

                return ((ControlPointStatusPacket)message.Packet).StatusList;
            }

            // Waiting, nobody holding anything: the three points by the client's ids.
            var waiting = Ask(red);

            CollectionAssert.AreEqual(new uint[] { 10, 11, 12 }, waiting.Select(s => s.ControlPointId).ToArray());
            Assert.IsTrue(waiting.All(s => s.OwnerId == null && s.StateId == ControlPointStatus.StateNew && s.EndTime == 0));

            f.Tick(1000);
            Assert.AreEqual(Battlegrounds.Phase.Preparing, f.Match.Phase);
            Assert.IsTrue(Ask(red).All(s => s.StateId == ControlPointStatus.StatePreWar));

            f.Begin();
            f.Grounds.SetOwner(f.Match, f.Point(Whiskey), Battlegrounds.Blue);
            f.Grounds.SetOwner(f.Match, f.Point(Echo), Battlegrounds.Red);

            var running = Ask(blue).ToDictionary(s => s.ControlPointId);

            Assert.IsTrue(running.Values.All(s => s.StateId == ControlPointStatus.StateWar));
            Assert.AreEqual((ulong)Battlegrounds.Blue, running[12].OwnerId, "Whiskey");
            Assert.IsNull(running[10].OwnerId, "Charlie");
            Assert.AreEqual((ulong)Battlegrounds.Red, running[11].OwnerId, "Echo");

            // A player with no team on the map is told the same; one on no battleground, nothing.
            Assert.AreEqual(3, Ask(f.Player()).Count);

            using var elsewhere = new WorldTestContext();
            Assert.AreEqual(0, Ask(elsewhere.CreateClient()).Count);
        }

        [TestMethod]
        public void TheControlPointStatusListIsWrittenAsTheClientUnpacksIt()
        {
            // Recv_ControlPointStatus(statusList); each entry (controlPointId, ownerId, stateId,
            // endTime), which the client checks by type: int, long or None, int, int.
            var packet = new ControlPointStatusPacket(new List<ControlPointStatus>
            {
                new ControlPointStatus(12, Battlegrounds.Blue, ControlPointStatus.StateWar, 0),
                new ControlPointStatus(10, null, ControlPointStatus.StateWar, 0)
            });

            Assert.AreEqual(814, (int)packet.Opcode);

            Read(packet, reader =>
            {
                Assert.AreEqual(1, reader.ReadTuple());
                Assert.AreEqual(2, reader.ReadList());

                Assert.AreEqual(4, reader.ReadTuple());
                Assert.AreEqual(12, reader.ReadInt());
                Assert.AreEqual(PythonType.Long, reader.PeekType(), "a long, not an int");
                Assert.AreEqual(2UL, reader.ReadULong());
                Assert.AreEqual(2, reader.ReadInt());
                Assert.AreEqual(PythonType.Int, reader.PeekType());
                Assert.AreEqual(0, reader.ReadInt());

                var second = new ControlPointStatus();
                second.Read(reader);

                Assert.AreEqual(10u, second.ControlPointId);
                Assert.IsNull(second.OwnerId, "None for nobody");
                Assert.AreEqual(ControlPointStatus.StateWar, second.StateId);
                Assert.AreEqual(0u, second.EndTime);
            });

            // Nothing to tell: an empty list, which the client walks and posts its event for.
            Read(new ControlPointStatusPacket(null), reader =>
            {
                Assert.AreEqual(1, reader.ReadTuple());
                Assert.AreEqual(0, reader.ReadList());
            });
        }

        #endregion

        #region The record

        [TestMethod]
        public void AMatchThatEndsIsPutOnRecord()
        {
            using var f = new Fixture();
            var noon = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);
            var utc = noon;
            var store = new MemoryPvpStore();
            var wagered = new Dictionary<uint, uint>();
            var records = new PvpRecords
            {
                UtcNow = () => utc,
                WageredItems = ids => ids.Where(wagered.ContainsKey).Select(id => new PvpMatchWagerEntry { CharacterId = id, ItemId = wagered[id], StackSize = 1 }).ToList()
            };

            records.Load(store);
            f.Grounds.Records = records;

            var red = f.Join(Battlegrounds.Red);
            var mate = f.Join(Battlegrounds.Red);
            var blue = f.Join(Battlegrounds.Blue);
            var deserter = f.Join(Battlegrounds.Blue);

            // One on each team has an item wagered.
            wagered[mate.Player.Id] = 901;
            wagered[blue.Player.Id] = 902;

            red.Player.ClanId = 31;
            f.Garrison[Whiskey] = ControlPoints.Garrison.Down;
            f.Begin();
            f.Tick(1000);

            var wargameId = f.Match.WargameId;

            f.Grounds.Kill(red, blue);
            f.Grounds.Kill(red, blue);
            f.Grounds.Kill(blue, mate);
            Assert.IsTrue(f.Grounds.Captured(red, f.Point(Whiskey)));
            f.Grounds.SetOwner(f.Match, f.Point(Echo), Battlegrounds.Blue);
            f.Grounds.PlayerLeft(deserter);

            Assert.AreEqual(0, store.Matches.Count, "nothing is written until it is over");

            utc = noon.AddMinutes(12);
            f.Grounds.End(f.Match, Battlegrounds.Red, "points");

            var match = store.Matches.Single();

            Assert.AreEqual((byte)PvpMatchKind.Battleground, match.Kind);
            Assert.AreEqual(wargameId, match.WargameId);
            Assert.AreEqual(MapId, match.MapContextId);
            Assert.AreEqual(f.World.Map.InstanceId, match.InstanceId);
            Assert.AreEqual(noon, match.StartedAt);
            Assert.AreEqual(noon.AddMinutes(12), match.EndedAt);
            Assert.AreEqual((byte)PvpMatchOutcome.Won, match.Outcome);
            Assert.AreEqual((byte)1, match.WinnerSide, "Red Team is side 1");
            Assert.AreEqual("points", match.Reason);
            Assert.AreEqual("Red Team", match.Side1Name);
            Assert.AreEqual("Blue Team", match.Side2Name);
            Assert.AreEqual((1, 1), (match.Side1Score, match.Side2Score), "the points each held when it ended, not after the field was reset");
            Assert.AreEqual((2, 1), (match.Side1Kills, match.Side2Kills));

            Assert.AreEqual(4, store.Rows[match.Id].Count);

            var scorer = store.Row(match.Id, red.Player.Id);

            Assert.AreEqual((byte)1, scorer.Side);
            Assert.AreEqual(red.Player.Name, scorer.Name);
            Assert.AreEqual("Fixture", scorer.FamilyName);
            Assert.AreEqual(31u, scorer.ClanId);
            Assert.AreEqual((2, 0), (scorer.Kills, scorer.Deaths));
            Assert.AreEqual(1, scorer.Captures);
            Assert.IsTrue(scorer.Prestige >= 50, "the capture's at least");
            Assert.AreEqual(f.Prestige[red], scorer.Prestige, "what the match gave them: its kills and its capture, and nothing for a win before the minimum time");
            Assert.IsTrue(scorer.PresentAtEnd);

            Assert.AreEqual((0, 1), (store.Row(match.Id, mate.Player.Id).Kills, store.Row(match.Id, mate.Player.Id).Deaths));

            var loser = store.Row(match.Id, blue.Player.Id);

            Assert.AreEqual((byte)2, loser.Side);
            Assert.AreEqual((1, 2), (loser.Kills, loser.Deaths));

            var gone = store.Row(match.Id, deserter.Player.Id);

            Assert.AreEqual((byte)2, gone.Side);
            Assert.IsFalse(gone.PresentAtEnd, "a deserter is on the record, as one who left");

            // What was wagered: on record for both teams, and kept - a match takes nobody's item.
            Assert.AreEqual(2, store.Wagers[match.Id].Count);
            Assert.AreEqual((901u, (byte)1), (store.Wager(match.Id, mate.Player.Id).ItemId, store.Wager(match.Id, mate.Player.Id).Side));
            Assert.AreEqual((902u, (byte)2), (store.Wager(match.Id, blue.Player.Id).ItemId, store.Wager(match.Id, blue.Player.Id).Side));
            Assert.IsTrue(store.Wagers[match.Id].Values.All(w => w.Result == (byte)PvpWagerResult.Kept));

            // The next match on the same field is another record; with nobody ahead it is nobody's.
            // The teams broke up as the first ended: three choose theirs again.
            Assert.IsTrue(f.Grounds.Join(red, Battlegrounds.Red, force: true));
            Assert.IsTrue(f.Grounds.Join(mate, Battlegrounds.Red, force: true));
            Assert.IsTrue(f.Grounds.Join(blue, Battlegrounds.Blue, force: true));
            f.Begin();
            utc = noon.AddMinutes(40);
            f.Grounds.End(f.Match, 0, "time");

            Assert.AreEqual(2, store.Matches.Count);
            Assert.AreNotEqual(match.Id, store.Matches[1].Id);
            Assert.AreEqual((byte)PvpMatchOutcome.Tied, store.Matches[1].Outcome);
            Assert.AreEqual((byte)0, store.Matches[1].WinnerSide);
            Assert.AreEqual("time", store.Matches[1].Reason);
            Assert.AreEqual(noon.AddMinutes(12), store.Matches[1].StartedAt);
            Assert.AreEqual((0, 0), (store.Matches[1].Side1Score, store.Matches[1].Side2Score));
            Assert.AreEqual(3, store.Rows[store.Matches[1].Id].Count, "those on a team in it");

            // A match with nobody in it - a game master's, on an empty field - leaves no record.
            using var empty = new Fixture();

            empty.Grounds.Records = records;
            empty.Grounds.Start(empty.Match, forced: true);
            empty.Grounds.End(empty.Match, 0, "gm");

            Assert.AreEqual(2, store.Matches.Count);
        }

        #endregion

        #region Copies, commands and data

        [TestMethod]
        public void EveryChannelOfTheMapHasItsOwnMatch()
        {
            using var f = new Fixture();
            var copy = new MapChannel { MapInfo = f.World.Map.MapInfo, InstanceId = 5, ClientList = new List<Client>(), IsSharedInstance = true };
            var other = f.Grounds.MatchOf(copy);

            Assert.AreNotSame(f.Match, other);
            Assert.AreSame(other, f.Grounds.MatchOf(copy));
            Assert.AreEqual(3, other.Points.Count);
            Assert.AreNotSame(f.Point(Whiskey).Object, other.Points[0].Object, "its own objects");
            Assert.AreSame(copy, other.Points[0].Object.RuntimeMapChannel);
            Assert.AreSame(other.Points[0].Object, copy.ControlPoints[Whiskey]);

            f.Join(Battlegrounds.Red);
            Assert.AreEqual(0, other.Count(Battlegrounds.Red));

            f.Grounds.SetOwner(other, other.Points[0], Battlegrounds.Blue);
            Assert.AreEqual(0u, f.Point(Whiskey).Owner);

            Assert.IsNull(f.Grounds.MatchOf(new MapChannel { MapInfo = new MapInfo(999, "elsewhere", 1, 0), ClientList = new List<Client>() }));

            f.Grounds.Forget(copy);
            Assert.AreEqual(1, f.Grounds.Matches.Count);
        }

        [TestMethod]
        public void TheBattlegroundCommandRunsAMatchForOne()
        {
            using var f = new Fixture();
            var master = f.Player();

            typeof(Client).GetProperty(nameof(Client.AccountEntry)).SetValue(master, new GameAccountEntry { Level = (byte)GmLevel.Admin });

            var commands = new ChatCommandsManager(null);
            commands.RegisterChatCommands();

            List<string> Say(string command)
            {
                Drain(master);
                commands.ProcessCommand(master, command);
                return Packets(master).OfType<SystemMessagePacket>().Select(message => message.TextMessage).ToList();
            }

            var status = Say(".bg");
            StringAssert.Contains(status[0], "Waiting");
            StringAssert.Contains(status[0], "Red 0, Blue 0");
            Assert.AreEqual(6, status.Count, "the match, a line a team, a line a point");

            StringAssert.Contains(Say(".bg team red").Last(), "You are on Red Team.");
            Assert.AreEqual(Battlegrounds.Red, f.Grounds.TeamOf(master.Player));
            StringAssert.Contains(Say(".bg team blue").Last(), "You are on Blue Team.");
            Assert.AreEqual(Battlegrounds.Blue, f.Grounds.TeamOf(master.Player), "whatever the rules say");
            Assert.AreEqual(1, f.Match.Members.Count);

            StringAssert.Contains(Say(".bg end").Single(), "No match is running");
            StringAssert.Contains(Say(".bg start").Last(), "The match has begun");
            Assert.AreEqual(Battlegrounds.Phase.Running, f.Match.Phase);
            Assert.IsTrue(f.Match.Forced);
            StringAssert.Contains(Say(".bg start").Single(), "running");

            StringAssert.Contains(Say(".bg capture whiskey blue").Last(), "Whiskey is Blue Team's.");
            StringAssert.Contains(Say(".bg capture 103 red").Last(), "Echo is Red Team's.");
            StringAssert.Contains(Say(".bg capture nowhere red").Single(), "no control point");
            StringAssert.Contains(Say(".bg capture whiskey green").Single(), "usage:");
            StringAssert.Contains(Say(".bg")[3], "Whiskey: Blue Team");

            StringAssert.Contains(Say(".bg end blue").Last(), "Blue Team won");
            CollectionAssert.AreEqual(new[] { Battlegrounds.Blue }, f.Ended);
            Assert.IsFalse(f.Prestige.ContainsKey(master), "ended before its minimum time");

            // The teams broke up as it ended.
            Assert.AreEqual(0u, f.Grounds.TeamOf(master.Player));
            StringAssert.Contains(Say(".bg team none").Single(), "You were on no team.");
            StringAssert.Contains(Say(".bg team red").Last(), "You are on Red Team.");
            StringAssert.Contains(Say(".bg team none").Last(), "You are on no team.");

            master.Player.MapChannel = new MapChannel { MapInfo = new MapInfo(999, "elsewhere", 1, 0), ClientList = new List<Client>() };
            master.Player.MapContextId = 999;
            StringAssert.Contains(Say(".bg").Single(), "no battleground");
        }

        [TestMethod]
        public void TheBattlegroundCommandShowsAndForgivesALockout()
        {
            using var f = new Fixture();
            var master = f.Player();
            var leaver = f.Player();

            typeof(Client).GetProperty(nameof(Client.AccountEntry)).SetValue(master, new GameAccountEntry { Level = (byte)GmLevel.Admin });
            f.Exempt.Add(master);
            leaver.Player.FamilyName = "Leaver";

            var commands = new ChatCommandsManager(null);
            commands.RegisterChatCommands();

            List<string> Say(string command)
            {
                Drain(master);
                commands.ProcessCommand(master, command);
                return Packets(master).OfType<SystemMessagePacket>().Select(message => message.TextMessage).ToList();
            }

            Assert.AreEqual(6, Say(".bg").Count, "nothing of a lockout while there is none");

            f.Grounds.Lock(master.Player.Id, MapId, 5);
            f.Grounds.Lock(leaver.Player.Id, MapId, 5);

            var line = Say(".bg").Last();
            StringAssert.Contains(line, "instance 5 of map " + MapId);
            StringAssert.Contains(line, "15 more minutes");
            StringAssert.Contains(line, "game master is not held to it");

            StringAssert.Contains(Say(".bg forgive").Single(), "Fixture's desertion is forgotten");
            Assert.IsNull(f.Grounds.LockoutOf(master.Player.Id));
            StringAssert.Contains(Say(".bg forgive").Single(), "Fixture has deserted nothing");

            StringAssert.Contains(Say(".bg forgive leaver").Single(), "leaver is not in the world");
            Assert.IsNotNull(f.Grounds.LockoutOf(leaver.Player.Id));

            lock (Server.Clients)
                Server.Clients.Add(leaver);

            try
            {
                // From anywhere, of anybody in the world, by their name in any case.
                master.Player.MapChannel = new MapChannel { MapInfo = new MapInfo(999, "elsewhere", 1, 0), ClientList = new List<Client>() };
                master.Player.MapContextId = 999;

                StringAssert.Contains(Say(".bg forgive leaver").Single(), "Leaver's desertion is forgotten");
                Assert.IsNull(f.Grounds.LockoutOf(leaver.Player.Id));
            }
            finally
            {
                lock (Server.Clients)
                    Server.Clients.Remove(leaver);
            }

            StringAssert.Contains(Say(".bg forgive a b").Single(), "no battleground");
        }

        [TestMethod]
        public void EdmundRangeIsTheMapWithAMatch()
        {
            var grounds = new Battlegrounds();
            var range = grounds.Definitions[EdmundRangeSeed.MapContextId];

            Assert.IsTrue(grounds.IsBattleground(2374));
            Assert.IsFalse(grounds.IsBattleground(1220));
            Assert.AreEqual(405u, range.RedHospitalId);
            Assert.AreEqual(404u, range.BlueHospitalId);

            // controlpointdata: Whiskey 12, Charlie 10, Echo 11.
            Assert.AreEqual(12u, range.ClientPointIds[EdmundRangeSeed.WhiskeyId]);
            Assert.AreEqual(10u, range.ClientPointIds[EdmundRangeSeed.CharlieId]);
            Assert.AreEqual(11u, range.ClientPointIds[EdmundRangeSeed.EchoId]);

            Assert.AreEqual((byte)MapLinkKind.TeamRed, EdmundRangeSeed.KindTeamRed);
            Assert.AreEqual((byte)MapLinkKind.TeamBlue, EdmundRangeSeed.KindTeamBlue);
            Assert.AreEqual((byte)MapLinkKind.TeamLeave, EdmundRangeSeed.KindTeamLeave);
            Assert.AreEqual((byte)MapLinkKind.TeamWinners, EdmundRangeSeed.KindTeamWinners);

            var config = new RasaGame::Rasa.Config.Config().Battleground;
            Assert.AreEqual(60, config.PrepSeconds);
            Assert.AreEqual(10, config.MinMinutes);
            Assert.AreEqual(20, config.MaxMinutes);
            Assert.AreEqual(45, config.MinLevel);
        }

        [TestMethod]
        public void TheMigrationPutsTheRangesRowsInTheWorldDatabaseAndTakesThemOut()
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "TestDatabases", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);

            try
            {
                using var context = PersistenceIntegrationTests.CreateContext(typeof(SqliteWorldContext), Path.Combine(directory, "database"));
                var migrator = context.GetService<IMigrator>();

                List<string> Rows(string sql)
                {
                    var rows = new List<string>();
                    var connection = context.Database.GetDbConnection();

                    if (connection.State != System.Data.ConnectionState.Open)
                        connection.Open();

                    using var command = connection.CreateCommand();
                    command.CommandText = sql;

                    using var reader = command.ExecuteReader();

                    while (reader.Read())
                        rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i).ToString())));

                    return rows;
                }

                migrator.Migrate();

                // Each Simulated Bane is its Howling Maw row under another name.
                CollectionAssert.AreEqual(new[]
                {
                    "595001|Simulated Thrax Rifleman|10731",
                    "595002|Simulated Thrax Grunt|10730",
                    "595003|Simulated Thrax Technician|10732",
                    "595004|Simulated Caretaker|10727"
                }, Rows("select id, comment, name_id from creature where id between 595001 and 595004 order by id"));

                Assert.AreEqual(Rows("select class_id, faction, level, max_hp, action1, action2 from creature where id = 531029").Single(),
                    Rows("select class_id, faction, level, max_hp, action1, action2 from creature where id = 595001").Single());
                Assert.AreEqual(Rows("select count(*) from creature_stat where id between 531029 and 531032").Single(),
                    Rows("select count(*) from creature_stat where id between 595001 and 595004").Single());
                Assert.AreEqual(Rows("select count(*) from creature_appearance where id between 531029 and 531032").Single(),
                    Rows("select count(*) from creature_appearance where id between 595001 and 595004").Single());

                Assert.AreEqual("6|1|2374", Rows("select count(*), min(mode), min(map_context_id) from spawnpool where id between 595101 and 595106").Single());

                CollectionAssert.AreEqual(new[] { "101|Whiskey|10000071|134419591466262", "102|Charlie|10000071|134419591466263", "103|Echo|10000071|134419591466264" },
                    Rows("select id, name, class_id, marker_entity_id from control_point where map_context_id = 2374 order by id"));
                // The seed's eleven, the turrets' and fields' of Edmund_range_defenses, and the
                // medics' of Edmund_range_medics.
                Assert.AreEqual((11 + 2 * EdmundRangeDefenses.Spots.Length + EdmundRangeDefenses.Gates.Length + EdmundRangeMedics.PointMedics.Length).ToString(),
                    Rows("select count(*) from control_point_link where control_point_id between 101 and 103").Single());

                CollectionAssert.AreEqual(new[] { "9003|2|2374", "9004|3|2374", "9005|4|2374", "9006|4|2374" },
                    Rows("select id, kind, dest_map_context_id from map_link where id between 9003 and 9006 order by id"));

                // The upper floor's teleporters lead where the ground floor's do; the winners'
                // arrival is a link nobody walks into.
                CollectionAssert.AreEqual(new[] { "9007|2|1|3", "9008|3|1|3", "9009|5|0|0" },
                    Rows("select id, kind, enabled, radius from map_link where id between 9007 and 9009 order by id"));
                Assert.AreEqual(Rows("select dest_pos_x, dest_pos_y, dest_pos_z from map_link where id = 9003").Single(),
                    Rows("select dest_pos_x, dest_pos_y, dest_pos_z from map_link where id = 9007").Single());
                Assert.AreEqual(Rows("select dest_pos_x, dest_pos_y, dest_pos_z from map_link where id = 9004").Single(),
                    Rows("select dest_pos_x, dest_pos_y, dest_pos_z from map_link where id = 9008").Single());

                migrator.Migrate("20261205000000_Fix_creature_attack_animations");
                Assert.AreEqual("0", Rows("select count(*) from map_link where id between 9007 and 9009").Single());
                Assert.AreEqual("4", Rows("select count(*) from map_link where id between 9003 and 9006").Single(), "the match's own stay");

                migrator.Migrate("20261106000000_Add_edmund_range_door");

                Assert.AreEqual("0", Rows("select count(*) from creature where id between 595001 and 595004").Single());
                Assert.AreEqual("0", Rows("select count(*) from creature_stat where id between 595001 and 595004").Single());
                Assert.AreEqual("0", Rows("select count(*) from creature_appearance where id between 595001 and 595004").Single());
                Assert.AreEqual("0", Rows("select count(*) from spawnpool where id between 595101 and 595106").Single());
                Assert.AreEqual("0", Rows("select count(*) from control_point where map_context_id = 2374").Single());
                Assert.AreEqual("0", Rows("select count(*) from control_point_link where control_point_id between 101 and 103").Single());
                Assert.AreEqual("2", Rows("select count(*) from map_link where id > 9000").Single(), "the door of the migration before stays");
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void TheMigrationIsTheSameStatementsOnMySql()
        {
            using var context = PersistenceIntegrationTests.CreateContext(typeof(MySqlWorldContext), "unused");
            var script = context.GetService<IMigrator>()
                .GenerateScript("20261106000000_Add_edmund_range_door", "20261107000000_Add_edmund_range_match");

            foreach (var insert in EdmundRangeSeed.InsertStatements)
                StringAssert.Contains(script, insert);

            StringAssert.Contains(script, "'20261107000000_Add_edmund_range_match'");
            Assert.AreEqual(16, EdmundRangeSeed.InsertStatements.Count(), "three a creature, and one a table");

            var upper = context.GetService<IMigrator>()
                .GenerateScript("20261205000000_Fix_creature_attack_animations", "20261206000000_Add_edmund_range_upper_floor");

            foreach (var insert in EdmundRangeSeed.UpperFloorInsertStatements)
                StringAssert.Contains(upper, insert);
        }

        [TestMethod]
        public void ATeamKillGeneratesPrestigeByTheFeudsNumbersAndStealsNone()
        {
            using var f = new Fixture();
            var killer = f.Player();
            var victim = f.Player();

            killer.Player.Level = 46;
            victim.Player.Level = 50;
            victim.Player.Credits[CurencyType.Prestige] = 10000;

            Assert.AreEqual(38, PvpPrestige.TeamKill(killer, victim), "30 and 2 a level of the victim's four");
            Assert.AreEqual(38, f.Prestige[killer]);
            Assert.AreEqual(10000, victim.Player.Credits[CurencyType.Prestige]);

            var said = Packets(killer).OfType<DisplayClientMessagePacket>().Single();
            Assert.AreEqual(PlayerMessage.PmPrestigePointsReceivedPvpkill, said.MsgId);
            Assert.AreEqual("0", said.Args["amountStolen"]);

            Assert.AreEqual(0, PvpPrestige.TeamKill(killer, victim), "once in the interval");

            // Ten levels up is past a kill's credit, and so is ten down.
            killer.Player.Level = 50;
            victim.Player.Level = 40;
            Assert.AreEqual(0, PvpPrestige.TeamKill(victim, killer));

            var third = f.Player();
            third.Player.Level = 40;
            Assert.AreEqual(0, PvpPrestige.TeamKill(killer, third));
        }

        #endregion

        #region Helpers

        private static List<PythonPacket> Packets(Client client) =>
            WorldTestContext.Drain(client).Select(packet => packet.Message).OfType<CallMethodMessage>().Select(message => message.Packet).ToList();

        private static void Drain(Client client) => WorldTestContext.Drain(client);

        /// <summary>The scoreboard rows a client has been sent since it was last read.</summary>
        private static List<ScoreBoardIndividualUpdatePacket> Rows(Client client) =>
            Packets(client).OfType<ScoreBoardIndividualUpdatePacket>().ToList();

        private static List<PlayerMessage> Messages(IEnumerable<PythonPacket> packets) =>
            packets.Select(p => p switch { DisplayClientMessagePacket chat => (PlayerMessage?)chat.MsgId, Rasa.Packets.ClientMethod.Server.DisplaySystemMessagePacket shown => shown.MsgId, _ => null })
                .Where(id => id.HasValue).Select(id => id.Value).ToList();

        private static void Read(ServerPythonPacket packet, Action<PythonReader> read)
        {
            using var stream = new MemoryStream();
            using (var binary = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            using (var writer = new PythonWriter(binary))
                packet.Write(writer);

            stream.Position = 0;
            using var reader = new PythonReader(new BinaryReader(stream));
            read(reader);
        }

        /// <summary>
        /// The fixture map as a battleground: the staging area on the ground, the field a
        /// hundred metres up, a base at either end, three points and the four links. Its own
        /// clock, and the singleton swapped for the manager under test.
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private static readonly FieldInfo InstanceField = typeof(Battlegrounds).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

            private readonly object _previous;
            private readonly Func<Client, int, bool> _change;
            private readonly Func<IEnumerable<(uint, uint, Vector3, string)>> _hospitalSource;
            private readonly Func<uint, bool> _hospitalSafe;
            private readonly Func<uint, bool> _hospitalOpen;
            private readonly Func<long> _prestigeNow;
            private readonly List<ControlPoints.Point> _sources = new List<ControlPoints.Point>();
            private uint _nextWargame = 7001;

            internal long Now = 1_000_000;
            internal WorldTestContext World { get; } = new WorldTestContext();
            internal Battlegrounds Grounds { get; } = new Battlegrounds();
            internal List<(Client Client, Vector3 Position)> Teleports { get; } = new List<(Client, Vector3)>();
            internal Dictionary<Client, int> Prestige { get; } = new Dictionary<Client, int>();
            internal Dictionary<uint, ControlPoints.Garrison> Garrison { get; } = new Dictionary<uint, ControlPoints.Garrison>();
            internal HashSet<Client> Exempt { get; } = new HashSet<Client>();
            internal List<uint> Ended { get; } = new List<uint>();

            internal MapLink RedDoor { get; }
            internal MapLink BlueDoor { get; }
            internal MapLink RedExit { get; }
            internal MapLink BlueExit { get; }
            internal MapLink Winners { get; }

            internal Battlegrounds.Match Match => Grounds.MatchOf(World.Map);

            internal Fixture(bool winnersLink = true)
            {
                _previous = InstanceField.GetValue(null);
                _change = PvpPrestige.Change;
                _hospitalSource = Hospitals.Source;
                _hospitalSafe = Hospitals.IsSafeZone;
                _hospitalOpen = Hospitals.IsOpen;
                _prestigeNow = PvpPrestige.Now;

                InstanceField.SetValue(null, Grounds);

                var definition = new Battlegrounds.Definition
                {
                    MapContextId = MapId,
                    RedHospitalId = RedHospital,
                    BlueHospitalId = BlueHospital,
                    StagingMaxY = 50f,
                    StagingArrival = Staging
                };

                definition.ClientPointIds[Whiskey] = 12;
                definition.ClientPointIds[Charlie] = 10;
                definition.ClientPointIds[Echo] = 11;

                Grounds.Definitions.Clear();
                Grounds.Definitions[MapId] = definition;
                Grounds.Config = new BattlegroundConfig();
                Grounds.Now = () => Now;
                Grounds.NextWargameId = () => _nextWargame++;
                Grounds.IsExempt = client => Exempt.Contains(client);
                Grounds.MatchEnded = (match, winner) => Ended.Add(winner);
                Grounds.Teleport = (client, position, rotation) =>
                {
                    client.Player.Position = position;
                    Teleports.Add((client, position));
                };

                _sources.Add(Source(Whiskey, "Whiskey", new Vector3(-100, 100, 50), 9101, WhiskeyHospital));
                _sources.Add(Source(Charlie, "Charlie", new Vector3(0, 100, 50), 9102, 0));
                _sources.Add(Source(Echo, "Echo", new Vector3(100, 100, 50), 9103, EchoHospital));

                Grounds.PointsOn = id => id == MapId ? _sources : new List<ControlPoints.Point>();
                Grounds.GarrisonOf = (map, point) => Garrison.TryGetValue(point.Id, out var garrison) ? garrison : ControlPoints.Garrison.None;

                Hospitals.Source = () => new[]
                {
                    (BlueHospital, MapId, BlueBase, "Hospital for Team Blue"),
                    (RedHospital, MapId, RedBase, "Hospital for Team Red"),
                    (WhiskeyHospital, MapId, new Vector3(-100, 100, 60), "Hospital: Control Point Whiskey"),
                    (EchoHospital, MapId, new Vector3(100, 100, 60), "Hospital: Control Point Echo")
                };
                Hospitals.IsSafeZone = _ => false;
                Hospitals.IsOpen = _ => true;
                Hospitals.Reset();

                PvpPrestige.Reset();
                PvpPrestige.Now = () => Now;
                PvpPrestige.Change = (client, amount) =>
                {
                    Prestige[client] = (Prestige.TryGetValue(client, out var had) ? had : 0) + amount;
                    return true;
                };

                RedDoor = Link(1, MapLinkKind.TeamRed, new Vector3(10, 0, 0), 3f, RedBase);
                BlueDoor = Link(2, MapLinkKind.TeamBlue, new Vector3(-10, 0, 0), 3f, BlueBase);
                RedExit = Link(3, MapLinkKind.TeamLeave, RedBase + new Vector3(-8, 0, 5), 1.5f, new Vector3(20, 0, 20));
                BlueExit = Link(4, MapLinkKind.TeamLeave, BlueBase + new Vector3(8, 0, 5), 1.5f, new Vector3(-20, 0, 20));

                if (winnersLink)
                    Winners = Link(5, MapLinkKind.TeamWinners, UpperFloor, 0f, UpperFloor, enabled: false, rotation: 3.1416f);
            }

            private static ControlPoints.Point Source(uint id, string name, Vector3 position, ulong marker, uint hospital)
            {
                var point = new ControlPoints.Point
                {
                    Id = id,
                    MapContextId = MapId,
                    Name = name,
                    ClassId = (EntityClasses)10000071,
                    Position = position,
                    MarkerEntityId = marker,
                    IsBattleground = true
                };

                if (hospital != 0)
                    point.Hospitals.Add(hospital);

                if (id == Whiskey)
                    point.BanePools.Add(9201);

                return point;
            }

            private MapLink Link(uint id, MapLinkKind kind, Vector3 position, float radius, Vector3 destination, bool enabled = true, float rotation = 0f)
            {
                var link = new MapLink
                {
                    Id = id,
                    MapContextId = MapId,
                    Position = position,
                    Radius = radius,
                    DestMapContextId = MapId,
                    DestPosition = destination,
                    DestRotation = rotation,
                    Kind = kind,
                    Enabled = enabled,
                    Comment = kind.ToString()
                };

                CellManager.Instance.AddToWorld(World.Map, link);

                return link;
            }

            internal Battlegrounds.Point Point(uint id) => Match.Points.Single(p => p.Id == id);

            /// <summary>A player in the staging area, level 50, with nothing waiting to be read.</summary>
            internal Client Player()
            {
                var client = World.CreateClient(Staging.X, Staging.Z);

                client.Player.Level = 50;
                CellManager.Instance.AddToWorld(client);
                WorldTestContext.Drain(client);

                return client;
            }

            /// <summary>A player put on a team as a game master would be - no balance, no desertion - and in its base.</summary>
            internal Client Join(uint team)
            {
                var client = Player();

                Assert.IsTrue(Grounds.Join(client, team, force: true));
                WorldTestContext.Drain(client);

                return client;
            }

            /// <summary>The match begun as the worker begins it, with everyone on the field of their own base.</summary>
            internal void Begin()
            {
                var before = Match.WargameId;

                Grounds.Start(Match, forced: false);
                Assert.AreNotEqual(before, Match.WargameId);

                foreach (var client in World.Map.ClientList)
                    WorldTestContext.Drain(client);
            }

            internal void TakeAll(uint team)
            {
                foreach (var point in Match.Points)
                    Grounds.SetOwner(Match, point, team);
            }

            /// <summary>Moves the clock on and runs the worker once.</summary>
            internal void Tick(long ms)
            {
                Now += ms;
                Grounds.Worker(World.Map);
            }

            public void Dispose()
            {
                InstanceField.SetValue(null, _previous);
                PvpPrestige.Change = _change;
                PvpPrestige.Now = _prestigeNow;
                PvpPrestige.Reset();
                Hospitals.Source = _hospitalSource;
                Hospitals.IsSafeZone = _hospitalSafe;
                Hospitals.IsOpen = _hospitalOpen;
                Hospitals.Reset();
                World.Dispose();
            }
        }

        #endregion
    }
}
