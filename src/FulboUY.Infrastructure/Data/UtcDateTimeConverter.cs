using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FulboUY.Infrastructure.Data;

/// <summary>
/// SQL Server datetime2 does not store the kind of a date. Without this, dates come back as
/// Unspecified, the API sends them without "Z", and browsers read UTC as local time.
/// </summary>
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
