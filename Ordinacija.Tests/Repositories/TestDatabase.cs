using System.IO;
using AutoMapper;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Ordinacija.Extensions;

namespace Ordinacija.Tests.Repositories
{
    /// <summary>
    /// A throwaway SQL Server database for the repository tests. By default it lives on the developer's own
    /// LocalDB, never on a shared server. The tables are created from the application's real
    /// Scripts/create-db-tables.sql, so the tests run against the same column sizes as the application.
    ///
    /// Safety: this class deletes every row of the tables it uses, so it refuses to run against any database
    /// whose name does not end with "_RepoTests". To use another server set ORDINACIJA_TEST_CONNECTION
    /// (the database name in it must still end with "_RepoTests").
    /// </summary>
    public sealed class TestDatabase : IAsyncLifetime
    {
        public const string RequiredNameSuffix = "_RepoTests";
        private const string DefaultConnection =
            @"Server=(localdb)\MSSQLLocalDB;Database=Ordinacija_RepoTests;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=30";

        // Same code page as the application's database (Windows-1250), so Serbian letters behave the same.
        private const string Collation = "Slovenian_CI_AS";

        public string ConnectionString { get; }
        public IConfiguration Configuration { get; }
        public IMapper Mapper { get; }

        public TestDatabase()
        {
            ConnectionString = Environment.GetEnvironmentVariable("ORDINACIJA_TEST_CONNECTION") ?? DefaultConnection;

            var database = new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;
            if (!database.EndsWith(RequiredNameSuffix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"Refusing to run the repository tests against database '{database}': " +
                    $"the name of a test database must end with '{RequiredNameSuffix}'.");

            Configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:PantheonDB"] = ConnectionString })
                .Build();

            Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance)
                .CreateMapper();
        }

        public async Task InitializeAsync()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            var database = builder.InitialCatalog;

            // Create the database if it is missing (connect to master for that).
            builder.InitialCatalog = "master";
            await using (var master = new SqlConnection(builder.ConnectionString))
            {
                await master.OpenAsync();
                await master.ExecuteAsync(
                    $"IF DB_ID(N'{database}') IS NULL CREATE DATABASE [{database}] COLLATE {Collation};");
            }

            // Build the tables from the application's own script, from scratch.
            var script = await File.ReadAllTextAsync(
                Path.Combine(AppContext.BaseDirectory, "Scripts", "create-db-tables.sql"));

            await using var connection = Open();
            await connection.ExecuteAsync(@"
                DROP TABLE IF EXISTS dbo._css_Nalaz;
                DROP TABLE IF EXISTS dbo.SchemaTable;
                DROP TABLE IF EXISTS dbo.THE_SetSubj;");
            await connection.ExecuteAsync(script);
        }

        public Task DisposeAsync() => Task.CompletedTask;

        public SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>Empties all tables, so every test starts from nothing.</summary>
        public async Task ResetAsync()
        {
            await using var connection = Open();
            await connection.ExecuteAsync(@"
                DELETE FROM dbo._css_Nalaz;
                DELETE FROM dbo.SchemaTable;
                DELETE FROM dbo.THE_SetSubj;");
        }

        /// <summary>Adds a person straight to the table ('F' = patient, 'T' = doctor).</summary>
        public async Task SeedSubject(string id, string fullName, string supplier, string birthDate = "1980-01-01")
        {
            await using var connection = Open();
            await connection.ExecuteAsync(
                @"INSERT INTO dbo.THE_SetSubj (acSubject, acName2, AdBirthDate, acFieldSF, acFieldSI, acSupplier)
                  VALUES (@id, @fullName, @birthDate, 0, 0, @supplier)",
                new { id, fullName, birthDate, supplier });
        }

        public async Task<List<T>> Query<T>(string sql, object? parameters = null)
        {
            await using var connection = Open();
            return (await connection.QueryAsync<T>(sql, parameters)).ToList();
        }

        public async Task SeedPatient(string id, string first, string last, string birthDate = "1980-01-01",
            string address = "", string phone = "")
        {
            await using var connection = Open();
            await connection.ExecuteAsync(
                @"INSERT INTO dbo.THE_SetSubj (acSubject, acName2, AdBirthDate, acAddress, acFieldSC, acFieldSF, acFieldSI, acSupplier)
                  VALUES (@id, @name, @birthDate, @address, @phone, 0, 0, 'F')",
                new { id, name = first + " " + last, birthDate, address, phone });
        }

        /// <summary>Adds many patients at once (for the speed tests).</summary>
        public async Task SeedManyPatients(int count, int firstNumber)
        {
            await using var connection = Open();
            var rows = Enumerable.Range(0, count).Select(i => new
            {
                id = (firstNumber + i).ToString("D6"),
                name = $"Ime{i:D4} Prezime{i % 50:D2}",
                birthDate = "1990-01-01"
            });
            await connection.ExecuteAsync(
                @"INSERT INTO dbo.THE_SetSubj (acSubject, acName2, AdBirthDate, acFieldSF, acFieldSI, acSupplier)
                  VALUES (@id, @name, @birthDate, 0, 0, 'F')", rows);
        }

        public async Task SeedReport(string id, string patientId, string doctorId, DateTime date,
            string anamneza = "Anamneza", string dg = "Dijagnoza", string th = "Terapija",
            string control = "Kontrola", string description = "Opis")
        {
            await using var connection = Open();
            await connection.ExecuteAsync(
                @"INSERT INTO dbo._css_Nalaz (acNalaz, acSubject, adDate, acDescription, acDG, acTH, acKontrola, acLekar, Anamneza)
                  VALUES (@id, @patientId, @date, @description, @dg, @th, @control, @doctorId, @anamneza)",
                new { id, patientId, doctorId, date, anamneza, dg, th, control, description });
        }

        public async Task SeedSchema(string name, string value)
        {
            await using var connection = Open();
            await connection.ExecuteAsync(
                "INSERT INTO dbo.SchemaTable (SchemaName, SchemaValue) VALUES (@name, @value)", new { name, value });
        }

        public async Task<int> CountReports()
        {
            await using var connection = Open();
            return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo._css_Nalaz");
        }

        public async Task<int> CountSubjects()
        {
            await using var connection = Open();
            return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.THE_SetSubj");
        }
    }

    [CollectionDefinition(Name)]
    public class DatabaseCollection : ICollectionFixture<TestDatabase>
    {
        // One shared database, so the tests that use it run one after another, never at the same time.
        public const string Name = "Database";
    }
}
