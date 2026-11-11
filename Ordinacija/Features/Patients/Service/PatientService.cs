using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.Patients.Repository;
using Ordinacija.Helpers;

namespace Ordinacija.Features.Patients.Service
{
    public class PatientService : IPatientService
    {
        private readonly IPatientRepository _patientRepository;

        public PatientService(IPatientRepository patientRepository)
        {
            _patientRepository = patientRepository;
        }

        public async Task CreateNewPatient(Patient patient)
        {
            await _patientRepository.InsertPatient(patient);
        }

        public async Task<IEnumerable<Patient>> GetAllPatients()
        {
            return await _patientRepository.GetAllPatients();
        }

        public async Task<IReadOnlyList<Patient>> SearchPatients(string? query)
        {
            // Always a fresh read, so patients added on other PCs are found. At the clinic's size
            // (under 1,000 patients) matching in code is instant and makes the diacritics rules exact.
            var patients = await _patientRepository.GetAllPatients();

            return patients
                .Where(patient => PatientNameMatcher.Matches(patient.FullName, query))
                .ToList();
        }

        public async Task UpdateExistingPatient(Patient patient)
        {
            await _patientRepository.UpdatePatient(patient);
        }
    }
}
