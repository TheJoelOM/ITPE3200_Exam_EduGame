using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EduGameAPI.Models;
using EduGameAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGameAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/adventures")]
public class AdventuresController(StudyRepository study, ILogger<AdventuresController> logger) : ControllerBase
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<List<AdventureDto>> List() =>
        (await study.ListAdventures(Owner)).Select(ToDto).ToList();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdventureDto>> Get(int id)
    {
        var row = await study.FindAdventure(id, Owner);
        if (row is null) return NotFound();
        return ToDto(row);
    }

    [HttpPost]
    public async Task<ActionResult<AdventureDto>> Create(AdventureRequest request)
    {
        var row = new Adventure { OwnerId = Owner, Name = request.Name.Trim() };
        if (!await ApplySubjects(row, request.SubjectIds)) return BadRequest(new { message = "Choose subjects from your own list." });
        await study.Add(row);
        logger.LogInformation("Created adventure {Id}", row.Id);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToDto(row));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AdventureRequest request)
    {
        var row = await study.FindAdventure(id, Owner);
        if (row is null) return NotFound();
        if (!await ApplySubjects(row, request.SubjectIds)) return BadRequest(new { message = "Choose subjects from your own list." });
        row.Name = request.Name.Trim();
        await study.Save();
        logger.LogInformation("Updated adventure {Id}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var row = await study.FindAdventure(id, Owner);
        if (row is null) return NotFound();
        await study.Delete(row);
        logger.LogInformation("Deleted adventure {Id}", id);
        return NoContent();
    }

    private static AdventureDto ToDto(Adventure row) =>
        new(row.Id, row.Name, row.Subjects.Select(subject => subject.Id).Order().ToArray());

    private async Task<bool> ApplySubjects(Adventure row, int[] ids)
    {
        var distinctIds = ids.Distinct().ToArray();
        var subjects = await study.FindSubjects(distinctIds, Owner);
        if (subjects.Count != distinctIds.Length) return false;

        row.Subjects = subjects;
        return true;
    }
}

public record AdventureDto(int Id, string Name, int[] SubjectIds);
public record AdventureRequest([Required, StringLength(100)] string Name, [Required] int[] SubjectIds);
