using Ordinacija.Features.Patients;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.Patients.Repository;
using Ordinacija.Features.Patients.Service;
using Ordinacija.Helpers;

namespace Ordinacija.Tests
{
    public class PatientNameMatcherTests
    {
        [Theory]
        [InlineData("Marko Petrović", "petrovic marko")]
        [InlineData("Marko Petrović", "Petrović Marko")]
        [InlineData("Marko Petrović", "PETROVIC")]
        [InlineData("Marko Petrović", "mark")]
        [InlineData("Marko Petrović", "ović")]
        [InlineData("Đorđe Jovanović", "djordje")]
        [InlineData("Djordje Jovanovic", "đorđe")]
        [InlineData("Đorđe Jovanović", "ĐORĐE jovanovic")]
        [InlineData("Čedomir Ćirić Šašić Žarko", "cedomir ciric sasic zarko")]
        [InlineData("Ana Jovanović", "ana")]
        [InlineData("Ivana Petrović", "ana")]
        [InlineData("Milana Simić", "ana")]
        public void Finds(string fullName, string query)
        {
            Assert.True(PatientNameMatcher.Matches(fullName, query));
        }

        [Theory]
        [InlineData("Marko Marković", "marko petrovic")]
        [InlineData("Marko Marković", "petar")]
        [InlineData("Ana Jovanović", "anaa")]
        public void DoesNotFind(string fullName, string query)
        {
            Assert.False(PatientNameMatcher.Matches(fullName, query));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void EmptyQuery_MatchesEveryone(string? query)
        {
            Assert.True(PatientNameMatcher.Matches("Marko Marković", query));
            Assert.True(PatientNameMatcher.Matches("", query));
            Assert.True(PatientNameMatcher.Matches(null, query));
        }

        [Fact]
        public void ExtraSpacesBetweenWords_AreIgnored()
        {
            Assert.True(PatientNameMatcher.Matches("Marko Petrović", "  petrovic    marko  "));
        }

        [Fact]
        public void Normalize_HandlesNullAndFoldsDiacritics()
        {
            Assert.Equal(string.Empty, PatientNameMatcher.Normalize(null));
            Assert.Equal("cccszdj", PatientNameMatcher.Normalize("ČćcšžĐ"));
        }
    }

    public class PatientSearchServiceTests
    {
        private class FakeRepository : IPatientRepository
        {
            public List<Patient> Patients = new();
            public int Reads;

            public Task<IEnumerable<Patient>> GetAllPatients()
            {
                Reads++;
                return Task.FromResult<IEnumerable<Patient>>(Patients.ToList());
            }

            public Task InsertPatient(Patient patient) => Task.CompletedTask;
            public Task UpdatePatient(Patient patient) => Task.CompletedTask;
        }

        private static FakeRepository SampleRepository() => new()
        {
            Patients =
            {
                new Patient { AcSubject = "1", FirstName = "Marko", LastName = "Marković" },
                new Patient { AcSubject = "2", FirstName = "Ana", LastName = "Jovanović" },
                new Patient { AcSubject = "3", FirstName = "Đorđe", LastName = "Simić" }
            }
        };

        [Fact]
        public async Task EmptySearch_ReturnsEveryone()
        {
            var service = new PatientService(SampleRepository());
            Assert.Equal(3, (await service.SearchPatients("")).Count);
            Assert.Equal(3, (await service.SearchPatients(null)).Count);
        }

        [Fact]
        public async Task Search_ReturnsOnlyMatchingPatients()
        {
            var service = new PatientService(SampleRepository());

            var result = await service.SearchPatients("djordje");

            Assert.Single(result);
            Assert.Equal("3", result[0].AcSubject);
        }

        [Fact]
        public async Task EverySearch_ReadsFromTheDatabaseAgain()
        {
            var repository = SampleRepository();
            var service = new PatientService(repository);

            await service.SearchPatients("marko");
            repository.Patients.Add(new Patient { AcSubject = "4", FirstName = "Marko", LastName = "Petrović" });
            var second = await service.SearchPatients("marko");

            Assert.Equal(2, repository.Reads);
            Assert.Equal(2, second.Count);
        }

        [Fact]
        public async Task NoMatch_ReturnsEmptyList()
        {
            var service = new PatientService(SampleRepository());
            Assert.Empty(await service.SearchPatients("nepostojeci"));
        }
    }

    public class PatientViewModelSearchTests
    {
        private class CountingService : IPatientService
        {
            public int Reads;
            public string? LastQuery;
            public List<Patient> Patients = new()
            {
                new Patient { AcSubject = "1", FirstName = "Marko", LastName = "Marković" },
                new Patient { AcSubject = "2", FirstName = "Ana", LastName = "Jovanović" }
            };

            public Task<IEnumerable<Patient>> GetAllPatients() => Task.FromResult<IEnumerable<Patient>>(Patients);

            public Task<IReadOnlyList<Patient>> SearchPatients(string? query)
            {
                Reads++;
                LastQuery = query;
                IReadOnlyList<Patient> result = Patients.Where(p => PatientNameMatcher.Matches(p.FullName, query)).ToList();
                return Task.FromResult(result);
            }

            public Task CreateNewPatient(Patient patient) => Task.CompletedTask;
            public Task UpdateExistingPatient(Patient patient) => Task.CompletedTask;
        }

        private static async Task Settle() => await Task.Delay(150);

        [Fact]
        public async Task Typing_DoesNotSearch_UntilTheCommandRuns()
        {
            var service = new CountingService();
            var viewModel = new PatientViewModel(service);
            await Settle();

            Assert.Equal(1, service.Reads);
            Assert.Equal(2, viewModel.FilteredPatients.Count);

            viewModel.SearchText = "m";
            viewModel.SearchText = "ma";
            viewModel.SearchText = "mar";
            await Settle();

            Assert.Equal(1, service.Reads);
            Assert.Equal(2, viewModel.FilteredPatients.Count);

            viewModel.SearchCommand.Execute(null);
            await Settle();

            Assert.Equal(2, service.Reads);
            Assert.Equal("mar", service.LastQuery);
            Assert.Single(viewModel.FilteredPatients);
        }

        [Fact]
        public async Task EmptySearch_ShowsEveryoneAgain()
        {
            var service = new CountingService();
            var viewModel = new PatientViewModel(service);
            await Settle();

            viewModel.SearchText = "ana";
            viewModel.SearchCommand.Execute(null);
            await Settle();
            Assert.Single(viewModel.FilteredPatients);

            viewModel.SearchText = "";
            viewModel.SearchCommand.Execute(null);
            await Settle();
            Assert.Equal(2, viewModel.FilteredPatients.Count);
        }

        [Fact]
        public async Task NoMatch_ShowsNoResultsMessage()
        {
            var service = new CountingService();
            var viewModel = new PatientViewModel(service);
            await Settle();
            Assert.False(viewModel.HasNoResults);

            viewModel.SearchText = "nepostojeci";
            viewModel.SearchCommand.Execute(null);
            await Settle();

            Assert.True(viewModel.HasNoResults);
        }

        [Fact]
        public async Task AfterSaving_LoadPatients_RunsTheSearchThatIsShown()
        {
            var service = new CountingService();
            var viewModel = new PatientViewModel(service);
            await Settle();

            viewModel.SearchText = "ana";
            viewModel.SearchCommand.Execute(null);
            await Settle();

            viewModel.SearchText = "something typed but not searched";
            await viewModel.LoadPatients();

            Assert.Equal("ana", service.LastQuery);
            Assert.Single(viewModel.FilteredPatients);
        }
    }
}
