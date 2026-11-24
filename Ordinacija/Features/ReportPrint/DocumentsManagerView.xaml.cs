using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.Doctors.Service;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.ReportPrint.Repository.Implementation;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Data.SqlClient;
using Ordinacija.Helpers;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ordinacija.Features.ReportPrint
{
    /// <summary>
    /// Interaction logic for DocumentsManagerView.xaml
    /// </summary>
    public partial class DocumentsManagerView : Window, INotifyPropertyChanged
    {
        // The text as the program made it for the chosen document, to tell whether the user has changed it since.
        private string _generatedText = string.Empty;

        private string _formText = string.Empty;
        public string FormText
        {
            get => _formText;
            set
            {
                if (_formText != value)
                {
                    _formText = value;
                    OnPropertyChanged();
                }
            }
        }
        public ObservableCollection<Doctor> Doctors { get; } = new();
        public List<string> DocumentTypes { get; }

        private readonly PdfPrintService _pdfPrintService;
        private readonly IDoctorService _doctorService;

        private readonly Patient _patient;
        private string _currentlySelectedDoctorId = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public DocumentsManagerView(
            IDoctorService doctorService,
            Patient patient)
        {
            InitializeComponent();

            _doctorService = doctorService;
            _pdfPrintService = new PdfPrintService();
            _patient = patient;

            DocumentTypes = GetFileTypeOptions();

            InitializeAsync();

            DataContext = this;
        }

        private async void InitializeAsync()
        {
            try
            {
                var doctors = await _doctorService.GetAllDoctors();

                foreach (var doctor in doctors)
                    Doctors.Add(doctor);
            }
            catch (SqlException ex)
            {
                ErrorHandler.ShowDatabaseError(ex);
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            SaveButton.IsEnabled = false;

            var selectedFileTypeOption = DocumentTypesComboBox.Text;

            if (selectedFileTypeOption.Equals(""))
            {
                SaveButton.IsEnabled = true;
                return;
            }

            try
            {
                switch(selectedFileTypeOption)
                {
                    case DocumentTexts.DoctorsExemptionType:
                        _pdfPrintService.PrintDoctorsExemption(FormText);
                        break;
                    case DocumentTexts.PreSchoolType:
                        _pdfPrintService.PrintPreSchoolApproval(FormText);
                        break;
                    case DocumentTexts.AllergyType:
                        _pdfPrintService.PrintAlergyConfirmation(FormText);
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.ShowPrintError(ex);
            }
            finally
            {
                // The button must come back even when the printout failed.
                SaveButton.IsEnabled = true;
            }
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is Doctor selectedDoctor)
            {
                _currentlySelectedDoctorId = selectedDoctor.Id;

                // The doctor is chosen after the document type: put the name into the text that is already
                // there. Only when the user has not typed in it, so nothing they wrote is overwritten.
                if (DocumentTypesComboBox.SelectedItem is string documentType && FormText == _generatedText)
                {
                    FormText = _generatedText = BuildText(documentType);
                }
            }
        }

        private string GetDoctorFullNameById(string doctoId)
        {
            // No doctor chosen yet (or none matches): an empty name, never an error.
            return Doctors.FirstOrDefault(d => d.Id.Equals(doctoId))?.FullName ?? string.Empty;
        }

        private void ComboBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private List<string> GetFileTypeOptions()
        {
            return new List<string>()
            {
                DocumentTexts.DoctorsExemptionType,
                DocumentTexts.PreSchoolType,
                DocumentTexts.AllergyType
            };
        }

        private void DocumentTypesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is string documentType)
            {
                FormText = _generatedText = BuildText(documentType);
            }
        }

        private string BuildText(string documentType)
        {
            var doctorName = GetDoctorFullNameById(_currentlySelectedDoctorId);
            return DocumentTexts.For(documentType, _patient.FullName, _patient.DateOfBirth, doctorName) ?? FormText;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
