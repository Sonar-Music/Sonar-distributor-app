using System;

namespace SonarDistributorApp.Services;

public class NotificationService
{
    public event Action<string, NotificationType>? NotificationRaised;

    public void ShowError(string message)
    {
        NotificationRaised?.Invoke(message, NotificationType.Error);
    }

    public void ShowSuccess(string message)
    {
        NotificationRaised?.Invoke(message, NotificationType.Success);
    }

    public void ShowInfo(string message)
    {
        NotificationRaised?.Invoke(message, NotificationType.Info);
    }

    public void ShowWarning(string message)
    {
        NotificationRaised?.Invoke(message, NotificationType.Warning);
    }
}

public enum NotificationType
{
    Error,
    Success,
    Info,
    Warning
}

