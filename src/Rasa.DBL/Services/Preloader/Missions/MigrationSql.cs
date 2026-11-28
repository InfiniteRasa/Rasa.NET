using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Rasa.Services.Preloader.Missions
{
    /// <summary>
    /// What mission-data steps written with MigrationBuilder data operations (a V1's or V2's Up and Down) write, as plain
    /// SQL statements: for a migration with no model of its own, as the world's migrations since Add_creature_tint are.
    /// EF writes an InsertData or an UpdateData only against a model - the migration's own for Up, the one before's for
    /// Down - and these have none. Rows, keys and values as the operations hold them; literals as SQLite and MySQL both
    /// read them (InstanceMissionSql.S).
    /// </summary>
    public static class MigrationSql
    {
        /// <summary>The steps' statements, in order, as MigrationBuilder.Sql takes them.</summary>
        public static IEnumerable<string> Of(string provider, params Action<MigrationBuilder>[] steps)
        {
            var scratch = new MigrationBuilder(provider);
            foreach (var step in steps)
                step(scratch);
            return scratch.Operations.SelectMany(Statements).ToArray();
        }

        private static IEnumerable<string> Statements(MigrationOperation operation)
        {
            switch (operation)
            {
                case SqlOperation sql:
                    yield return sql.Sql;
                    break;
                case InsertDataOperation insert:
                    for (var row = 0; row < insert.Values.GetLength(0); row++)
                        yield return $"INSERT INTO {insert.Table} ({string.Join(", ", insert.Columns)}) " +
                            $"VALUES ({string.Join(", ", Enumerable.Range(0, insert.Columns.Length).Select(column => Literal(insert.Values[row, column])))});";
                    break;
                case UpdateDataOperation update:
                    for (var row = 0; row < update.KeyValues.GetLength(0); row++)
                        yield return $"UPDATE {update.Table} SET " +
                            string.Join(", ", update.Columns.Select((column, index) => $"{column} = {Literal(update.Values[row, index])}")) +
                            $" WHERE {Where(update.KeyColumns, update.KeyValues, row)};";
                    break;
                case DeleteDataOperation delete:
                    for (var row = 0; row < delete.KeyValues.GetLength(0); row++)
                        yield return $"DELETE FROM {delete.Table} WHERE {Where(delete.KeyColumns, delete.KeyValues, row)};";
                    break;
                default:
                    throw new InvalidOperationException($"{operation.GetType().Name} is not a data operation.");
            }
        }

        private static string Where(string[] columns, object[,] values, int row) =>
            string.Join(" AND ", columns.Select((column, index) => values[row, index] == null
                ? $"{column} IS NULL" : $"{column} = {Literal(values[row, index])}"));

        /// <summary>A value as SQLite and MySQL both read it.</summary>
        public static string Literal(object value) => value switch
        {
            null => "NULL",
            string text => InstanceMissionSql.S(text),
            bool flag => flag ? "1" : "0",
            Enum member => Convert.ToInt64(member, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
            double number => number.ToString("R", CultureInfo.InvariantCulture),
            float number => ((double)number).ToString("R", CultureInfo.InvariantCulture),
            decimal number => number.ToString(CultureInfo.InvariantCulture),
            byte or sbyte or short or ushort or int or uint or long or ulong => Convert.ToString(value, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"No SQL literal for a {value.GetType().Name}.")
        };
    }
}
