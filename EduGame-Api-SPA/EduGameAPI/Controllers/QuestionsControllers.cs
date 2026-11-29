using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
namespace EduGameAPI.Controllers;

[ApiController]
[Route("api/questions")]
public class QuestionsController(IQuestionRepository questions) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<QuestionListItemDto>>> GetAll()
    
    {
        var rows = await questions.GetAllAsync();

        return Ok(rows.Select(question => new QuestionListItemDto(
            question.Id,
            question.QuestionText,
            question.Subject,
            question.Difficulty
        )).ToList());
    }
    [Authorize]
[HttpPost]
public async Task<ActionResult<QuestionListItemDto>> Create(
    CreateQuestionRequest request)
{
    var question = new EduGameAPI.Models.Question
    {
        QuestionText = request.QuestionText.Trim(),
        OptionA = request.OptionA.Trim(),
        OptionB = request.OptionB.Trim(),
        OptionC = request.OptionC.Trim(),
        OptionD = request.OptionD.Trim(),
        CorrectOption = request.CorrectOption,
        Subject = request.Subject.Trim(),
        Difficulty = request.Difficulty,
        OwnerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
    };

    await questions.AddAsync(question);

    return StatusCode(201, new QuestionListItemDto(
        question.Id,
        question.QuestionText,
        question.Subject,
        question.Difficulty
    ));
}
}

public record QuestionListItemDto(
    int Id,
    string QuestionText,
    string Subject,
    string Difficulty
);
public record CreateQuestionRequest(
    [Required, StringLength(250)] string QuestionText,
    [Required] string OptionA,
    [Required] string OptionB,
    [Required] string OptionC,
    [Required] string OptionD,
    [Required, RegularExpression("^[ABCD]$")] string CorrectOption,
    [Required] string Subject,
    [Required, RegularExpression("^(Easy|Medium|Hard)$")] string Difficulty
);