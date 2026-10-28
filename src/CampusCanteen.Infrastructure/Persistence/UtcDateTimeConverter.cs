using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusCanteen.Infrastructure.Persistence;

/// <summary>Stores <see cref="DateTime"/> as is and reads it back as UTC (SQLite has no time-zone kind).</summary>
public sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
