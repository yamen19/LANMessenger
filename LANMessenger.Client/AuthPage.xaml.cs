using LANMessenger.Client.Services;
using LANMessenger.Shared.DTOs;

namespace LANMessenger.Client;

public partial class AuthPage : ContentPage
{
    private const string ServerBaseUrl = "http://localhost:5215";
    private readonly AuthApiService _authApiService = new(ServerBaseUrl);
    private bool _isRegisterMode;
    private bool _isSubmitting;

    public AuthPage()
    {
        InitializeComponent();
    }

    private void ModeButton_Clicked(object? sender, EventArgs e)
    {
        _isRegisterMode = !_isRegisterMode;
        DisplayNameEntry.IsVisible = _isRegisterMode;
        ModeLabel.Text = _isRegisterMode ? "إنشاء حساب" : "تسجيل الدخول";
        SubmitButton.Text = _isRegisterMode ? "إنشاء الحساب" : "تسجيل الدخول";
        ModeButton.Text = _isRegisterMode
            ? "لديك حساب؟ سجّل الدخول"
            : "ليس لديك حساب؟ أنشئ حسابًا";
        PasswordEntry.Placeholder = _isRegisterMode
            ? "كلمة المرور (12 حرفًا على الأقل)"
            : "كلمة المرور";
        StatusLabel.Text = string.Empty;
    }

    private async void SubmitButton_Clicked(object? sender, EventArgs e)
    {
        if (_isSubmitting)
            return;

        _isSubmitting = true;
        SubmitButton.IsEnabled = false;
        ModeButton.IsEnabled = false;

        try
        {
            var username = UsernameEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            if (_isRegisterMode)
            {
                var displayName = DisplayNameEntry.Text?.Trim();
                await _authApiService.RegisterAsync(new RegisterRequest
                {
                    Username = username,
                    DisplayName = string.IsNullOrWhiteSpace(displayName)
                        ? username
                        : displayName,
                    Password = password
                });

                _isRegisterMode = false;
                DisplayNameEntry.IsVisible = false;
                ModeLabel.Text = "تسجيل الدخول";
                SubmitButton.Text = "تسجيل الدخول";
                ModeButton.Text = "ليس لديك حساب؟ أنشئ حسابًا";
                PasswordEntry.Text = string.Empty;
                PasswordEntry.Placeholder = "كلمة المرور";
                StatusLabel.Text = "تم إنشاء الحساب. سجّل الدخول للمتابعة.";
                return;
            }

            StatusLabel.Text = "جاري تسجيل الدخول...";
            var authResponse = await _authApiService.LoginAsync(username, password);
            await Shell.Current.GoToAsync(
                nameof(MainPage),
                new Dictionary<string, object>
                {
                    ["AuthResponse"] = authResponse
                });
        }
        catch (HttpRequestException ex) when (ex.StatusCode.HasValue)
        {
            StatusLabel.Text = string.Empty;
            await DisplayAlertAsync("تعذّر إكمال الطلب", ex.Message, "موافق");
        }
        catch (Exception ex)
        {
            StatusLabel.Text = string.Empty;
            await DisplayAlertAsync("تعذّر الاتصال بالخادم", ex.Message, "موافق");
        }
        finally
        {
            _isSubmitting = false;
            SubmitButton.IsEnabled = true;
            ModeButton.IsEnabled = true;
        }
    }
}
