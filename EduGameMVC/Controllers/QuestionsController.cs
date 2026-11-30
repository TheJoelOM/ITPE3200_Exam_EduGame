using System.Security.Claims;
using EduGameMVC.Models;
using EduGameMVC.DAL;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGameMVC.Controllers;

/// <summary>
/// CRUD and search for multiple-choice questions. Only signed-in users can use it.
/// </summary>
[Authorize]
public class QuestionsController : Controller
{
    private readonly IQuestionRepository _questions;
    private readonly ISubjectRepository _subjects;
    private readonly ILogger<QuestionsController> _logger;

    public QuestionsController(IQuestionRepository questions, ISubjectRepository subjects, ILogger<QuestionsController> logger)
    {
        _questions = questions;
        _subjects = subjects;
        _logger = logger;
    }

    /// <summary>
    /// Lists questions with search on text, subject and difficulty (all filters are optional).
    /// </summary>
    public async Task<IActionResult> Index(string? searchText, int? subjectId, string? difficulty)
    {
        var ownerId = CurrentUserId;
        var rows = await _questions.SearchAsync(ownerId, User.IsInRole("Admin"), searchText, subjectId, difficulty);
        var subjects = (await _subjects.GetAccessibleAsync(ownerId))
            .Where(subject => User.IsInRole("Admin") || !subject.IsShared);
        return View(new QuestionListViewModel
        {
            Questions = rows.Select(ToViewModel),
            SearchText = searchText,
            SubjectId = subjectId,
            Difficulty = difficulty,
            SubjectOptions = SubjectOptions(subjects, subjectId)
        });
    }

    /// <summary>
    /// Shows one question. Returns NotFound if it does not exist or belongs to another user.
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        return View(ToViewModel(question));
    }

    /// <summary>
    /// Shows the form for creating a question.
    /// </summary>
    public async Task<IActionResult> Create()
    {
        var model = new QuestionViewModel();
        await PopulateSubjects(model);
        return View(model);
    }

    /// <summary>
    /// Validates and saves a new question in one of the user's subjects.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionViewModel model)
    {
        // Server-side check: the user must be allowed to add questions to the chosen subject.
        var subject = await _subjects.GetByIdAsync(model.SubjectId);
        if (subject == null || !CanManage(subject)) ModelState.AddModelError(nameof(model.SubjectId), "Choose a subject you can add questions to.");
        if (!ModelState.IsValid)
        {
            await PopulateSubjects(model);
            return View(model);
        }

        if (!await _questions.AddAsync(ToEntity(model, subject!)))
        {
            _logger.LogWarning("Question creation failed for user {UserId} in subject {SubjectId}.", CurrentUserId, subject!.Id);
            ModelState.AddModelError(string.Empty, "The question could not be saved. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }

        _logger.LogInformation("User {UserId} created a question in subject {SubjectId}.", CurrentUserId, subject!.Id);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Shows the edit form for a question the user owns.
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        var model = ToViewModel(question);
        await PopulateSubjects(model);
        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to a question.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QuestionViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var current = await _questions.GetByIdAsync(id);
        if (current == null || !CanManage(current.Subject)) return NotFound();
        var subject = await _subjects.GetByIdAsync(model.SubjectId);
        if (subject == null || !CanManage(subject)) ModelState.AddModelError(nameof(model.SubjectId), "Choose a subject you can manage.");
        if (!ModelState.IsValid)
        {
            await PopulateSubjects(model);
            return View(model);
        }

        if (!await _questions.UpdateAsync(ToEntity(model, subject!)))
        {
            _logger.LogWarning("Question update failed for question {QuestionId} and user {UserId}.", id, CurrentUserId);
            ModelState.AddModelError(string.Empty, "The question could not be updated. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }

        _logger.LogInformation("User {UserId} updated question {QuestionId}.", CurrentUserId, id);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Shows the delete confirmation page.
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        return View(ToViewModel(question));
    }

    /// <summary>
    /// Deletes the question after the user has confirmed.
    /// </summary>
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        if (!await _questions.DeleteAsync(id))
        {
            _logger.LogWarning("Question deletion failed for question {QuestionId} and user {UserId}.", id, CurrentUserId);
            TempData["Error"] = "The question could not be deleted. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("User {UserId} deleted question {QuestionId}.", CurrentUserId, id);
        return RedirectToAction(nameof(Index));
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Shared subjects can only be used by the admin. Private subjects only by their owner.
    private bool CanManage(Subject subject) => subject.IsShared
        ? User.IsInRole("Admin")
        : subject.OwnerId == CurrentUserId;

    /// <summary>
    /// Fills the subject dropdown in the form.
    /// </summary>
    private async Task PopulateSubjects(QuestionViewModel model)
    {
        var subjects = (await _subjects.GetAccessibleAsync(CurrentUserId))
            .Where(subject => User.IsInRole("Admin") || !subject.IsShared);
        model.SubjectOptions = SubjectOptions(subjects, model.SubjectId);
    }

    private static IReadOnlyList<SelectListItem> SubjectOptions(IEnumerable<Subject> subjects, int? selectedId) =>
        subjects.Select(s => new SelectListItem(s.IsShared ? $"{s.Name} (Shared)" : s.Name, s.Id.ToString(), s.Id == selectedId)).ToList();

    /// <summary>
    /// Converts a Question entity to the view model used by the views.
    /// </summary>
    private static QuestionViewModel ToViewModel(Question question) => new()
    {
        Id = question.Id, QuestionText = question.QuestionText,
        OptionA = question.OptionA, OptionB = question.OptionB,
        OptionC = question.OptionC, OptionD = question.OptionD,
        CorrectOption = question.CorrectOption, Difficulty = question.Difficulty,
        SubjectId = question.SubjectId, SubjectName = question.Subject.Name
    };

    /// <summary>
    /// Converts the submitted form back to a Question entity (text is trimmed).
    /// </summary>
    private static Question ToEntity(QuestionViewModel model, Subject subject) => new()
    {
        Id = model.Id, QuestionText = model.QuestionText.Trim(),
        OptionA = model.OptionA.Trim(), OptionB = model.OptionB.Trim(),
        OptionC = model.OptionC.Trim(), OptionD = model.OptionD.Trim(),
        CorrectOption = model.CorrectOption, Difficulty = model.Difficulty,
        SubjectId = subject.Id, Subject = subject
    };
}
