using System.Globalization;

using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.AuditLogs;

public sealed record AuditLogQuery
{
    private const string MinutesFormat = "yyyy-MM-dd'T'HH:mm";
    private const string SecondsFormat = MinutesFormat + ":ss";

    private static readonly string[] LocalDateFormats =
    [
        MinutesFormat,
        SecondsFormat,
        SecondsFormat + ".f",
        SecondsFormat + ".ff",
        SecondsFormat + ".fff",
        SecondsFormat + ".ffff",
        SecondsFormat + ".fffff",
        SecondsFormat + ".ffffff",
        SecondsFormat + ".fffffff",
    ];

    public string? EntityName { get; init; }

    public int? EntityId { get; init; }

    public string? From { get; init; }

    public string? To { get; init; }

    public AuditEntityType ParseEntityName() => EntityName switch
    {
        nameof(AuditEntityType.Skill) => AuditEntityType.Skill,
        nameof(AuditEntityType.Tournament) => AuditEntityType.Tournament,
        _ => throw new ValidationException("El filtro 'entityName' debe ser Skill o Tournament."),
    };

    public int RequireEntityId() => EntityId ?? throw new ValidationException("El filtro 'entityId' es obligatorio.");

    public DateTime ParseFrom() => ParseLocalDate(From, "from");

    public DateTime ParseTo() => ParseLocalDate(To, "to");

    private static DateTime ParseLocalDate(string? value, string name)
    {
        if (DateTime.TryParseExact(value, LocalDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new ValidationException($"La fecha '{name}' debe tener formato ISO 8601 local sin zona ni desplazamiento.");
    }
}