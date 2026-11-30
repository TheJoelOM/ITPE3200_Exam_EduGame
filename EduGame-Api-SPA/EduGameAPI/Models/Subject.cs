namespace EduGameAPI.Models;

/// <summary>
/// A subject owned by one user. Used to group questions in adventures.
/// </summary>
public class Subject
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public ICollection<Adventure> Adventures { get; set; } = new List<Adventure>();
}
