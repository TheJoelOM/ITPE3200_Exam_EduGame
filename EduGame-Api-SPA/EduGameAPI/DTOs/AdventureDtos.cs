using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

public record AdventureDto(int Id, string Name, int[] SubjectIds);

public record AdventureRequest(
    [Required, StringLength(100)] string Name,
    [Required] int[] SubjectIds);
