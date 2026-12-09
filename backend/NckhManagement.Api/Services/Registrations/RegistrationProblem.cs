namespace NckhManagement.Api.Services.Registrations;

public sealed class RegistrationProblem : Exception
{
    public int Status { get; }
    public Dictionary<string, string[]>? Errors { get; }

    public RegistrationProblem(int status, string message, Dictionary<string, string[]>? errors = null)
        : base(message) { Status = status; Errors = errors; }
}
