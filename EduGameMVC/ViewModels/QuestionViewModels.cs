using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGameMVC.ViewModels;

public class QuestionViewModel
{
    public int Id { get; set; }

    [Required, StringLength(250)]
    public string QuestionText { get; set; } = string.Empty;

    [Required, StringLength(300)] public string OptionA { get; set; } = string.Empty;
    [Required, StringLength(300)] public string OptionB { get; set; } = string.Empty;
    [Required, StringLength(300)] public string OptionC { get; set; } = string.Empty;
    [Required, StringLength(300)] public string OptionD { get; set; } = string.Empty;

    [Required, RegularExpression("^[ABCD]$", ErrorMessage = "Choose A, B, C, or D.")]
    public string CorrectOption { get; set; } = string.Empty;

    [Required, RegularExpression("^(Easy|Medium|Hard)$", ErrorMessage = "Choose Easy, Medium, or Hard.")]
    public string Difficulty { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Choose a subject.")]
    public int SubjectId { get; set; }

    public string SubjectName { get; set; } = string.Empty;
    public IReadOnlyList<SelectListItem> SubjectOptions { get; set; } = [];
}

public class QuestionListViewModel
{
    public IEnumerable<QuestionViewModel> Questions { get; set; } = [];
    public string? SearchText { get; set; }
    public int? SubjectId { get; set; }
    public string? Difficulty { get; set; }
    public IReadOnlyList<SelectListItem> SubjectOptions { get; set; } = [];
}
