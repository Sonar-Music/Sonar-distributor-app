using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Services;

namespace SonarDistributorApp.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private readonly Action<string> _onLoginSuccess;

    [ObservableProperty]
    private string email = "distributorAccount@gmail.com";

    [ObservableProperty]
    private string password = "12345";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    public LoginViewModel(AuthService authService, Action<string> onLoginSuccess)
    {
        _authService = authService;
        _onLoginSuccess = onLoginSuccess;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Пожалуйста, введите email и пароль";
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var response = await _authService.LoginAsync(Email, Password);

            if (response.Success && response.Data != null)
            {
                // Clear any error messages before successful login
                ErrorMessage = null;
                _onLoginSuccess?.Invoke(Email);
            }
            else
            {
                // Show user-friendly error message
                var errorParts = new List<string>();

                if (!string.IsNullOrWhiteSpace(response.Message))
                {
                    // Filter out JSON-like messages
                    if (!response.Message.Contains("{") && !response.Message.Contains("HTTP"))
                    {
                        errorParts.Add(response.Message);
                    }
                }

                if (response.Errors != null && response.Errors.Any())
                {
                    // Filter out raw JSON from errors
                    var userFriendlyErrors = response.Errors
                        .Where(e => !string.IsNullOrWhiteSpace(e) &&
                                   !e.Contains("{") &&
                                   !e.Contains("}") &&
                                   !e.StartsWith("HTTP") &&
                                   !e.Contains("accessToken") &&
                                   !e.Contains("refreshToken"))
                        .ToList();

                    if (userFriendlyErrors.Any())
                    {
                        errorParts.AddRange(userFriendlyErrors);
                    }
                }

                if (errorParts.Any())
                {
                    ErrorMessage = string.Join(". ", errorParts);
                }
                else
                {
                    ErrorMessage = "Ошибка входа. Проверьте правильность email и пароля.";
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка подключения: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

