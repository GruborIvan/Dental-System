using Microsoft.Data.SqlClient;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.Patients.Repository;

namespace Ordinacija.Tests.Repositories
{
    [Collection(DatabaseCollection.Name)]
    public class PatientRepositoryTests : IAsyncLifetime
    {
        private readonly TestDatabase _db;
        private readonly PatientRepository _repository;

        public PatientRepositoryTests(TestDatabase db)
        {
            _db = db;
            _repository = new PatientRepository(db.Configuration, db.Mapper);
        }

        public Task InitializeAsync() => _db.ResetAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        private static Patient NewPatient(string first = "Marko", string last = "Petrović") => new()
        {
            FirstName = first,
            LastName = last,
            DateOfBirth = new DateTime(1985, 3, 7),
            Address = "Knez Mihailova 12",
            PlaceOfBirth = "Beograd",
            PhoneNo = "064 123 456",
            FathersName = "Jovan",
            YearOfFathersBirth = 1955,
            FathersOccupation = "Inženjer",
            MothersName = "Ana",
            YearOfMothersBirth = 1958,
            MothersOccupation = "Učiteljica"
        };

        [Fact]
        public async Task FirstPatient_GetsId000001()
        {
            await _repository.InsertPatient(NewPatient());

            var saved = Assert.Single(await _repository.GetAllPatients());
            Assert.Equal("000001", saved.AcSubject);
        }

        [Fact]
        public async Task NextPatient_GetsTheNextNumberAfterTheHighestExisting()
        {
            await _db.SeedSubject("000007", "Neko Drugi", "F");

            await _repository.InsertPatient(NewPatient());

            var ids = (await _repository.GetAllPatients()).Select(p => p.AcSubject).OrderBy(x => x);
            Assert.Equal(new[] { "000007", "000008" }, ids);
        }

        [Fact]
        public async Task AllFields_SurviveSavingAndLoading()
        {
            await _repository.InsertPatient(NewPatient());

            var saved = Assert.Single(await _repository.GetAllPatients());

            Assert.Equal("Marko", saved.FirstName);
            Assert.Equal("Petrović", saved.LastName);
            Assert.Equal(new DateTime(1985, 3, 7), saved.DateOfBirth);
            Assert.Equal("Knez Mihailova 12", saved.Address);
            Assert.Equal("Beograd", saved.PlaceOfBirth);
            Assert.Equal("064 123 456", saved.PhoneNo);
            Assert.Equal("Jovan", saved.FathersName);
            Assert.Equal(1955, saved.YearOfFathersBirth);
            Assert.Equal("Inženjer", saved.FathersOccupation);
            Assert.Equal("Ana", saved.MothersName);
            Assert.Equal(1958, saved.YearOfMothersBirth);
            Assert.Equal("Učiteljica", saved.MothersOccupation);
        }

        [Fact]
        public async Task SerbianLetters_SurviveSavingAndLoading()
        {
            await _repository.InsertPatient(NewPatient("Žarko", "Đurđević Ćosić"));
            await _repository.InsertPatient(NewPatient("Šćepan", "Čolić"));

            var names = (await _repository.GetAllPatients()).Select(p => p.FullName).OrderBy(x => x).ToList();

            Assert.Equal(new[] { "Šćepan Čolić", "Žarko Đurđević Ćosić" }, names);
        }

        [Fact]
        public async Task OnlyPatientsAreListed_NotDoctors()
        {
            await _db.SeedSubject("000001", "Doktor Doktoric", "T");
            await _db.SeedSubject("000002", "Pacijent Pacijentic", "F");

            var patient = Assert.Single(await _repository.GetAllPatients());

            Assert.Equal("000002", patient.AcSubject);
        }

