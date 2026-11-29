using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/subjects")]
public class SubjectsController(StudyRepository study, ILogger<SubjectsController> logger) : ControllerBase
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<List<SubjectDto>> List() =>
        (await study.ListSubjects(Owner)).Select(ToDto).ToList();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubjectDto>> Get(int id)
    {
        var row = await study.FindSubject(id, Owner);
        if (row is null) return NotFound();
        return ToDto(row);
    }

    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create(SubjectRequest request)
    {
        var row = new Subject { OwnerId = Owner, Name = request.Name.Trim() };
        await study.Add(row);
        logger.LogInformation("Created subject {Id}", row.Id);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToDto(row));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SubjectRequest request)
    {
        var row = await study.FindSubject(id, Owner);
        if (row is null) return NotFound();
        row.Name = request.Name.Trim();
        await study.Save();
        logger.LogInformation("Updated subject {Id}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var row = await study.FindSubject(id, Owner);
        if (row is null) return NotFound();
        await study.Delete(row);
        logger.LogInformation("Deleted subject {Id}", id);
        return NoContent();
    }

    private static SubjectDto ToDto(Subject row) =>
        new(row.Id, row.Name);
}

public record SubjectDto(int Id, string Name);
public record SubjectRequest([Required, StringLength(100)] string Name);
