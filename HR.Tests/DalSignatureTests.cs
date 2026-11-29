using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.OleDb;
using System.Reflection;
using HR.DAL;

namespace HR.Tests
{
    /// <summary>
    /// QA tests for the DAL signature migration (M2-signature): the
    /// repositories and the business layer speak ADO.NET base types only —
    /// OleDb is confined to the Access-specific implementation files.
    /// </summary>
    internal static class DalSignatureTests
    {
        public static void RunAll()
        {
            TestRunner.Run("DB26: HR.BLL assembly surface has zero OleDb types", TestBllSurfaceHasNoOleDb);
            TestRunner.Run("DB27: Db facade exposes ADO.NET base types (parameters, commands)", TestDbFacadeBaseTypes);
            TestRunner.Run("DB28: Db.ExecuteReader-style helpers accept base-typed parameter arrays", TestParameterArrayIsBaseTyped);
        }

        private static readonly Assembly BllAssembly = typeof(HR.BLL.DatabaseSetupBLL).Assembly;

        private static void TestBllSurfaceHasNoOleDb()
        {
            List<string> leaks = new List<string>();
            foreach (Type type in BllAssembly.GetTypes())
            {
                CheckType(type, leaks, "type " + type.FullName);
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    CheckType(method.ReturnType, leaks, type.FullName + "." + method.Name + " return");
                    foreach (ParameterInfo parameter in method.GetParameters())
                    {
                        CheckType(parameter.ParameterType, leaks,
                            type.FullName + "." + method.Name + " param " + parameter.Name);
                    }
                }
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    CheckType(property.PropertyType, leaks, type.FullName + "." + property.Name);
                }
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    CheckType(field.FieldType, leaks, type.FullName + "." + field.Name);
                }
            }
            Check.True(leaks.Count == 0, "no OleDb types in HR.BLL: " + string.Join(", ", leaks.ToArray()));
        }

        private static void CheckType(Type type, List<string> leaks, string where)
        {
            if (type == null || type.FullName == null ||
                !type.FullName.StartsWith("System.Data.OleDb", StringComparison.Ordinal))
            {
                return;
            }
            leaks.Add(where + " -> " + type.FullName);
        }

        private static void TestDbFacadeBaseTypes()
        {
            DbParameter plain = Db.P("text");
            Check.True(typeof(DbParameter).IsInstanceOfType(plain), "Db.P returns DbParameter");
            Check.True(plain is OleDbParameter, "the Access facade builds OleDbParameter instances under the base type");
            Check.Equal("text", plain.Value, "string value preserved");

            DbParameter integer = Db.P(7);
            Check.True(integer is OleDbParameter, "typed int parameter");
            Check.Equal(7, integer.Value, "int value preserved");

            DbParameter nullId = Db.PNullableId(null);
            Check.True(nullId.Value == DBNull.Value, "null nullable id becomes DBNull");

            DbParameter date = Db.PDate(new DateTime(2024, 3, 1));
            Check.True(typeof(DbParameter).IsInstanceOfType(date), "PDate returns DbParameter");
            Check.Equal(new DateTime(2024, 3, 1), date.Value, "date value preserved");

            DbParameter emptyDate = Db.PDate(null);
            Check.True(emptyDate.Value == DBNull.Value, "null date becomes DBNull");

            DbParameter money = Db.PCurrency(125.5m);
            Check.True(typeof(DbParameter).IsInstanceOfType(money), "PCurrency returns DbParameter");
        }

        private static void TestParameterArrayIsBaseTyped()
        {
            using (DbConnection connection = new OleDbConnection())
            {
                DbCommand command = Db.CreateCommand("SELECT * FROM Employees WHERE EmployeeId = ?",
                    connection);
                Check.True(typeof(DbCommand).IsInstanceOfType(command), "CreateCommand returns DbCommand");
                Check.Equal("SELECT * FROM Employees WHERE EmployeeId = ?", command.CommandText,
                    "command text preserved");

                DbParameter[] parameters = new DbParameter[] { Db.P(5), Db.PNullableId(null), Db.PDate(null) };
                command.Parameters.AddRange(parameters);
                Check.Equal(3, command.Parameters.Count, "base-typed parameter array binds to the command");

                try
                {
                    Db.CreateCommand("UPDATE T SET A = ?", connection, new StubTransaction());
                    Check.True(false, "a transaction not created by a Jet connection must be rejected");
                }
                catch (InvalidOperationException)
                {
                    Check.True(true, "the facade rejects transactions foreign to the Jet provider");
                }
            }
        }

        /// <summary>Minimal DbTransaction stand-in (no real connection needed to bind a command).</summary>
        private class StubTransaction : DbTransaction
        {
            public override IsolationLevel IsolationLevel
            {
                get { return IsolationLevel.ReadCommitted; }
            }

            protected override DbConnection DbConnection
            {
                get { return null; }
            }

            public override void Commit()
            {
            }

            public override void Rollback()
            {
            }
        }
    }
}
