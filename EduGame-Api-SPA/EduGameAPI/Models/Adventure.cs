namespace EduGameAPI.Models;

public class Adventure
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}
