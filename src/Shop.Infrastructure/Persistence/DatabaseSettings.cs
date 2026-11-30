using System.ComponentModel.DataAnnotations;

namespace Shop.Infrastructure.Persistence;

public class DatabaseSettings
{
    public const string SectionName = "Database";

    [Required]
    public string ConnectionString { get; init; } = String.Empty;
}