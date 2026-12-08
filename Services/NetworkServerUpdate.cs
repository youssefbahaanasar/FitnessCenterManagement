namespace FitnessCenterManagement.Services;

public sealed record NetworkServerUpdate(string Status, string Message, IReadOnlyList<string> Clients);
