using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

public record QuestionListItemDto(
    int Id,
    string QuestionText,
    string Subject,
    string Difficulty,
    bool CanEdit);

public record CreateQuestionRequest(
    [Required, StringLength(250)] string QuestionText,
    [Required] string OptionA,
    [Required] string OptionB,
    [Required] string OptionC,
    [Required] string OptionD,
    [Required, RegularExpression("^[ABCD]$")] string CorrectOption,
    [Required] string Subject,
    [Required, RegularExpression("^(Easy|Medium|Hard)$")] string Difficulty);
