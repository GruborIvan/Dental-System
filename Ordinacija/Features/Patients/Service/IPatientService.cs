using Ordinacija.Features.Patients.Models;

namespace Ordinacija.Features.Patients.Service
{
    public interface IPatientService
    {
        Task<IEnumerable<Patient>> GetAllPatients();

        /// <summary>
        /// Reads the patients from the database again and keeps those whose name matches the typed words.
        /// An empty query returns everyone.
        /// </summary>
        Task<IReadOnlyList<Patient>> SearchPatients(string? query);
        Task CreateNewPatient(Patient patient);
        Task UpdateExistingPatient(Patient patient);
    }
}