        [Fact]
        public async Task Update_ChangesTheStoredPatient_AndOnlyThatOne()
        {
            await _repository.InsertPatient(NewPatient("Prvi", "Pacijent"));
            await _repository.InsertPatient(NewPatient("Drugi", "Pacijent"));
            var first = (await _repository.GetAllPatients()).Single(p => p.FirstName == "Prvi");

            first.Address = "Nova adresa 5";
            first.PhoneNo = "065 999 888";
            await _repository.UpdatePatient(first);

            var all = (await _repository.GetAllPatients()).ToList();
            Assert.Equal("Nova adresa 5", all.Single(p => p.FirstName == "Prvi").Address);
            Assert.Equal("065 999 888", all.Single(p => p.FirstName == "Prvi").PhoneNo);
            Assert.Equal("Knez Mihailova 12", all.Single(p => p.FirstName == "Drugi").Address);
        }

        [Fact]
        public async Task Update_OfAPatientThatDoesNotExist_Throws()
        {
            var ghost = NewPatient();
            ghost.AcSubject = "999999";

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _repository.UpdatePatient(ghost));
        }

        [Fact]
        public async Task PatientWithEmptyOptionalColumns_StillLoads()
        {
            // Rows entered by hand or by older versions may have NULL where the application now writes text or 0.
            await using (var connection = _db.Open())
            {
                await Dapper.SqlMapper.ExecuteAsync(connection,
                    "INSERT INTO dbo.THE_SetSubj (acSubject, acName2, AdBirthDate, acSupplier) VALUES ('000001', 'Samo Ime', '1990-05-05', 'F')");
            }

            var patient = Assert.Single(await _repository.GetAllPatients());

            Assert.Equal("Samo", patient.FirstName);
            Assert.Equal(new DateTime(1990, 5, 5), patient.DateOfBirth);
        }

        [Theory]
        [InlineData("")]
        [InlineData("nepoznato")]
        public async Task OnePatientWithAnUnreadableBirthDate_DoesNotStopTheWholeListFromLoading(string badDate)
        {
            await _db.SeedSubject("000001", "Dobar Pacijent", "F");
            await _db.SeedSubject("000002", "Los Datum", "F", badDate);
            await _db.SeedSubject("000003", "Drugi Dobar", "F");

            var patients = (await _repository.GetAllPatients()).OrderBy(p => p.AcSubject).ToList();

            Assert.Equal(3, patients.Count);
            Assert.Equal(Ordinacija.Helpers.BirthDateParser.Unknown, patients[1].DateOfBirth);
            Assert.Equal("Los Datum", patients[1].FullName);
        }

        [Fact]
        public async Task BirthDateWrittenAsDayMonthYear_IsReadAsDayMonthYear()
        {
            await _db.SeedSubject("000001", "Stari Unos", "F", "07.03.1985.");

            var patient = Assert.Single(await _repository.GetAllPatients());

            Assert.Equal(new DateTime(1985, 3, 7), patient.DateOfBirth);
        }

        [Fact]
        public async Task SavingTwoPatientsAtTheSameTime_GivesThemDifferentNumbers()
        {
            await _db.SeedSubject("000001", "Postojeci Pacijent", "F");

            var inserts = Enumerable.Range(0, 5)
                .Select(i => _repository.InsertPatient(NewPatient($"Ime{i}", "Test")));
            await Task.WhenAll(inserts);

            var ids = (await _repository.GetAllPatients()).Select(p => p.AcSubject).ToList();
            Assert.Equal(6, ids.Count);
            Assert.Equal(6, ids.Distinct().Count());
        }

        [Fact]
        public async Task TooLongName_IsRejectedByTheDatabase_AndNothingIsSaved()
        {
            // The form does not limit the length; the column holds 255 characters (name + " " + surname).
            var tooLong = NewPatient(new string('a', 200), new string('b', 100));

            var error = await Assert.ThrowsAsync<SqlException>(() => _repository.InsertPatient(tooLong));

            Assert.Equal(2628, error.Number); // string or binary data would be truncated
            Assert.Equal(0, await _db.CountSubjects());
        }

        [Fact]
        public async Task KnownLimitation_CyrillicLettersAreStoredAsQuestionMarks()
        {
            // The column is varchar in code page 1250, which has no Cyrillic. Documented so that a change is noticed.
            await _repository.InsertPatient(NewPatient("Марко", "Петровић"));

            var saved = Assert.Single(await _repository.GetAllPatients());

            Assert.Equal("????? ????????", saved.FullName);
        }
    }
}
