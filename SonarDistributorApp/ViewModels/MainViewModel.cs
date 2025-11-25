using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SonarDistributorApp.Services;

namespace SonarDistributorApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AuthService _authService;

    [ObservableProperty]
    private object? currentView;

    [ObservableProperty]
    private bool isAuthenticated;

    [ObservableProperty]
    private string? distributorName;

    [ObservableProperty]
    private string? userEmail;

    public MainViewModel(AuthService authService)
    {
        _authService = authService;
        IsAuthenticated = _authService.IsAuthenticated;
    }

    public void NavigateToView(object? view)
    {
        CurrentView = view;
        OnPropertyChanged(nameof(CurrentView));
    }

    [RelayCommand]
    private void Logout()
    {
        _authService.Logout();
        IsAuthenticated = false;
        DistributorName = null;
        UserEmail = null;
        CurrentView = null;
        
        // Trigger logout event
        LogoutRequested?.Invoke();
    }
    
    public event Action? LogoutRequested;
}

