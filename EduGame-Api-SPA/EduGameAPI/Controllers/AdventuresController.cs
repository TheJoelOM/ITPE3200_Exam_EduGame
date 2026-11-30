using System.Security.Claims;
using EduGameAPI.Dtos;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

/// <summary>
/// REST API for adventures (/api/adventures). An adventure has many subjects (many-to-many).
/// </summary>
[Authorize]
[ApiController]
[Route("api/adventures")]
public class AdventuresController : ControllerBase
{
    private readonly IAdventureRepository _adventures;
    private readonly ISubjectRepository _subjects;
    private readonly ILogger<AdventuresController> _logger;

    public AdventuresController(IAdventureRepository adventures, ISubjectRepository subjects, ILogger<AdventuresController> logger)
    {
        _adventures = adventures;
        _subjects = subjects;
        _logger = logger;
    }

    private string OwnerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// GET /api/adventures - the signed-in user's adventures.
    /// </summary>
    [HttpGet]
    public async Task<List<AdventureDto>> List()
    {
        var adventures = await _adventures.GetAllForOwnerAsync(OwnerId);
        return adventures.Select(ToDto).ToList();
    }

    /// <summary>
    /// GET /api/adventures/{id} - one adventure, or 404 if it is not the user's.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdventureDto>> Get(int id)
    {
        var adventure = await _adventures.GetByIdAsync(id, OwnerId);
        if (adventure == null)
        {
            _logger.LogWarning("Adventure {AdventureId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        return ToDto(adventure);
    }

    /// <summary>
    /// POST /api/adventures - creates an adventure with the chosen subjects.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AdventureDto>> Create(AdventureRequest request)
    {
        var adventure = new Adventure { OwnerId = OwnerId, Name = request.Name.Trim() };
        if (!await SetSubjects(adventure, request.SubjectIds))
            return BadRequest(new { message = "Choose subjects from your own list." });

        await _adventures.AddAsync(adventure);
        _logger.LogInformation("User {UserId} created adventure {AdventureId}", OwnerId, adventure.Id);
        return CreatedAtAction(nameof(Get), new { id = adventure.Id }, ToDto(adventure));
    }

    /// <summary>
    /// PUT /api/adventures/{id} - changes the name and the subjects.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AdventureRequest request)
    {
        var adventure = await _adventures.GetByIdAsync(id, OwnerId);
        if (adventure == null)
        {
            _logger.LogWarning("Update failed: adventure {AdventureId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        if (!await SetSubjects(adventure, request.SubjectIds))
            return BadRequest(new { message = "Choose subjects from your own list." });

        adventure.Name = request.Name.Trim();
        await _adventures.UpdateAsync(adventure);
        _logger.LogInformation("User {UserId} updated adventure {AdventureId}", OwnerId, id);
        return NoContent();
    }

    /// <summary>
    /// DELETE /api/adventures/{id} - deletes an adventure.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var adventure = await _adventures.GetByIdAsync(id, OwnerId);
        if (adventure == null)
        {
            _logger.LogWarning("Delete failed: adventure {AdventureId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        await _adventures.DeleteAsync(adventure);
        _logger.LogInformation("User {UserId} deleted adventure {AdventureId}", OwnerId, id);
        return NoContent();
    }

    /// <summary>
    /// Converts the entity to a DTO. Only the subject ids are sent to the client.
    /// </summary>
    private static AdventureDto ToDto(Adventure adventure)
    {
        var subjectIds = adventure.Subjects.Select(s => s.Id).OrderBy(id => id).ToArray();
        return new AdventureDto(adventure.Id, adventure.Name, subjectIds);
    }

    // Domain rule: an adventure may only contain subjects the user owns.
    private async Task<bool> SetSubjects(Adventure adventure, int[] subjectIds)
    {
        var distinctIds = subjectIds.Distinct().ToArray();
        var subjects = await _subjects.GetByIdsAsync(distinctIds, OwnerId);

        if (subjects.Count != distinctIds.Length)
        {
            _logger.LogWarning("User {UserId} tried to use subjects they do not own in an adventure", OwnerId);
            return false;
        }

        adventure.Subjects = subjects;
        return true;
    }
}
