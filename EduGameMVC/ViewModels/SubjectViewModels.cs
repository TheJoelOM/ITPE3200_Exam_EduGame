using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.ViewModels;

public class SubjectViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}

public class SubjectListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public bool IsShared { get; set; }
}
