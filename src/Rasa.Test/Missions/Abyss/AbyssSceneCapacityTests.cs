using System;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Structures.World;
using Rasa.Test.Database;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    [TestClass, DoNotParallelize]
    public class AbyssSceneCapacityTests
    {
        [TestMethod]
        public void MySqlCanStoreTheFullDemolitionSceneAtItsInsertionBoundary()
        {
            using var mysql = PersistenceIntegrationTests.CreateContext(typeof(MySqlWorldContext), "unused");
            var migrations = mysql.Database.GetMigrations().ToArray();
            var garrison = Array.IndexOf(migrations, "20271223000300_Abyss_dybukkar_garrison");
            var widen = Array.IndexOf(migrations, "20271223000350_WidenMissionSceneBindingsBeforeGarrisonInvestigation");
            var investigation = Array.IndexOf(migrations, "20271223000400_Abyss_dybukkar_investigation");
            Assert.IsTrue(garrison >= 0 && garrison < widen && widen < investigation);

            var change = new Rasa.Migrations.MySqlWorld.WidenMissionSceneBindingsBeforeGarrisonInvestigation();
            var column = (AlterColumnOperation)change.UpOperations.Single();
            Assert.AreEqual("mission_scene_binding", column.Table);
            Assert.AreEqual("bindings", column.Name);
            Assert.AreEqual("text", column.OldColumn.ColumnType);
            Assert.AreEqual("mediumtext", column.ColumnType);
            Assert.IsFalse(column.IsNullable);
            Assert.IsEmpty(change.DownOperations);
            Assert.AreEqual(column.ColumnType, mysql.Model.FindEntityType(typeof(MissionSceneBindingEntry))
                .FindProperty(nameof(MissionSceneBindingEntry.Bindings)).GetColumnType());

            var twin = new Rasa.Migrations.SqliteWorld.WidenMissionSceneBindingsBeforeGarrisonInvestigation();
            Assert.IsEmpty(twin.UpOperations);
            Assert.IsEmpty(twin.DownOperations);
            using var h = WildernessRuntimeTestHarness.Create(targetWorldMigration: migrations[investigation]);
            var scene = h.World.Set<MissionSceneBindingEntry>().AsNoTracking().Single(r =>
                r.MissionId == 1823 && r.ContentRevision == AbyssMissionDataV1.Revision);
            var bytes = Encoding.UTF8.GetByteCount(scene.Bindings);
            Assert.IsTrue(bytes > 65535 && bytes <= 16777215, $"Demolition scene is {bytes} bytes.");
            StringAssert.Contains(scene.Bindings, "equipment-112");
        }
    }
}
