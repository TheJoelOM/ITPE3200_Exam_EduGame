using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

// One row in the question list. The correct answer is not included.
public record QuestionListItemDto(
    int Id,
    string QuestionText,
    string Subject,
    string Difficulty,
    bool CanEdit);

// Body for creating or updating a question, with validation rules.
public record CreateQuestionRequest(
    [Required, StringLength(250)] string QuestionText,
    [Required] string OptionA,
    [Required] string OptionB,
    [Required] string OptionC,
    [Required] string OptionD,
    [Required, RegularExpression("^[ABCD]$")] string CorrectOption,
    [Required] string Subject,
    [Required, RegularExpression("^(Easy|Medium|Hard)$")] string Difficulty);
