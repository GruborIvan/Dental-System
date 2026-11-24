using Ordinacija.Features.MedicalReports.Models;

namespace Ordinacija.Tests
{
    public class MedicalReportLimitsTests
    {
        private const int Limit = 2000;

        private static MedicalReport Report(string dg = "d", string th = "t", string control = "k") =>
            new() { Anamneza = "a", DG = dg, TH = th, Control = control, Description = "o" };

        [Fact]
        public void TheLimitIs2000ForAllThreeFields()
        {
            Assert.Equal(Limit, MedicalReportLimits.Dijagnoza);
            Assert.Equal(Limit, MedicalReportLimits.Terapija);
            Assert.Equal(Limit, MedicalReportLimits.Kontrola);
        }

        [Fact]
        public void TextOfExactlyTheLimit_IsAccepted()
        {
            var report = Report(new string('a', Limit), new string('b', Limit), new string('c', Limit));
            Assert.Empty(MedicalReportLimits.FindTooLongFields(report));
        }

        [Theory]
        [InlineData("Dijagnoza")]
        [InlineData("Terapija")]
        [InlineData("Kontrola")]
        public void OneCharacterOverTheLimit_IsReportedForThatField(string field)
        {
            var longText = new string('x', Limit + 1);
            var report = field switch
            {
                "Dijagnoza" => Report(dg: longText),
                "Terapija" => Report(th: longText),
                _ => Report(control: longText)
            };

            var result = MedicalReportLimits.FindTooLongFields(report);

            var only = Assert.Single(result);
            Assert.Equal(field, only.Name);
            Assert.Equal(Limit + 1, only.Length);
            Assert.Equal(Limit, only.Max);
            Assert.Equal(1, only.Excess);
        }

        [Fact]
        public void SeveralTooLongFields_AreAllReported()
        {
            var report = Report(th: new string('a', 2112), control: new string('b', 2030));

            var result = MedicalReportLimits.FindTooLongFields(report);

            Assert.Equal(new[] { "Terapija", "Kontrola" }, result.Select(f => f.Name));
        }

        [Fact]
        public void LongAnamnezaAndOpis_AreNotLimited()
        {
            var report = Report();
            report.Anamneza = new string('a', 100_000);
            report.Description = new string('o', 100_000);

            Assert.Empty(MedicalReportLimits.FindTooLongFields(report));
        }

        [Fact]
        public void NullFields_AreFine()
        {
            var report = new MedicalReport { Anamneza = "a" };
            Assert.Empty(MedicalReportLimits.FindTooLongFields(report));
        }

        [Fact]
        public void Message_NamesTheFieldTheLengthTheLimitAndTheExcess()
        {
            var report = Report(th: new string('a', 2112));

            var message = MedicalReportLimits.Describe(MedicalReportLimits.FindTooLongFields(report));

            Assert.Contains("Terapija", message);
            Assert.Contains("2112", message);
            Assert.Contains("2000", message);
            Assert.Contains("112", message);
        }
    }
}
