using System.IO;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using STBFlashTool.App.Models;
using STBFlashTool.App.Services;

namespace STBFlashTool.App;

public partial class ServiceJobWindow : Window
{
    private readonly ServiceJobRepository _repository;
    private readonly ObservableCollection<ServiceJob> _jobs = new();
    private Guid? _editingId;

    public ServiceJobWindow()
    {
        InitializeComponent();
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinsMediatama", "STBFlashTool", "data");
        _repository = new ServiceJobRepository(directory);
        JobsGrid.ItemsSource = _jobs;
        Loaded += async (_, _) => await RefreshJobsAsync();
        NewTicketNumber();
    }

    private void NewTicketNumber() => TicketBox.Text = $"STB-{DateTime.Now:yyyyMMdd-HHmmss}";

    private async Task RefreshJobsAsync()
    {
        var selectedId = _editingId;
        var items = await _repository.LoadAsync();
        _jobs.Clear();
        foreach (var item in items.OrderByDescending(x => x.CreatedAt)) _jobs.Add(item);
        if (selectedId.HasValue)
            JobsGrid.SelectedItem = _jobs.FirstOrDefault(x => x.Id == selectedId.Value);
        FormStatusText.Text = $"Total record: {_jobs.Count}. Penyimpanan lokal.";
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        _editingId = null;
        TicketBox.Clear(); CustomerBox.Clear(); PhoneBox.Clear(); SerialBox.Clear();
        DeviceBox.Text = "ZTE ZXV10 B860H"; SymptomBox.Clear(); DiagnosisBox.Clear();
        RepairBox.Clear(); NotesBox.Clear(); StatusBox.SelectedIndex = 0;
        NewTicketNumber();
        JobsGrid.SelectedItem = null;
        FormStatusText.Text = "Form baru. Isi data pelanggan dan perangkat.";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CustomerBox.Text) || string.IsNullOrWhiteSpace(SymptomBox.Text))
        {
            MessageBox.Show(this, "Nama pelanggan dan gejala kerusakan wajib diisi.", "Data belum lengkap",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var job = _editingId.HasValue
            ? _jobs.FirstOrDefault(x => x.Id == _editingId.Value)
            : null;
        if (job is null)
        {
            job = new ServiceJob { Id = Guid.NewGuid(), CreatedAt = DateTime.Now };
            _jobs.Add(job);
            _editingId = job.Id;
        }

        job.TicketNumber = string.IsNullOrWhiteSpace(TicketBox.Text) ? $"STB-{DateTime.Now:yyyyMMdd-HHmmss}" : TicketBox.Text.Trim();
        job.CustomerName = CustomerBox.Text.Trim();
        job.CustomerPhone = PhoneBox.Text.Trim();
        job.DeviceModel = DeviceBox.Text.Trim();
        job.SerialNumber = SerialBox.Text.Trim();
        job.ReportedSymptom = SymptomBox.Text.Trim();
        job.TechnicianDiagnosis = DiagnosisBox.Text.Trim();
        job.RepairAction = RepairBox.Text.Trim();
        job.Status = (StatusBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Received";
        job.Notes = NotesBox.Text.Trim();

        await _repository.SaveAsync(_jobs);
        await RefreshJobsAsync();
        FormStatusText.Text = $"Tersimpan: {job.TicketNumber}";
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (JobsGrid.SelectedItem is not ServiceJob selected) return;
        var answer = MessageBox.Show(this, $"Hapus tiket {selected.TicketNumber} milik {selected.CustomerName}?",
            "Konfirmasi hapus", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        _jobs.Remove(selected);
        await _repository.SaveAsync(_jobs);
        _editingId = null;
        New_Click(sender, e);
        await RefreshJobsAsync();
    }

    private void JobsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (JobsGrid.SelectedItem is not ServiceJob job) return;
        _editingId = job.Id;
        TicketBox.Text = job.TicketNumber;
        CustomerBox.Text = job.CustomerName;
        PhoneBox.Text = job.CustomerPhone;
        DeviceBox.Text = job.DeviceModel;
        SerialBox.Text = job.SerialNumber;
        SymptomBox.Text = job.ReportedSymptom;
        DiagnosisBox.Text = job.TechnicianDiagnosis;
        RepairBox.Text = job.RepairAction;
        NotesBox.Text = job.Notes;
        StatusBox.SelectedIndex = Math.Max(0, StatusBox.Items.Cast<ComboBoxItem>()
            .ToList().FindIndex(x => x.Content?.ToString() == job.Status));
        FormStatusText.Text = $"Memuat tiket {job.TicketNumber}. Klik Save Job untuk menyimpan perubahan.";
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshJobsAsync();
}