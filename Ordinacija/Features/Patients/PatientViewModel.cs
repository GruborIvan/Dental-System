using Ordinacija.Features.Common;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.Patients.Service;
using Ordinacija.Helpers;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Ordinacija.Features.Patients
{
    public class PatientViewModel : BaseViewModel
    {
        private readonly IPatientService _patientService;
        private string _searchText = string.Empty;
        private string _appliedSearch = string.Empty;
        private bool _hasLoaded;

        public ObservableCollection<Patient> FilteredPatients { get; set; } = new();

        public ICommand LoadPatientsCommand { get; }
        public ICommand SearchCommand { get; }

        /// <summary>
        /// What the user typed. Nothing happens until Enter or "Pretraži".
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
            }
        }

        public bool HasNoResults => _hasLoaded && FilteredPatients.Count == 0;

        public PatientViewModel(IPatientService patientService)
        {
            _patientService = patientService;
            LoadPatientsCommand = new RelayCommand(LoadPatients);
            SearchCommand = new RelayCommand(Search);
            ErrorHandler.ObserveErrors(LoadPatients());
        }

        /// <summary>
        /// Runs the search that is currently shown again (used after a patient is added or edited).
        /// </summary>
        public async Task LoadPatients()
        {
            await Load(_appliedSearch);
        }

        private async Task Search()
        {
            await Load(SearchText);
        }

        private async Task Load(string search)
        {
            // If the read fails the exception goes to the caller and the list on screen stays as it was.
            var patients = await _patientService.SearchPatients(search);

            _appliedSearch = search;
            FilteredPatients.Clear();
            foreach (var patient in patients)
            {
                FilteredPatients.Add(patient);
            }

            _hasLoaded = true;
            OnPropertyChanged(nameof(HasNoResults));
        }
    }
}
