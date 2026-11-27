using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.Doctors.Service;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.MedicalReports.Service;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Features.ReportPrint.Repository;
using Ordinacija.Features.ReportPrint.Repository.Implementation;
using System.Collections.ObjectModel;
using Microsoft.Data.SqlClient;
using Ordinacija.Helpers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace Ordinacija.Features.MedicalReports
{
    /// <summary>
    /// Interaction logic for AddNewMedicalReportView.xaml
    /// </summary>
    public partial class AddNewMedicalReportView : Window
    {
        private readonly IMedicalReportService _medicalReportService;
        private readonly IDoctorService _doctorService;
        private readonly ISchemaRepository _schemaRepository;
        private readonly Patient _patient;

        private bool _isEditMode;
        private string _baseline = string.Empty;
        private string _currentlySelectedDoctorId = string.Empty;
        private readonly MedicalReportsView _medicalReportsView;

        public MedicalReport CurrentMedicalReport { get; set; }
        public ObservableCollection<Doctor> Doctors { get; } = new();
        public string TitleText { get; }
        public string PatientHeaderText { get; }
        public PreviousReportsViewModel PreviousReports { get; }

        private bool _isPanelOpen;

        private const string _editMedicalReportTitle = "Izmena podataka o nalazu";
        private const string _addNewMedicalReportTitle = "Unos novog nalaza";

        public AddNewMedicalReportView(
            IMedicalReportService medicalReportService,
            IDoctorService doctorService,
            ISchemaRepository schemaRepository,
            MedicalReportsView medicalReportsView,
            Patient patient,
            bool isUltrasound,
            MedicalReport? medicalReport = null)
        {
            InitializeComponent();

            // The form cannot be minimized and left behind, it has to be closed.
            WindowButtons.DisableMinimize(this);

            _medicalReportService = medicalReportService;
            _doctorService = doctorService;
            _schemaRepository = schemaRepository;
            _patient = patient;

            _medicalReportsView = medicalReportsView;
            _isEditMode = medicalReport != null;

            FillUltraSoundSchema(isUltrasound);

            var pageTitle = _isEditMode ? _editMedicalReportTitle : _addNewMedicalReportTitle;

            this.Title = pageTitle;
            TitleText = pageTitle;
            PatientHeaderText = _patient == null
                ? string.Empty
                : $"{_patient.FullName} · Datum rođenja: {_patient.DateOfBirth:dd.MM.yyyy.}";

            // Work on a copy, so cancelling does not leave edited values in the reports list.
            CurrentMedicalReport = medicalReport?.Clone() ?? new MedicalReport { PatientId = _patient.AcSubject };

            // When a report is edited, the panel leaves that report out: it is the one in the form.
            PreviousReports = new PreviousReportsViewModel(_medicalReportService, _patient, medicalReport?.ReportId);

            DataContext = this;

            _baseline = CurrentSnapshot();

            SizeChanged += (s, e) => UpdatePanelContentWidth();

            Loaded += async (s, e) =>
            {
                try
                {
                    await InitializeAsync(medicalReport, isUltrasound);
                }
                catch (SqlException ex)
                {
                    ErrorHandler.ShowDatabaseError(ex);
                }
            };
        }

        private async Task InitializeAsync(MedicalReport? medicalReport, bool isUltraSound)
        {
            await LoadDoctors();
            SetComboBoxText(CurrentMedicalReport.DoctorId);

            if (medicalReport != null)
            {
                DatumNalazaDatePicker.SelectedDate = medicalReport.DateOfReport;
            }

            _baseline = CurrentSnapshot();
        }

        private string CurrentSnapshot() =>
            ChangeDetection.ForReport(CurrentMedicalReport, DoctorComboBox.Text, DatumNalazaDatePicker.SelectedDate);

        private bool HasUnsavedChanges()
        {
            InputHelper.CommitFocusedInput();
            return ChangeDetection.HasChanged(_baseline, CurrentSnapshot());
        }

        // The panel takes about 36% of the window: 0.5625 star next to the form's 1 star.
        private const double PanelStarWidth = 0.5625;
        private int _slideVersion;

        private void UpdatePanelContentWidth()
        {
            PanelContent.Width = Math.Max(300, ActualWidth * PanelStarWidth / (1 + PanelStarWidth));
        }

        /// <summary>
        /// Slides the panel in from the right (or out again) with an ease-out curve, like a phone screen:
        /// the column grows or shrinks smoothly and the form makes room.
        /// </summary>
        private void SlidePanel(bool open)
        {
            var version = ++_slideVersion;
            var target = new GridLength(open ? PanelStarWidth : 0, GridUnitType.Star);

            if (open)
            {
                UpdatePanelContentWidth();
                PreviousReportsPanel.Visibility = Visibility.Visible;
            }

            var animation = new GridLengthAnimation
            {
                To = target,
                Duration = TimeSpan.FromMilliseconds(open ? 420 : 320),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            animation.Completed += (s, e) =>
            {
                // A newer slide has taken over: leave the column to it.
                if (version != _slideVersion)
                    return;

                PanelColumn.BeginAnimation(ColumnDefinition.WidthProperty, null);
                PanelColumn.Width = target;

                if (!open)
                    PreviousReportsPanel.Visibility = Visibility.Collapsed;
            };

            PanelColumn.BeginAnimation(ColumnDefinition.WidthProperty, animation);
        }

        private async void PreviousReportsToggle_Click(object sender, RoutedEventArgs e)
        {
            await SetPanelOpen(!_isPanelOpen);
        }

        private async void ClosePanel_Click(object sender, RoutedEventArgs e)
        {
            await SetPanelOpen(false);
        }

        private async Task SetPanelOpen(bool open)
        {
            _isPanelOpen = open;

            PreviousReportsToggle.Content = open ? "Sakrij nalaze" : "Prethodni nalazi";
            SlidePanel(open);

            if (!open)
                return;

            try
            {
                await PreviousReports.LoadAsync();
            }
            catch (SqlException ex)
            {
                ErrorHandler.ShowDatabaseError(ex);
            }
        }

        private bool ConfirmClose()
        {
            if (!HasUnsavedChanges())
                return true;

            var result = MessageBox.Show(
                "Da li ste sigurni da želite da zatvorite stranicu bez čuvanja izmena?",
                "Confirm Exit",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            return result == MessageBoxResult.Yes;
        }

        private async void FillUltraSoundSchema(bool isUltraSound)
        {
            if (isUltraSound)
            {
                try
                {
                    CurrentMedicalReport = new MedicalReport();
                    Anamneza.Text = await _schemaRepository.GetTemplateSchemaByKey("UZ ABDOMENA I BUBREGA");

                    // The box was filled by the program, not typed in: hand the text to the report now, otherwise it
                    // would only reach it when the user clicked into the box, and an untouched template would be
                    // reported as "anamneza missing".
                    Anamneza.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
                    _baseline = CurrentSnapshot();
                }
                catch (SqlException ex)
                {
                    ErrorHandler.ShowDatabaseError(ex);
                }
            }
        }

        private async Task LoadDoctors()
        {
            var doctorsList = await _doctorService.GetAllDoctors();
            Doctors.Clear();
            foreach (var doctor in doctorsList)
            {
                Doctors.Add(doctor);
            }
        }

        // Set as soon as the data is in the database: from then on the form only closes, it never saves again.
        private bool _saved;

        private async void ConfirmCreateMedicalReportButton_Click(object sender, RoutedEventArgs e)
        {
            // Already saving (a second click, or Enter pressed twice): ignore.
            if (_saved || !ConfirmCreateMedicalReportButton.IsEnabled)
                return;

            if (!ValidateMedicalReportEntry())
                return;

            // A second click while the first save is still running must not save the report twice.
            ConfirmCreateMedicalReportButton.IsEnabled = false;
            try
            {
                await SaveAndClose();
            }
            finally
            {
                if (!_saved)
                    ConfirmCreateMedicalReportButton.IsEnabled = true;
            }
        }

        private async Task SaveAndClose()
        {
            _currentlySelectedDoctorId = GetDoctorIdForDoctorName(DoctorComboBox.Text);

            if (_currentlySelectedDoctorId == string.Empty)
                return;

            try
            {
                CurrentMedicalReport.DoctorId = _currentlySelectedDoctorId;
                CurrentMedicalReport.DateOfReport = DatumNalazaDatePicker.SelectedDate ?? DateTime.Now;

                if (_isEditMode)
                {
                    await _medicalReportService.UpdateMedicalReport(CurrentMedicalReport);
                }
                else
                {
                    await _medicalReportService.InsertMedicalReport(CurrentMedicalReport);
                }
            }
            catch (SqlException ex)
            {
                ErrorHandler.ShowDatabaseError(ex);
                return;
            }

            _saved = true;

            // The report is saved at this point. Whatever happens below (reload or printing fails),
            // the form must close, because confirming again would insert the same report twice.
            try
            {
                try
                {
                    await _medicalReportsView.MedicalReportViewModel.LoadMedicalReports();
                }
                catch (SqlException ex)
                {
                    ErrorHandler.ShowSavedButNotRefreshed(ex);
                }

                var shouldPrint = Dialog_DoYouWantToPrint();

                if (shouldPrint)
                {
                    // The report is already saved; a failed printout must say so instead of looking like a lost report.
                    try
                    {
                        var printPdfRepositor = new PdfPrintService();
                        CurrentMedicalReport.DoctorName = DoctorComboBox.Text;
                        printPdfRepositor.PrintMedicalReport(CurrentMedicalReport, _patient);
                    }
                    catch (Exception ex)
                    {
                        ErrorHandler.ShowPrintError(ex);
                    }
                }
            }
            finally
            {
                this.Close();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (ConfirmClose())
                this.Close();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is Doctor selectedDoctor)
            {
                _currentlySelectedDoctorId = selectedDoctor.Id;
            }
        }

        private void ComboBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = true;
        }

        public void SetComboBoxText(string doctorId)
        {
            var comboBox = FindName("DoctorComboBox") as ComboBox;
            if (comboBox != null)
            {
                comboBox.SelectedValue = doctorId;
            }
        }

        public bool ValidateMedicalReportEntry()
        {
            InputHelper.CommitFocusedInput();

            string errorMessage = string.Empty;

            if (string.IsNullOrEmpty(CurrentMedicalReport.Anamneza))
                errorMessage += "Obavezno je uneti anamnezu i fizikalni nalaz.\n";

            if (string.IsNullOrEmpty(CurrentMedicalReport.DG))
                errorMessage += "Obavezno je uneti dijagnozu.\n";

            if (string.IsNullOrEmpty(CurrentMedicalReport.TH))
                errorMessage += "Obavezno je uneti terapiju.\n";

            if (string.IsNullOrEmpty(CurrentMedicalReport.Control))
                errorMessage += "Obavezno je uneti kontrolu.\n";

            if (errorMessage != string.Empty)
            {
                MessageBox.Show(
                $"Potrebno je popuniti sva obavezna polja! \n {errorMessage}",
                "Nepotpun unos",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

                return false;
            }

            // Dijagnoza, Terapija and Kontrola are limited to 2000 characters (the database columns are widened by alter-nalaz-text-length.sql).
            var tooLong = MedicalReportLimits.FindTooLongFields(CurrentMedicalReport);
            if (tooLong.Count > 0)
            {
                MessageBox.Show(
                    MedicalReportLimits.Describe(tooLong),
                    "Predugačak unos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        private bool Dialog_DoYouWantToPrint()
        {
            var messageBoxResult = MessageBox.Show(
                "Nalaz je uspešno sačuvan! Da li želite odmah da ga odštampate?",
                "Kreiran novi nalaz",
                MessageBoxButton.YesNo,     
                MessageBoxImage.Question
            );

            return messageBoxResult == MessageBoxResult.Yes;
        }

        private string GetDoctorIdForDoctorName(string doctorName)
        {
            var doctor = Doctors.Where(d => d.FullName.Equals(doctorName)).FirstOrDefault();

            if (doctor == null)
            {
                MessageBox.Show(
                $"Niste popunili polje lekara.",
                "Nepotpun unos",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

                return string.Empty;
            }
            else
            {
                return doctor.Id;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (ConfirmClose())
                this.Close();
        }
    }
}
