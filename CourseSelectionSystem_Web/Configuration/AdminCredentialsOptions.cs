namespace CourseSelectionSystem.Web.Configuration;

public sealed class AdminCredentialsOptions
{
    public const string SectionName = "AdminCredentials";

    public string SystemAdminPassword { get; init; } = string.Empty;

    public string CollegeAdminPassword { get; init; } = string.Empty;
}
