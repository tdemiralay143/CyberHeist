namespace CyberHeist.Application.DTOs.Engine;

public sealed record TerminalEventDto(
    string Timestamp,
    string Severity,
    string Message);
