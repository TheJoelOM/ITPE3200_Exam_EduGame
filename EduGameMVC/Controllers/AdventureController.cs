using System.Security.Claims;
using EduGameMVC.Models;
using EduGameMVC.DAL;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGameMVC.Controllers;

/// <summary>
/// CRUD for adventures. An adventure is a playable set of subjects (many-to-many).
/// The questions in the selected subjects are used in the battle.
/// </summary>
[Authorize]
public class AdventureController : Controller
{
    private readonly IAdventureRepository _adventures;
    private readonly ISubjectRepository _subjects;
    private readonly ILogger<AdventureController> _logger;

    public AdventureController(IAdventureRepository adventures, ISubjectRepository subjects, ILogger<AdventureController> logger)
    {
        _adventures = adventures;
        _subjects = subjects;
        _logger = logger;
    }

    /// <summary>
    /// Lists the shared adventures and the user's own adventures.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var rows = await _adventures.GetAccessibleAsync(UserId);
        return View(rows.Select(ToListItem));
    }

    /// <summary>
    /// Same list as Index, but only the user's own (custom) adventures.
    /// </summary>
    public async Task<IActionResult> Custom() => View("Index", (await _adventures.GetAccessibleAsync(UserId)).Where(a => !a.IsShared).Select(ToListItem));

    /// <summary>
    /// Starts the shared standard adventure. Also available without logging in.
    /// </summary>
    [AllowAnonymous]
    public async Task<IActionResult> Datasikkerhet()
    {
        var standard = await _adventures.GetStandardAsync();
        if (standard == null) return NotFound("The shared Datasikkerhet adventure has not been initialized.");
        return RedirectToAction(nameof(GameController.StartDatasikkerhet), "Game");
    }

    /// <summary>
    /// Shows the form for creating an adventure.
    /// </summary>
    public async Task<IActionResult> Create()
    {
        var model = new AdventureViewModel();
        await PopulateSubjects(model);
        return View(model);
    }

    /// <summary>
    /// Saves a new adventure with the selected subjects.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdventureViewModel model)
    {
        var accessible = await GetSubjectsAvailableForAdventureAsync();
        ValidateSubjectSelection(model, accessible);
        if (!ModelState.IsValid) { await PopulateSubjects(model); return View(model); }
        try
        {
            var saved = await _adventures.SaveAsync(
                new Adventure { Name = model.Name.Trim(), OwnerId = UserId, IsShared = false },
                model.SelectedSubjectIds);
            if (!saved)
            {
                _logger.LogWarning("Adventure creation failed for user {UserId}.", UserId);
                ModelState.AddModelError(string.Empty, "The adventure could not be saved. Please try again.");
                await PopulateSubjects(model);
                return View(model);
            }

            _logger.LogInformation("User {UserId} created adventure {AdventureName}.", UserId, model.Name);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not create adventure for user {UserId}.", UserId);
            ModelState.AddModelError(string.Empty, "The adventure could not be saved. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }
    }

    /// <summary>
    /// Shows the edit form with the current subjects already checked.
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var adventure = await _adventures.GetAccessibleByIdAsync(id, UserId);
        if (adventure == null || !CanManage(adventure)) return NotFound();
        var model = new AdventureViewModel { Id = id, Name = adventure.Name, SelectedSubjectIds = adventure.AdventureSubjects.Select(x => x.SubjectId).ToList() };
        await PopulateSubjects(model);
        return View(model);
    }

    /// <summary>
    /// Saves a new name and subject list for the adventure.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdventureViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var adventure = await _adventures.GetAccessibleByIdAsync(id, UserId);
        if (adventure == null || !CanManage(adventure)) return NotFound();
        var accessible = await GetSubjectsAvailableForAdventureAsync();
        ValidateSubjectSelection(model, accessible);
        if (!ModelState.IsValid) { await PopulateSubjects(model); return View(model); }
        try
        {
            adventure.Name = model.Name.Trim();
            var saved = await _adventures.SaveAsync(adventure, model.SelectedSubjectIds);
            if (!saved)
            {
                _logger.LogWarning("Adventure update failed for adventure {AdventureId}.", id);
                ModelState.AddModelError(string.Empty, "The adventure could not be saved. Please try again.");
                await PopulateSubjects(model);
                return View(model);
            }

            _logger.LogInformation("User {UserId} updated adventure {AdventureId}.", UserId, id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not update adventure {AdventureId}.", id);
            ModelState.AddModelError(string.Empty, "The adventure could not be saved. Please try again.");
            await PopulateSubjects(model);
            return View(model);
        }
    }

    /// <summary>
    /// Shows the delete confirmation page.
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        var adventure = await _adventures.GetAccessibleByIdAsync(id, UserId);
        if (adventure == null || !CanManage(adventure)) return NotFound();
        return View(ToListItem(adventure));
    }

    /// <summary>
    /// Deletes the adventure. The links to its subjects are removed by cascade delete.
    /// </summary>
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var adventure = await _adventures.GetAccessibleByIdAsync(id, UserId);
        if (adventure == null || !CanManage(adventure)) return NotFound();

        try
        {
            if (!await _adventures.DeleteAsync(id))
            {
                _logger.LogWarning("Adventure deletion failed for adventure {AdventureId}.", id);
                TempData["Error"] = "The adventure could not be deleted. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not delete adventure {AdventureId}.", id);
            TempData["Error"] = "The adventure could not be deleted. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("User {UserId} deleted adventure {AdventureId}.", UserId, id);
        return RedirectToAction(nameof(Index));
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    /// <summary>
    /// Users manage their own adventures. Only the admin manages shared ones (except the standard one).
    /// </summary>
    private bool CanManage(Adventure adventure) => adventure.IsShared
        ? User.IsInRole("Admin") && adventure.Name != "Datasikkerhet"
        : adventure.OwnerId == UserId;

    /// <summary>
    /// Fills the subject checkboxes in the form.
    /// </summary>
    private async Task PopulateSubjects(AdventureViewModel model)
    {
        var subjects = await GetSubjectsAvailableForAdventureAsync();
        model.SubjectOptions = subjects.Select(s => new SelectListItem(s.IsShared ? $"{s.Name} (Shared)" : s.Name, s.Id.ToString(), model.SelectedSubjectIds.Contains(s.Id))).ToList();
    }

    /// <summary>
    /// Domain rule: an adventure needs at least one subject, and every chosen
    /// subject must be one the user is allowed to use (checked on the server).
    /// </summary>
    private void ValidateSubjectSelection(AdventureViewModel model, List<Subject> accessible)
    {
        if (model.SelectedSubjectIds.Count == 0) ModelState.AddModelError(nameof(model.SelectedSubjectIds), "Choose at least one subject for the adventure.");
        if (model.SelectedSubjectIds.Except(accessible.Select(s => s.Id)).Any()) ModelState.AddModelError(nameof(model.SelectedSubjectIds), "One or more selected subjects are not available to you.");
    }

    /// <summary>
    /// Subjects the user may put in an adventure.
    /// </summary>
    private async Task<List<Subject>> GetSubjectsAvailableForAdventureAsync()
    {
        var subjects = await _subjects.GetAccessibleAsync(UserId);
        // Datasikkerhet is played through its standard adventure. Keep its shared
        // question bank out of regular users' customizable adventures.
        return subjects.Where(subject => User.IsInRole("Admin") || !subject.IsShared).ToList();
    }

    /// <summary>
    /// Converts an adventure to the list view model shown on the cards.
    /// </summary>
    private static AdventureListItemViewModel ToListItem(Adventure a) => new()
    {
        Id = a.Id, Name = a.Name, IsShared = a.IsShared,
        SubjectNames = a.AdventureSubjects.Select(link => link.Subject.Name).ToList()
    };
}
