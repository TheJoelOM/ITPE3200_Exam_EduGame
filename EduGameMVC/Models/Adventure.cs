using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.Models;

public class Adventure
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? OwnerId { get; set; }
    public bool IsShared { get; set; }

    public ICollection<AdventureSubject> AdventureSubjects { get; set; } = new List<AdventureSubject>();
}
