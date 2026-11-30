using System.Security.Claims;
using EduGameAPI.Dtos;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/subjects")]
public class SubjectsController : ControllerBase
{
    private readonly ISubjectRepository _subjects;
    private readonly ILogger<SubjectsController> _logger;

    public SubjectsController(ISubjectRepository subjects, ILogger<SubjectsController> logger)
    {
        _subjects = subjects;
        _logger = logger;
    }

    private string OwnerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<List<SubjectDto>> List()
    {
        var subjects = await _subjects.GetAllForOwnerAsync(OwnerId);
        return subjects.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubjectDto>> Get(int id)
    {
        var subject = await _subjects.GetByIdAsync(id, OwnerId);
        if (subject == null)
        {
            _logger.LogWarning("Subject {SubjectId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        return ToDto(subject);
    }

    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create(SubjectRequest request)
    {
        var subject = new Subject { OwnerId = OwnerId, Name = request.Name.Trim() };
        await _subjects.AddAsync(subject);
        _logger.LogInformation("User {UserId} created subject {SubjectId}", OwnerId, subject.Id);
        return CreatedAtAction(nameof(Get), new { id = subject.Id }, ToDto(subject));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SubjectRequest request)
    {
        var subject = await _subjects.GetByIdAsync(id, OwnerId);
        if (subject == null)
        {
            _logger.LogWarning("Update failed: subject {SubjectId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        subject.Name = request.Name.Trim();
        await _subjects.UpdateAsync(subject);
        _logger.LogInformation("User {UserId} updated subject {SubjectId}", OwnerId, id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var subject = await _subjects.GetByIdAsync(id, OwnerId);
        if (subject == null)
        {
            _logger.LogWarning("Delete failed: subject {SubjectId} was not found for user {UserId}", id, OwnerId);
            return NotFound();
        }

        await _subjects.DeleteAsync(subject);
        _logger.LogInformation("User {UserId} deleted subject {SubjectId}", OwnerId, id);
        return NoContent();
    }

    private static SubjectDto ToDto(Subject subject) => new(subject.Id, subject.Name);
}
