using System.Security.Claims;
using EduGameMVC.Models;
using EduGameMVC.DAL;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameMVC.Controllers;

/// <summary>
/// CRUD for subjects. A subject groups questions together (for example "Web development").
/// </summary>
[Authorize]
public class SubjectsController : Controller
{
    private readonly ISubjectRepository _subjects;
    private readonly ILogger<SubjectsController> _logger;
    public SubjectsController(ISubjectRepository subjects, ILogger<SubjectsController> logger)
    {
        _subjects = subjects;
        _logger = logger;
    }

    /// <summary>
    /// Lists the subjects the user can manage. Regular users do not see the shared subjects here.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var subjects = (await _subjects.GetAccessibleAsync(ownerId))
            .Where(subject => User.IsInRole("Admin") || !subject.IsShared);
        return View(subjects.Select(s => new SubjectListItemViewModel
        {
            Id = s.Id, Name = s.Name, IsShared = s.IsShared, QuestionCount = s.Questions.Count
        }));
    }

    /// <summary>
    /// Shows the form for creating a new subject.
    /// </summary>
    public IActionResult Create() => View(new SubjectViewModel());

    /// <summary>
    /// Saves a new private subject owned by the signed-in user.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubjectViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var subject = new Subject
        {
            Name = model.Name.Trim(),
            OwnerId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            IsShared = false
        };
        if (!await _subjects.AddAsync(subject))
        {
            _logger.LogWarning("Subject creation failed for user {UserId}.", User.FindFirstValue(ClaimTypes.NameIdentifier));
            ModelState.AddModelError(string.Empty, "The subject could not be saved. Please try again.");
            return View(model);
        }

        _logger.LogInformation("User {UserId} created subject {SubjectName}.", User.FindFirstValue(ClaimTypes.NameIdentifier), model.Name);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Shows the edit form for a subject the user is allowed to manage.
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        return View(new SubjectViewModel { Id = subject.Id, Name = subject.Name });
    }

    /// <summary>
    /// Saves the new name of the subject.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SubjectViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        if (!ModelState.IsValid) return View(model);
        subject.Name = model.Name.Trim();
        if (!await _subjects.UpdateAsync(subject))
        {
            _logger.LogWarning("Subject update failed for subject {SubjectId} and user {UserId}.", id, User.FindFirstValue(ClaimTypes.NameIdentifier));
            ModelState.AddModelError(string.Empty, "The subject could not be updated. Please try again.");
            return View(model);
        }

        _logger.LogInformation("User {UserId} updated subject {SubjectId}.", User.FindFirstValue(ClaimTypes.NameIdentifier), id);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Shows the delete confirmation page.
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        return View(new SubjectViewModel { Id = subject.Id, Name = subject.Name });
    }

    /// <summary>
    /// Deletes the subject. The repository refuses (InUse) if the subject still has
    /// questions or is used by an adventure, so no data is lost by accident.
    /// </summary>
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        var result = await _subjects.DeleteAsync(id);
        if (result == SubjectDeleteResult.InUse)
        {
            TempData["Error"] = "Remove this subject from adventures and delete its questions before deleting it.";
            return RedirectToAction(nameof(Index));
        }

        if (result == SubjectDeleteResult.NotFound) return NotFound();
        if (result == SubjectDeleteResult.Failed)
        {
            _logger.LogWarning("Subject deletion failed for subject {SubjectId} and user {UserId}.", id, User.FindFirstValue(ClaimTypes.NameIdentifier));
            TempData["Error"] = "The subject could not be deleted. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("User {UserId} deleted subject {SubjectId}.", User.FindFirstValue(ClaimTypes.NameIdentifier), id);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Private subjects can be changed by their owner. Shared subjects only by the admin,
    /// and the standard "Datasikkerhet" subject can never be changed.
    /// </summary>
    private bool CanManage(Subject subject) => subject.IsShared
        ? User.IsInRole("Admin") && subject.Name != "Datasikkerhet"
        : subject.OwnerId == User.FindFirstValue(ClaimTypes.NameIdentifier);
}
