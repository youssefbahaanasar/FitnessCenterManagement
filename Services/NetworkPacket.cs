namespace FitnessCenterManagement.Services;

public sealed record NetworkPacket(
    string Type,
    string? Phone = null,
    string? Status = null,
    string? Details = null,
    string? MemberName = null,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    WorkoutPlanInfo[]? WorkoutPlans = null);

public sealed record WorkoutPlanInfo(string Title, string Details, string TrainerName, DateTime StartDate, DateTime EndDate);
