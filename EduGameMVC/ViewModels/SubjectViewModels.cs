using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.ViewModels;

/// <summary>
/// Form data for creating and editing a subject.
/// </summary>
public class SubjectViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// One row in the subject list.
/// </summary>
public class SubjectListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public bool IsShared { get; set; }
}
