using Ordinacija.Features.ReportPrint;

namespace Ordinacija.Tests
{
    public class DocumentTextsTests
    {
        private static readonly DateTime Born = new(2015, 4, 9);

        public static IEnumerable<object[]> AllTypes() => new[]
        {
            new object[] { DocumentTexts.DoctorsExemptionType },
            new object[] { DocumentTexts.PreSchoolType },
            new object[] { DocumentTexts.AllergyType }
        };

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void EveryDocument_ContainsThePatient_AndEndsWithTheDoctorsName(string type)
        {
            var text = DocumentTexts.For(type, "Marko Petrović", Born, "Jelena Đorđević")!;

            Assert.Contains("Marko Petrović", text);
            Assert.EndsWith("Jelena Đorđević", text.TrimEnd());
        }

        [Theory]
        [MemberData(nameof(AllTypes))]
        public void EveryDocument_WithoutADoctor_DoesNotFail_AndLeavesABlankLine(string type)
        {
            var text = DocumentTexts.For(type, "Marko Petrović", Born, null)!;

            Assert.Contains("Marko Petrović", text);
            Assert.EndsWith("________________", text.TrimEnd());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void AnEmptyDoctorName_IsTheSameAsNoDoctor(string doctor)
        {
            var text = DocumentTexts.Allergy("Marko Petrović", doctor);

            Assert.EndsWith("________________", text.TrimEnd());
        }

        [Fact]
        public void PreSchoolApproval_ShowsTheDateOfBirthAsDayMonthYear()
        {
            var text = DocumentTexts.For(DocumentTexts.PreSchoolType, "Marko Petrović", Born, "Dr")!;

            Assert.Contains("09.04.2015.", text);
        }

        [Fact]
        public void AnUnknownDocumentType_GivesNothing()
        {
            Assert.Null(DocumentTexts.For("nepoznat", "Marko Petrović", Born, "Dr"));
        }
    }
}
