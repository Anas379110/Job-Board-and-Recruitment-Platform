using System.ComponentModel.DataAnnotations;

namespace JobBoard.Api;

public enum UserRole { Candidate, Employer }
public enum JobType { FullTime, PartTime, Contract, Remote }
public enum ApplicationStatus { Submitted, Reviewing, Interview, Offer, Rejected, Closed }

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(320)] public string Email { get; set; } = "";
    [MaxLength(200)] public string PasswordHash { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Job
{
    public NpgsqlTypes.NpgsqlTsVector? SearchVector { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployerId { get; set; }
    public User? Employer { get; set; }
    [MaxLength(160)] public string Title { get; set; } = "";
    [MaxLength(160)] public string Company { get; set; } = "";
    [MaxLength(160)] public string Location { get; set; } = "";
    public JobType Type { get; set; } = JobType.FullTime;
    [MaxLength(8000)] public string Description { get; set; } = "";
    [MaxLength(4000)] public string Requirements { get; set; } = "";
    public int? SalaryMin { get; set; }
    public int? SalaryMax { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = "USD";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Application> Applications { get; set; } = new();
}

public class Application
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public Job? Job { get; set; }
    public Guid CandidateId { get; set; }
    public User? Candidate { get; set; }
    [MaxLength(4000)] public string CoverLetter { get; set; } = "";
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record RegisterRequest([property: Required, EmailAddress, MaxLength(320)] string Email,
    [property: Required, MinLength(8), MaxLength(100)] string Password,
    [property: Required, MinLength(2), MaxLength(120)] string Name,
    [property: Required] UserRole Role);
public record LoginRequest([property: Required, EmailAddress] string Email, [property: Required] string Password);
public record AuthResponse(string Token, Guid Id, string Name, string Role);
public record JobRequest([property: Required, MinLength(3), MaxLength(160)] string Title,
    [property: Required, MaxLength(160)] string Company,
    [property: Required, MaxLength(160)] string Location,
    JobType Type,
    [property: Required, MinLength(20), MaxLength(8000)] string Description,
    [property: MaxLength(4000)] string? Requirements,
    [property: Range(0, 10000000)] int? SalaryMin,
    [property: Range(0, 10000000)] int? SalaryMax,
    [property: MaxLength(8)] string? Currency);
public record JobDto(Guid Id, string Title, string Company, string Location, string Type,
    string Description, string? Requirements, int? SalaryMin, int? SalaryMax, string Currency, DateTime CreatedAt, int Applications);
public record JobListResponse(int Total, int Page, int PageSize, List<JobDto> Jobs);
public record ApplyRequest([property: Required, MinLength(10), MaxLength(4000)] string CoverLetter);
public record ApplicationDto(Guid Id, Guid JobId, string JobTitle, string Company, string CandidateName, string CoverLetter, string Status, DateTime CreatedAt);
public record StatusRequest([property: Required] ApplicationStatus Status);
