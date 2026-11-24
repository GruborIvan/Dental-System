using System.ComponentModel;
using System.IO;
using Ordinacija.Helpers;

namespace Ordinacija.Tests
{
    public class BirthDateParserTests
    {
        [Theory]
        [InlineData("1985-03-07", 1985, 3, 7)]
        [InlineData("1985-03-07 00:00:00", 1985, 3, 7)]
        [InlineData("07.03.1985.", 1985, 3, 7)]
        [InlineData("07.03.1985", 1985, 3, 7)]
        [InlineData("7.3.1985.", 1985, 3, 7)]
        [InlineData("07/03/1985", 1985, 3, 7)]
        [InlineData("  1985-03-07  ", 1985, 3, 7)]
        public void KnownShapes_AreReadAsDayMonthYear_NotMonthDay(string text, int year, int month, int day)
        {
            Assert.Equal(new DateTime(year, month, day), BirthDateParser.Parse(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("nepoznato")]
        [InlineData("31.02.1985.")]
        [InlineData("1985")]
        public void EmptyOrUnreadable_GivesUnknown_InsteadOfAnError(string? text)
        {
            Assert.Equal(BirthDateParser.Unknown, BirthDateParser.Parse(text));
        }

        [Fact]
        public void TheResultDoesNotDependOnTheRegionalSettingsOfThePc()
        {
            var original = Thread.CurrentThread.CurrentCulture;
            try
            {
                foreach (var culture in new[] { "en-US", "sr-Latn-RS", "de-DE" })
                {
                    Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo(culture);
                    Assert.Equal(new DateTime(1985, 3, 7), BirthDateParser.Parse("07.03.1985."));
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }
    }

    public class PrintFailureMessageTests
    {
        [Fact]
        public void NoPermissionToWrite_SaysSo()
        {
            var text = ErrorHandler.DescribePrintFailure(new UnauthorizedAccessException());
            Assert.Contains("nema pravo", text);
        }

        [Fact]
        public void NoProgramToOpenThePdf_SaysTheDocumentWasMadeButCannotBeOpened()
        {
            var text = ErrorHandler.DescribePrintFailure(new Win32Exception("no association"));
            Assert.Contains("napravljen", text);
            Assert.Contains("PDF", text);
        }

        [Fact]
        public void MissingFont_IsNotReportedAsAFileInUse()
        {
            var text = ErrorHandler.DescribePrintFailure(new FileNotFoundException());
            Assert.Contains("Nedostaje fajl", text);
        }

        [Fact]
        public void FileInUse_SuggestsClosingItInTheOtherProgram()
        {
            var text = ErrorHandler.DescribePrintFailure(new IOException("in use"));
            Assert.Contains("otvoren u drugom programu", text);
        }

        [Fact]
        public void AnythingElse_StillGetsAPlainMessage_WithoutTechnicalText()
        {
            var text = ErrorHandler.DescribePrintFailure(new InvalidOperationException("secret internals"));
            Assert.DoesNotContain("secret internals", text);
            Assert.Contains("nije mogao da se napravi", text);
        }
    }
}
