using System;
using System.Threading.Tasks;
using System.Windows;

namespace hh_analysis_frontend;

public partial class LoginWindow : Window
{
    private readonly AuthService _authService;

    public AuthSession? Session { get; private set; }

    public LoginWindow(AuthService authService, string? defaultEmail = null)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));

        InitializeComponent();

        if (!string.IsNullOrWhiteSpace(defaultEmail))
        {
            EmailTextBox.Text = defaultEmail;
            EmailTextBox.SelectAll();
        }

        Loaded += (_, _) => EmailTextBox.Focus();
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            var (email, password) = ReadCredentials();
            var session = await _authService.LoginAsync(email, password);

            Session = session;
            DialogResult = true;
            Close();
        });
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            var (email, password) = ReadCredentials();

            _ = await _authService.RegisterAsync(email, password);

            var session = await _authService.LoginAsync(email, password);
            Session = session;
            DialogResult = true;
            Close();
        });
    }

    private (string email, string password) ReadCredentials()
    {
        var email = (EmailTextBox.Text ?? string.Empty).Trim();
        var password = PasswordBox.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Password is required.");
        }

        return (email, password);
    }

    private async Task RunAsync(Func<Task> action)
    {
        SetBusy(true);
        ErrorTextBlock.Text = string.Empty;

        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ErrorTextBlock.Text = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool isBusy)
    {
        EmailTextBox.IsEnabled = !isBusy;
        PasswordBox.IsEnabled = !isBusy;
        LoginButton.IsEnabled = !isBusy;
        RegisterButton.IsEnabled = !isBusy;
    }
}


