using System.Security.Claims;
using EduGameMVC.Models;
using EduGameMVC.Repositories;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameMVC.Controllers;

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

    public async Task<IActionResult> Index()
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var subjects = (await _subjects.GetAccessibleAsync(ownerId, User.IsInRole("Admin")))
            .Where(subject => User.IsInRole("Admin") || !subject.IsShared);
        return View(subjects.Select(s => new SubjectListItemViewModel
        {
            Id = s.Id, Name = s.Name, IsShared = s.IsShared, QuestionCount = s.Questions.Count
        }));
    }

    public IActionResult Create() => View(new SubjectViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubjectViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        await _subjects.AddAsync(new Subject
        {
            Name = model.Name.Trim(),
            OwnerId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            IsShared = false
        });
        _logger.LogInformation("User {UserId} created subject {SubjectName}.", User.FindFirstValue(ClaimTypes.NameIdentifier), model.Name);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        return View(new SubjectViewModel { Id = subject.Id, Name = subject.Name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SubjectViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        if (!ModelState.IsValid) return View(model);
        subject.Name = model.Name.Trim();
        await _subjects.UpdateAsync(subject);
        _logger.LogInformation("User {UserId} updated subject {SubjectId}.", User.FindFirstValue(ClaimTypes.NameIdentifier), id);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        return View(new SubjectViewModel { Id = subject.Id, Name = subject.Name });
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var subject = await _subjects.GetByIdAsync(id);
        if (subject == null || !CanManage(subject)) return NotFound();
        if (!await _subjects.DeleteAsync(id))
        {
            TempData["Error"] = "Remove this subject from adventures and delete its questions before deleting it.";
            return RedirectToAction(nameof(Index));
        }
        _logger.LogInformation("User {UserId} deleted subject {SubjectId}.", User.FindFirstValue(ClaimTypes.NameIdentifier), id);
        return RedirectToAction(nameof(Index));
    }

    private bool CanManage(Subject subject) => subject.IsShared
        ? User.IsInRole("Admin") && subject.Name != "Datasikkerhet"
        : subject.OwnerId == User.FindFirstValue(ClaimTypes.NameIdentifier);
}
