using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.Models;

public class AdventureBestRecord
{
    public int Id { get; set; }

    public int AdventureId { get; set; }

    [Required, StringLength(120)]
    public string PlayerKey { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int HighestLevel { get; set; } = 1;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Adventure Adventure { get; set; } = null!;
}
