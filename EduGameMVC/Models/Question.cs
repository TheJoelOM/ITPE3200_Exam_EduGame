using System.ComponentModel.DataAnnotations;

namespace EduGameMVC.Models;

/// <summary>
/// A multiple-choice question with four options. CorrectOption is "A", "B", "C" or "D".
/// </summary>
public class Question
{
    public int Id { get; set; }

    [Required, StringLength(250)]
    public string QuestionText { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string OptionA { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string OptionB { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string OptionC { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string OptionD { get; set; } = string.Empty;

    [Required, RegularExpression("^[ABCD]$", ErrorMessage = "Choose A, B, C, or D.")]
    public string CorrectOption { get; set; } = string.Empty;

    [Required, RegularExpression("^(Easy|Medium|Hard)$", ErrorMessage = "Choose Easy, Medium, or Hard.")]
    public string Difficulty { get; set; } = string.Empty;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
}
