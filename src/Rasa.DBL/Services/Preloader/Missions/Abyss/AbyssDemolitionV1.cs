using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;
using Rasa.Services.Preloader.Missions.Crucible;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using G = AbyssGarrisonV1;

    /// <summary>
    /// A quota, not an instruction to destroy all the other quests' targets. Any 100 distinct
    /// pieces can count. There are enough pieces in the halls for a player who has this job alone.
    /// </summary>
    internal static class AbyssDemolitionV1
    {
        private const uint Mission = 1823, Needed = 100, Total = 158;

        // ESTIMATE. Surveyed clear floor next to the client map's fixed machinery and stores,
        // ordered south to north. Leave the other story actors and the room entrances clear.
        internal static readonly (uint Class, ScenePosition At)[] Pieces =
        {
            (7502, new(-100, 320.8f, -516)), (7502, new(-109, 320.8f, -515)), (7502, new(-104, 320.8f, -514)),
            (7502, new(-109, 320.8f, -510)), (9260, new(-126, 319.99f, -508)), (7502, new(-104, 320.8f, -506)),
            (9260, new(-122, 320, -506)), (9260, new(-128, 319.99f, -504)), (9260, new(-124, 319.99f, -502)),
            (9260, new(-120, 319.98f, -500)), (7502, new(-63, 329, -482)), (7502, new(-67, 329, -480)),
            (7502, new(-62, 329, -477)), (7502, new(-66, 329, -475)), (7502, new(-64, 329.05f, -470)),
            (7502, new(-79, 329, -466)), (7502, new(-59, 329.11f, -464)), (7502, new(-54, 329.05f, -464)),
            (20621, new(-56, 321.61f, -442)), (20621, new(-61, 321.61f, -442)), (20621, new(-39, 321.61f, -442)),
            (20621, new(-43, 321.61f, -439)), (20621, new(-58, 321.61f, -438)), (20621, new(-39, 321.61f, -437)),
            (7502, new(-8, 329.58f, -422)), (7502, new(8, 329.58f, -422)), (7502, new(-10, 329.57f, -418)),
            (7502, new(10, 329.57f, -418)), (7502, new(-12, 329.57f, -414)), (7502, new(12, 329.57f, -414)),
            (10191, new(2, 319.94f, -396)), (10191, new(-4, 319.62f, -394)), (10191, new(-12, 319.62f, -386)),
            (10191, new(-10, 319.62f, -380)), (10191, new(-4, 319.62f, -376)), (10191, new(-2, 319.95f, -372)),
            (7502, new(110, 329, -338)), (7502, new(116, 329, -336)), (7502, new(106, 329, -336)),
            (7502, new(-10, 329.6f, -336)), (7502, new(112, 329, -334)), (7502, new(8, 329.6f, -334)),
            (7502, new(2, 329.6f, -334)), (7502, new(-2, 329.59f, -332)), (7502, new(-6, 329.59f, -330)),
            (7502, new(6, 329.59f, -330)), (9260, new(136, 321.62f, -312)), (20621, new(-14, 320.13f, -302)),
            (20621, new(6, 320.13f, -302)), (20621, new(22, 320.13f, -302)), (20621, new(46, 320.13f, -302)),
            (20621, new(78, 320.13f, -302)), (20621, new(122, 320.13f, -302)), (20621, new(142, 320.13f, -302)),
            (20621, new(-18, 320.13f, -300.01f)), (20621, new(2, 320.13f, -300.01f)), (20621, new(26, 320.13f, -300.01f)),
            (20621, new(50, 320.13f, -300)), (20621, new(122, 320.13f, -296)), (20621, new(146, 320.13f, -296)),
            (7502, new(124, 329.59f, -264)), (7502, new(132, 329.59f, -264)), (7502, new(128, 329.59f, -262)),
            (7502, new(120.08f, 329.59f, -260.25f)), (7502, new(136, 329.59f, -260)), (20594, new(62, 329.59f, -260)),
            (20594, new(70, 329.59f, -259)), (7502, new(12, 329, -259)), (7502, new(20, 329, -259)),
            (7502, new(132, 329.6f, -258)), (7502, new(124, 329.6f, -258)), (7502, new(118, 329.6f, -256)),
            (7502, new(138, 329.6f, -256)), (7502, new(20, 329, -254)), (7502, new(126, 329.59f, -254)),
            (7502, new(12, 329, -253)), (20594, new(70, 329.6f, -253)), (20594, new(62, 329.59f, -252)),
            (10191, new(168, 321.06f, -173)), (10191, new(189, 321.56f, -173)), (10191, new(194, 321.43f, -173)),
            (9260, new(126, 321.61f, -173)), (7502, new(-18, 325.96f, -173)), (9260, new(129, 321.61f, -168)),
            (10191, new(70, 320.68f, -159)), (7502, new(68, 320.68f, -155)), (9260, new(167, 321.61f, -155)),
            (20621, new(-50, 329.59f, -155)), (9260, new(112, 321.61f, -154)), (9260, new(149, 321.61f, -154)),
            (7502, new(62, 321.06f, -154)), (9260, new(175, 321.61f, -152)), (9260, new(183, 321.61f, -151)),
            (9260, new(157, 321.61f, -150)), (20621, new(-50, 329.59f, -149)), (20621, new(-48, 329.59f, -145)),
            (9260, new(74, 329.59f, -87)), (7502, new(24, 329.59f, -86)), (9260, new(-18, 329.58f, -85)),
            (7502, new(30, 329.59f, -85)), (7502, new(38, 329.59f, -83)), (9260, new(78, 329.58f, -83)),
            (7502, new(34, 329.59f, -81)), (9260, new(72, 329.58f, -81)), (20594, new(42, 329.59f, -79)),
            (20594, new(24, 329.59f, -79)), (9260, new(60, 329.59f, -79)), (9260, new(-20, 329.59f, -79)),
            (9260, new(4, 329.59f, -79)), (9260, new(14, 329.59f, -77)), (9260, new(0, 329.59f, -77)),
            (9260, new(45, 329.59f, -75))
        };

        // Numbers 1-112 belong to the equipment above, 113-144 to the Archeron objectives,
        // 145-146 to the investigation, 147-151 to the alert system and launchers, 152-154
        // to cultivation, 155-158 to the turrets. A repeated hit cannot add another result.
        internal static void Credit(MissionSceneDefinition scene, uint sequence, uint piece) =>
            scene.Sequences[sequence].Signals.Add(new SceneMissionSignal(Mission, 1, piece));

        internal static void CrossCredit(MigrationBuilder migration, bool active)
        {
            uint piece = (uint)Pieces.Length;
            foreach (var mission in new[] { G.Pipes, G.Eyes, G.Chairs })
            {
                var scene = G.Targets(mission);
                if (active)
                    for (var seq = 1U; seq <= scene.Actors.Count; seq++)
                        Credit(scene, seq, ++piece);
                CrucibleSql.Update(migration, "mission_scene_binding", mission, AbyssMissionDataV1.Revision,
                    "bindings", JsonSerializer.Serialize(scene, MissionContentCodec.Options));
            }
        }

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "Destroy, Destruct, Demoralize", 18518,
                G.General, G.General, 50);
            mission.Prerequisite(G.Briefing);
            mission.Reward(130000, 10000, new uint[] { 26578, 46103, 46135, 46167 });
            mission.Scenario(1, "Bane equipment destroyed", Total);
            mission.Objective(1, 21129, 21130, 0, MissionObjectiveState.Incomplete, counterTextId: 21131);
            mission.Transition(1);
            for (var piece = 1U; piece <= Total; piece++)
                mission.Result(1, piece, Needed, piece);
            mission.Pay(1);
            var scene = AbyssSquadV1.Scene(G.Map);
            scene.Credit[1] = new(MissionCreditMode.NearbyParty, 200);
            // The scene runtime allows at most 64 operations per transition. Stand the
            // southern rooms first and the northern rooms on the next scene tick.
            const uint north = 200;
            scene.Sequences[0].Timers.Add(new SequenceTimer("northern-equipment", 1, north));
            scene.Sequences[north] = new SceneSequenceDefinition();
            for (var n = 1U; n <= Pieces.Length; n++)
            {
                var (template, at) = Pieces[n - 1];
                scene.Target($"equipment-{n}", Mission, 1, n, at, template, 0, 550, intact: 186, create: n <= 56 ? 0U : north);
            }
            var marker = 0U;
            foreach (var index in new[] { 1, 14, 25, 40, 54, 68, 87, 105 })
                mission.Mark(1, Pieces[index - 1].At, ++marker, 28, G.Map);
            mission.Sources(Mission, "18518, 21129-21131. Destroy 100 pieces of Bane equipment by any means.",
                "Destroy,_Destruct,_Demoralize", "General D'Amato gives the job and pays 10000 credits.",
                "After the briefing. Level 50, 130000 XP and one armour piece. 112 personal pieces at 550 HP plus 46 " +
                "events from the other assignments. 200 m squad credit. Class mix, placement and areas.");
            mission.Enable(scene);
            CrossCredit(migration, true);
        }
    }
}
