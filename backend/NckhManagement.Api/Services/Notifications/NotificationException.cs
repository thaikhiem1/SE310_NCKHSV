namespace NckhManagement.Api.Services.Notifications;

public sealed class NotificationException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
