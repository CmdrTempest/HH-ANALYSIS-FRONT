using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Navigation;

namespace hh_analysis_frontend;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly JobOffersService _jobOffersService = new();

    private string _statusMessage = "Ready";
    private bool _isLoading;
    private JobOffer? _selectedOffer;
    private string _detailHtml = string.Empty;

    public ObservableCollection<JobOffer> JobOffers { get; } = new();

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }
    }

    public JobOffer? SelectedOffer
    {
        get => _selectedOffer;
        set
        {
            if (_selectedOffer != value)
            {
                _selectedOffer = value;
                DetailHtml = _selectedOffer?.Description ?? string.Empty;
                OnPropertyChanged();
            }
        }
    }

    public string DetailHtml
    {
        get => _detailHtml;
        set
        {
            if (_detailHtml != value)
            {
                _detailHtml = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }
    }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        Loaded += async (_, _) => await LoadJobOffersAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task LoadJobOffersAsync()
    {
        if (IsLoading)
        {
            return;
        }

        try
        {
            IsLoading = true;
            StatusMessage = "Loading job offers...";

            var offers = await _jobOffersService.GetJobOffersAsync();

            JobOffers.Clear();

            foreach (var offer in offers)
            {
                JobOffers.Add(offer);
            }

            StatusMessage = $"Loaded {JobOffers.Count} job offers";
            SelectedOffer = JobOffers.Count > 0 ? JobOffers[0] : null;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load job offers: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadJobOffersAsync();
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Unable to open link: {ex.Message}";
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}