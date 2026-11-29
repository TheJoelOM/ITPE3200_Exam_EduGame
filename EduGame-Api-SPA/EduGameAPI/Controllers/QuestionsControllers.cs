using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

[ApiController]
[Route("api/questions")]
public class QuestionsController(
    IQuestionRepository questions,
    ILogger<QuestionsController> logger) : ControllerBase
{
    private string? OwnerId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<ActionResult<List<QuestionListItemDto>>> GetAll(
        string? text, string? subject, string? difficulty)
    {
        var rows = await questions.SearchAsync(text, subject, difficulty);
        return Ok(rows.Select(ToListItem).ToList());
    }

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CreateQuestionRequest>> Get(int id)
    {
        var question = await FindOwnedQuestion(id);
        if (question is null) return NotFound();

        return new CreateQuestionRequest(
            question.QuestionText, question.OptionA, question.OptionB,
            question.OptionC, question.OptionD, question.CorrectOption,
            question.Subject, question.Difficulty);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<QuestionListItemDto>> Create(CreateQuestionRequest request)
    {
        if (OwnerId is not string ownerId) return Forbid();

        var question = new Question { OwnerId = ownerId };
        Apply(question, request);
        await questions.AddAsync(question);
        logger.LogInformation("Created question {QuestionId}", question.Id);

        return CreatedAtAction(nameof(Get), new { id = question.Id }, ToListItem(question));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CreateQuestionRequest request)
    {
        var question = await FindOwnedQuestion(id);
        if (question is null) return NotFound();

        Apply(question, request);
        await questions.UpdateAsync(question);
        logger.LogInformation("Updated question {QuestionId}", id);
        return NoContent();
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await FindOwnedQuestion(id) is null) return NotFound();

        await questions.DeleteAsync(id);
        logger.LogInformation("Deleted question {QuestionId}", id);
        return NoContent();
    }

    private async Task<Question?> FindOwnedQuestion(int id)
    {
        var question = await questions.GetByIdAsync(id);
        return OwnerId is not null && question?.OwnerId == OwnerId ? question : null;
    }

    private QuestionListItemDto ToListItem(Question question) =>
        new(question.Id, question.QuestionText, question.Subject, question.Difficulty,
            OwnerId is not null && question.OwnerId == OwnerId);

    private static void Apply(Question question, CreateQuestionRequest request)
    {
        question.QuestionText = request.QuestionText.Trim();
        question.OptionA = request.OptionA.Trim();
        question.OptionB = request.OptionB.Trim();
        question.OptionC = request.OptionC.Trim();
        question.OptionD = request.OptionD.Trim();
        question.CorrectOption = request.CorrectOption;
        question.Subject = request.Subject.Trim();
        question.Difficulty = request.Difficulty;
    }
}

public record QuestionListItemDto(
    int Id, string QuestionText, string Subject, string Difficulty, bool CanEdit);

public record CreateQuestionRequest(
    [Required, StringLength(250)] string QuestionText,
    [Required] string OptionA,
    [Required] string OptionB,
    [Required] string OptionC,
    [Required] string OptionD,
    [Required, RegularExpression("^[ABCD]$")] string CorrectOption,
    [Required] string Subject,
    [Required, RegularExpression("^(Easy|Medium|Hard)$")] string Difficulty);