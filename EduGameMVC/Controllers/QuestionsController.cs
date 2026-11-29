using System.Security.Claims;
using EduGameMVC.Models;
using EduGameMVC.Repositories;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGameMVC.Controllers;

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

    public async Task<IActionResult> Index(string? searchText, int? subjectId, string? difficulty)
    {
        var ownerId = CurrentUserId;
        var rows = await _questions.SearchAsync(ownerId, User.IsInRole("Admin"), searchText, subjectId, difficulty);
        var subjects = (await _subjects.GetAccessibleAsync(ownerId, User.IsInRole("Admin")))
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

    public async Task<IActionResult> Details(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanAccess(question.Subject)) return NotFound();
        return View(ToViewModel(question));
    }

    public async Task<IActionResult> Create()
    {
        var model = new QuestionViewModel();
        await PopulateSubjects(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionViewModel model)
    {
        var subject = await _subjects.GetByIdAsync(model.SubjectId);
        if (subject == null || !CanCreateIn(subject)) ModelState.AddModelError(nameof(model.SubjectId), "Choose a subject you can add questions to.");
        if (!ModelState.IsValid)
        {
            await PopulateSubjects(model);
            return View(model);
        }

        try
        {
            await _questions.AddAsync(ToEntity(model, subject!));
            _logger.LogInformation("User {UserId} created a question in subject {SubjectId}.", CurrentUserId, subject!.Id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create a question for user {UserId}.", CurrentUserId);
            ModelState.AddModelError(string.Empty, "The question could not be saved. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        var model = ToViewModel(question);
        await PopulateSubjects(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QuestionViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var current = await _questions.GetByIdAsync(id);
        if (current == null || !CanManage(current.Subject)) return NotFound();
        var subject = await _subjects.GetByIdAsync(model.SubjectId);
        if (subject == null || !CanCreateIn(subject)) ModelState.AddModelError(nameof(model.SubjectId), "Choose a subject you can manage.");
        if (!ModelState.IsValid)
        {
            await PopulateSubjects(model);
            return View(model);
        }

        try
        {
            await _questions.UpdateAsync(ToEntity(model, subject!));
            _logger.LogInformation("User {UserId} updated question {QuestionId}.", CurrentUserId, id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update question {QuestionId}.", id);
            ModelState.AddModelError(string.Empty, "The question could not be updated. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        return View(ToViewModel(question));
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var question = await _questions.GetByIdAsync(id);
        if (question == null || !CanManage(question.Subject)) return NotFound();
        try
        {
            await _questions.DeleteAsync(id);
            _logger.LogInformation("User {UserId} deleted question {QuestionId}.", CurrentUserId, id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete question {QuestionId}.", id);
            TempData["Error"] = "The question could not be deleted. It may be in use.";
        }
        return RedirectToAction(nameof(Index));
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool CanAccess(Subject subject) => subject.IsShared
        ? User.IsInRole("Admin")
        : subject.OwnerId == CurrentUserId;
    private bool CanManage(Subject subject) => subject.IsShared ? User.IsInRole("Admin") : subject.OwnerId == CurrentUserId;
    private bool CanCreateIn(Subject subject) => subject.IsShared ? User.IsInRole("Admin") : subject.OwnerId == CurrentUserId;

    private async Task PopulateSubjects(QuestionViewModel model)
    {
        var subjects = (await _subjects.GetAccessibleAsync(CurrentUserId, User.IsInRole("Admin")))
            .Where(subject => User.IsInRole("Admin") || !subject.IsShared);
        model.SubjectOptions = SubjectOptions(subjects, model.SubjectId);
    }

    private static IReadOnlyList<SelectListItem> SubjectOptions(IEnumerable<Subject> subjects, int? selectedId) =>
        subjects.Select(s => new SelectListItem(s.IsShared ? $"{s.Name} (Shared)" : s.Name, s.Id.ToString(), s.Id == selectedId)).ToList();

    private static QuestionViewModel ToViewModel(Question question) => new()
    {
        Id = question.Id, QuestionText = question.QuestionText,
        OptionA = question.OptionA, OptionB = question.OptionB,
        OptionC = question.OptionC, OptionD = question.OptionD,
        CorrectOption = question.CorrectOption, Difficulty = question.Difficulty,
        SubjectId = question.SubjectId, SubjectName = question.Subject.Name
    };

    private static Question ToEntity(QuestionViewModel model, Subject subject) => new()
    {
        Id = model.Id, QuestionText = model.QuestionText.Trim(),
        OptionA = model.OptionA.Trim(), OptionB = model.OptionB.Trim(),
        OptionC = model.OptionC.Trim(), OptionD = model.OptionD.Trim(),
        CorrectOption = model.CorrectOption, Difficulty = model.Difficulty,
        SubjectId = subject.Id, Subject = subject
    };
}
