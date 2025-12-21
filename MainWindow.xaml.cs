using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;

namespace hh_analysis_frontend;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly ApiClient _apiClient = new();
    private readonly AuthService _authService;
    private readonly JobOffersService _jobOffersService;
    private AuthSession? _authSession;

    private string _statusMessage = "Ready";
    private bool _isLoading;
    private JobOffer? _selectedOffer;
    private string _detailHtml = string.Empty;
    private string _apiBaseUrl = ApiBaseUrlStore.DefaultBaseUrl;

    public ObservableCollection<JobOffer> JobOffers { get; } = new();

    public bool IsAuthenticated => _authSession != null;

    public string AuthDisplay => _authSession == null ? "Not logged in" : _authSession.Email;

    public string AuthButtonText => IsAuthenticated ? "Logout" : "Login";

    public string ApiBaseUrl
    {
        get => _apiBaseUrl;
        set
        {
            if (_apiBaseUrl != value)
            {
                _apiBaseUrl = value;
                OnPropertyChanged();
            }
        }
    }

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

        ApiBaseUrl = ApiBaseUrlStore.Load();
        _apiClient.SetBaseUrl(ApiBaseUrl);

        _authSession = AuthSessionStore.Load();
        _apiClient.SetSession(_authSession);

        _authService = new AuthService(_apiClient);
        _jobOffersService = new JobOffersService(_apiClient);

        NotifyAuthChanged();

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
            ApplyOffers(offers);
        }
        catch (ApiAuthException)
        {
            StatusMessage = "Login required";

            if (TryPromptLogin())
            {
                try
                {
                    StatusMessage = "Loading job offers...";
                    var offers = await _jobOffersService.GetJobOffersAsync();
                    ApplyOffers(offers);
                }
                catch (Exception ex)
                {
                    StatusMessage = $"Failed to load job offers: {ex.Message}";
                }
            }
            else
            {
                StatusMessage = "Login cancelled";
            }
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

    private void ApiBaseUrlTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyApiBaseUrl();
            e.Handled = true;
        }
    }

    private async void ApplyApiBaseUrl_Click(object sender, RoutedEventArgs e)
    {
        if (ApplyApiBaseUrl())
        {
            await LoadJobOffersAsync();
        }
    }

    private async void ResetApiBaseUrl_Click(object sender, RoutedEventArgs e)
    {
        ApiBaseUrl = ApiBaseUrlStore.DefaultBaseUrl;
        _apiClient.SetBaseUrl(ApiBaseUrl);
        ApiBaseUrlStore.Save(ApiBaseUrl, out _);

        StatusMessage = $"API base URL reset to {ApiBaseUrl}";
        await LoadJobOffersAsync();
    }

    private bool ApplyApiBaseUrl()
    {
        if (!ApiBaseUrlStore.TryNormalize(ApiBaseUrl, out var normalized, out var error))
        {
            StatusMessage = $"Invalid API base URL: {error}";
            return false;
        }

        if (!ApiBaseUrlStore.Save(normalized, out var saveError))
        {
            StatusMessage = $"Failed to save API base URL: {saveError}";
            return false;
        }

        ApiBaseUrl = normalized;
        _apiClient.SetBaseUrl(ApiBaseUrl);
        StatusMessage = $"API base URL set to {ApiBaseUrl}";
        return true;
    }

    private async void AuthButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsAuthenticated)
        {
            SetAuthSession(null);
            StatusMessage = "Logged out";
            return;
        }

        if (TryPromptLogin())
        {
            StatusMessage = $"Logged in as {AuthDisplay}";
            await LoadJobOffersAsync();
        }
    }

    private void ApplyOffers(System.Collections.Generic.IReadOnlyList<JobOffer> offers)
    {
        JobOffers.Clear();

        foreach (var offer in offers)
        {
            JobOffers.Add(offer);
        }

        StatusMessage = $"Loaded {JobOffers.Count} job offers";
        SelectedOffer = JobOffers.Count > 0 ? JobOffers[0] : null;
    }

    private bool TryPromptLogin()
    {
        var window = new LoginWindow(_authService, _authSession?.Email)
        {
            Owner = this
        };

        var ok = window.ShowDialog() == true;
        if (!ok || window.Session == null)
        {
            return false;
        }

        SetAuthSession(window.Session);
        return true;
    }

    private void SetAuthSession(AuthSession? session)
    {
        _authSession = session;
        _apiClient.SetSession(session);

        if (session == null)
        {
            AuthSessionStore.Clear();
        }
        else
        {
            _ = AuthSessionStore.Save(session, out _);
        }

        NotifyAuthChanged();
    }

    private void NotifyAuthChanged()
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(AuthDisplay));
        OnPropertyChanged(nameof(AuthButtonText));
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