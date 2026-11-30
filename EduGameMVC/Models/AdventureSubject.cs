namespace EduGameMVC.Models;

/// <summary>
/// Join table for the many-to-many relationship between Adventure and Subject.
/// </summary>
public class AdventureSubject
{
    public int AdventureId { get; set; }
    public Adventure Adventure { get; set; } = null!;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
}
