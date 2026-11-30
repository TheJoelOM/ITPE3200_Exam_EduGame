using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.Models;

/// <summary>
/// A group of questions. Can be private (has an owner) or shared (used by the standard adventure).
/// </summary>
public class Subject
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    // Shared subjects have no owner and can be used by every adventure.
    public string? OwnerId { get; set; }
    public bool IsShared { get; set; }

    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<AdventureSubject> AdventureSubjects { get; set; } = new List<AdventureSubject>();
}
