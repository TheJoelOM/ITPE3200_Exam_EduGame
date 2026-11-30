using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.Models;

/// <summary>
/// The best level a player has reached in an adventure.
/// </summary>
public class AdventureBestRecord
{
    public int Id { get; set; }

    public int AdventureId { get; set; }

    [Required, StringLength(120)]
    // "user:<id>" for signed-in users, "guest:<cookie id>" for guests.
    public string PlayerKey { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int HighestLevel { get; set; } = 1;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Adventure Adventure { get; set; } = null!;
}
