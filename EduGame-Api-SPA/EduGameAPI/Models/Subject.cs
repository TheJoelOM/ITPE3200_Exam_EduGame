namespace EduGameAPI.Models;

public class Subject
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public ICollection<Adventure> Adventures { get; set; } = new List<Adventure>();
}
