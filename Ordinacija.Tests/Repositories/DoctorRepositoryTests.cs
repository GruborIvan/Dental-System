using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.Doctors.Repository.Implementation;

namespace Ordinacija.Tests.Repositories
{
    [Collection(DatabaseCollection.Name)]
    public class DoctorRepositoryTests : IAsyncLifetime
    {
        private readonly TestDatabase _db;
        private readonly DoctorRepository _repository;

        public DoctorRepositoryTests(TestDatabase db)
        {
            _db = db;
            _repository = new DoctorRepository(db.Configuration, db.Mapper);
        }

        public Task InitializeAsync() => _db.ResetAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        private static Doctor NewDoctor(string first = "Jelena", string last = "Đorđević") => new()
        {
            FirstName = first,
            LastName = last,
            DateOfBirth = new DateTime(1978, 11, 2),
            PhoneNo = "063 555 111"
        };

        [Fact]
        public async Task FirstDoctor_GetsId000001()
        {
            await _repository.InsertDoctor(NewDoctor());

            var saved = Assert.Single(await _repository.GetAllDoctors());
            Assert.Equal("000001", saved.Id);
        }

        [Fact]
        public async Task NumbersAreShared_WithPatients()
        {
            // Doctors and patients live in the same table and the next number counts both.
            await _db.SeedSubject("000004", "Neki Pacijent", "F");

            await _repository.InsertDoctor(NewDoctor());

            var saved = Assert.Single(await _repository.GetAllDoctors());
            Assert.Equal("000005", saved.Id);
        }

        [Fact]
        public async Task AllFields_SurviveSavingAndLoading()
        {
            await _repository.InsertDoctor(NewDoctor());

            var saved = Assert.Single(await _repository.GetAllDoctors());

            Assert.Equal("Jelena", saved.FirstName);
            Assert.Equal("Đorđević", saved.LastName);
            Assert.Equal(new DateTime(1978, 11, 2), saved.DateOfBirth);
            Assert.Equal("063 555 111", saved.PhoneNo);
        }

        [Fact]
        public async Task OnlyDoctorsAreListed_NotPatients()
        {
            await _db.SeedSubject("000001", "Neki Pacijent", "F");
            await _db.SeedSubject("000002", "Neki Doktor", "T");

            var doctor = Assert.Single(await _repository.GetAllDoctors());

            Assert.Equal("000002", doctor.Id);
        }

        [Fact]
        public async Task OneDoctorWithAnUnreadableBirthDate_DoesNotStopTheWholeListFromLoading()
        {
            await _db.SeedSubject("000001", "Dobar Doktor", "T");
            await _db.SeedSubject("000002", "Los Datum", "T", "");

            var doctors = await _repository.GetAllDoctors();

            Assert.Equal(2, doctors.Count());
        }

        [Fact]
        public async Task Update_ChangesTheStoredDoctor()
        {
            await _repository.InsertDoctor(NewDoctor());
            var saved = Assert.Single(await _repository.GetAllDoctors());

            saved.LastName = "Novoprezime";
            saved.PhoneNo = "060 000 000";
            await _repository.UpdateDoctor(saved);

            var updated = Assert.Single(await _repository.GetAllDoctors());
            Assert.Equal("Novoprezime", updated.LastName);
            Assert.Equal("060 000 000", updated.PhoneNo);
        }
    }
}
