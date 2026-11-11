using CommunityToolkit.Mvvm.Input;
using Ordinacija.Features.Common;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.MedicalReports.Service;
using Ordinacija.Features.Patients.Models;
using System.Windows.Input;

namespace Ordinacija.Features.MedicalReports
{
    /// <summary>
    /// The read-only "Prethodni nalazi" panel next to the report form: the patient's name and date of birth
    /// and their earlier reports, newest first, one at a time.
    /// </summary>
    public class PreviousReportsViewModel : BaseViewModel
    {
        private readonly IMedicalReportService _medicalReportService;
        private readonly Patient _patient;
        private readonly string? _excludedReportId;

        private List<MedicalReport> _reports = new();
        private int _index;
        private bool _hasLoaded;

        public PreviousReportsViewModel(
            IMedicalReportService medicalReportService,
            Patient patient,
            string? excludedReportId = null)
        {
            _medicalReportService = medicalReportService;
            _patient = patient;
            _excludedReportId = excludedReportId;

            PreviousCommand = new RelayCommand(MovePrevious, () => _index > 0);
            NextCommand = new RelayCommand(MoveNext, () => _index < _reports.Count - 1);
        }

        public string PatientName => _patient?.FullName ?? string.Empty;

        public string PatientInitials
        {
            get
            {
                static string First(string? text) =>
                    string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim()[0].ToString().ToUpperInvariant();

                return _patient == null ? string.Empty : First(_patient.FirstName) + First(_patient.LastName);
            }
        }
        public string PatientBirthDate => _patient == null ? string.Empty : $"{_patient.DateOfBirth:dd.MM.yyyy.}";

        public ICommand PreviousCommand { get; }
        public ICommand NextCommand { get; }

        public MedicalReport? Current => _index >= 0 && _index < _reports.Count ? _reports[_index] : null;
        public bool HasReports => _reports.Count > 0;
        public bool HasNoReports => _hasLoaded && _reports.Count == 0;
        public string PageText => $"Nalog {(_reports.Count == 0 ? 0 : _index + 1)} od {_reports.Count}";

        /// <summary>
        /// Reads the patient's reports from the database. When a report is being edited, that report is left out.
        /// If the read fails the exception goes to the caller and the list stays as it was.
        /// </summary>
        public async Task LoadAsync()
        {
            var reports = await _medicalReportService.GetMedicalReportsForPatient(_patient.AcSubject);

            _reports = reports
                .Where(report => _excludedReportId == null || report.ReportId != _excludedReportId)
                .OrderByDescending(report => report.DateOfReport)
                .ToList();
            _index = 0;
            _hasLoaded = true;

            RaiseAll();
        }

        private void MovePrevious()
        {
            if (_index > 0)
            {
                _index--;
                RaiseAll();
            }
        }

        private void MoveNext()
        {
            if (_index < _reports.Count - 1)
            {
                _index++;
                RaiseAll();
            }
        }

        private void RaiseAll()
        {
            OnPropertyChanged(nameof(Current));
            OnPropertyChanged(nameof(HasReports));
            OnPropertyChanged(nameof(HasNoReports));
            OnPropertyChanged(nameof(PageText));
            ((RelayCommand)PreviousCommand).NotifyCanExecuteChanged();
            ((RelayCommand)NextCommand).NotifyCanExecuteChanged();
        }
    }
}
