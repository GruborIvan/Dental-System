namespace Ordinacija.Features.ReportPrint
{
    /// <summary>
    /// Fills the document templates in Constants with the data of the patient and the doctor.
    /// Every document ends with the doctor's name as the signature.
    /// </summary>
    public static class DocumentTexts
    {
        public const string DoctorsExemptionType = "Lekarska potvrda";
        public const string PreSchoolType = "Potvrda za predskolsku ustanovu";
        public const string AllergyType = "Preporuke za ishranu - Alergije";

        private const string BlankLine = "________________";
        private const string SignatureIndent = "            ";

        /// <summary>The text of the chosen document, or null for a document type that is not known.</summary>
        public static string? For(string documentType, string patientFullName, DateTime patientDateOfBirth, string? doctorFullName) =>
            documentType switch
            {
                DoctorsExemptionType => Exemption(patientFullName, doctorFullName),
                PreSchoolType => PreSchool(patientFullName, patientDateOfBirth, doctorFullName),
                AllergyType => Allergy(patientFullName, doctorFullName),
                _ => null
            };

        public static string Exemption(string patientFullName, string? doctorFullName) =>
            WithSignature(string.Format(Constants.DOCTORS_EXEMPTION, patientFullName), doctorFullName);

        public static string PreSchool(string patientFullName, DateTime dateOfBirth, string? doctorFullName) =>
            WithSignature(
                string.Format(Constants.PRE_SCHOOL_APPROVAL, patientFullName, dateOfBirth.ToString("dd.MM.yyyy.")),
                doctorFullName);

        /// <summary>
        /// The doctor is optional: when none is chosen yet the line stays blank, so the document can still be
        /// printed and signed by hand.
        /// </summary>
        public static string Allergy(string patientFullName, string? doctorFullName) =>
            string.Format(Constants.ALERGY_CONFIRMATION, patientFullName, DoctorOrBlank(doctorFullName));

        private static string WithSignature(string text, string? doctorFullName) =>
            text.TrimEnd() + "\n" + SignatureIndent + DoctorOrBlank(doctorFullName) + "\n";

        private static string DoctorOrBlank(string? doctorFullName) =>
            string.IsNullOrWhiteSpace(doctorFullName) ? BlankLine : doctorFullName;
    }
}
