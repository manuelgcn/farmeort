namespace FarmeORT.Models;

public sealed record ErrorResponse(int Status, string Error, string Message, IReadOnlyList<string> Details);