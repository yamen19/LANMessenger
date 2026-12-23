using System.Collections.ObjectModel;
using LANMessenger.Client.Services;
using LANMessenger.Shared.DTOs;

namespace LANMessenger.Client;

public partial class MainPage : ContentPage, IQueryAttributable
{
    private const string ServerBaseUrl = "http://localhost:5215";
    private readonly AuthApiService _authApiService = new(ServerBaseUrl);
    private readonly SignalRService _signalRService = new();
    private readonly ObservableCollection<MessageItem> _messages = new();
    private readonly ObservableCollection<RecipientOption> _recipientOptions = new();
    private RecipientOption? _allUsersOption;
    private AuthResponse? _authResponse;
    private bool _isConnecting;

    public MainPage()
    {
        InitializeComponent();
        MessagesList.ItemsSource = _messages;
        RecipientPicker.ItemsSource = _recipientOptions;
        _allUsersOption = new RecipientOption(null, "الجميع (محادثة عامة)");
        _recipientOptions.Add(_allUsersOption);
        RecipientPicker.SelectedItem = _allUsersOption;
        _signalRService.MessageReceived += OnMessageReceived;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("AuthResponse", out var value) ||
            value is not AuthResponse authResponse ||
            string.IsNullOrWhiteSpace(authResponse.AccessToken))
        {
            throw new InvalidOperationException(
                "A valid login response is required to open the chat.");
        }

        _authResponse = authResponse;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_isConnecting || _signalRService.IsConnected)
            return;

        if (_authResponse is null)
        {
            await DisplayAlertAsync(
                "تسجيل الدخول مطلوب",
                "سجّل الدخول قبل فتح المحادثة.",
                "موافق");
            await Shell.Current.GoToAsync("//AuthPage");
            return;
        }

        _isConnecting = true;
        StatusLabel.Text = $"جاري الاتصال باسم {_authResponse.Username}...";
        try
        {
            await _signalRService.ConnectAsync(
                $"{ServerBaseUrl}/chatHub",
                _authResponse.AccessToken);
            StatusLabel.Text = $"متصل باسم {_authResponse.Username}";
            await LoadRecipientsAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = "تعذّر الاتصال بالخادم";
            await DisplayAlertAsync("تعذّر الاتصال", ex.Message, "موافق");
        }
        finally
        {
            _isConnecting = false;
        }
    }

    protected override async void OnDisappearing()
    {
        await _signalRService.DisconnectAsync();
        base.OnDisappearing();
    }

    private async Task LoadRecipientsAsync()
    {
        if (_authResponse is null)
            throw new InvalidOperationException("Authenticated user information is missing.");

        var users = await _authApiService.GetUsersAsync(_authResponse.AccessToken);
        _recipientOptions.Clear();
        _recipientOptions.Add(_allUsersOption!);
        foreach (var user in users)
        {
            _recipientOptions.Add(new RecipientOption(
                user.Id,
                $"{user.DisplayName} (@{user.Username})"));
        }

        RecipientPicker.SelectedItem = _allUsersOption;
    }

    private async void LogoutButton_Clicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//AuthPage");
    }

    private async void SendButton_Clicked(
        object? sender, EventArgs e)
    {
        string content = MessageEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(content))
            return;

        try
        {
            if (RecipientPicker.SelectedItem is RecipientOption { UserId: Guid recipientUserId })
            {
                await _signalRService.SendPrivateMessageAsync(
                    recipientUserId,
                    content);
            }
            else
            {
                await _signalRService.SendMessageAsync(content);
            }

            MessageEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("خطأ في الإرسال", ex.Message, "موافق");
        }
    }

    private void OnMessageReceived(MessageDto message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var isMine = message.SenderUserId == _authResponse?.UserId;
            _messages.Add(new MessageItem
            {
                Sender = isMine ? "أنا" : message.SenderUsername,
                Content = message.Content,
                Time = message.SentAtUtc.ToLocalTime()
                    .ToString("HH:mm:ss"),
                IsMine = isMine,
                IsPrivate = message.IsPrivate,
                PrivateLabel = message.IsPrivate
                    ? isMine
                        ? $"خاص إلى @{message.RecipientUsername}"
                        : "رسالة خاصة إليك"
                    : string.Empty
            });
        });
    }
}

public sealed record RecipientOption(Guid? UserId, string Title)
{
    public override string ToString() => Title;
}

public class MessageItem
{
    public string Sender { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public bool IsMine { get; set; }

    public bool IsPrivate { get; set; }

    public string PrivateLabel { get; set; } = string.Empty;
}