using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

// DTOs (Data Transfer Objects) are what the API sends and receives, instead of the database entities.
public record AdventureDto(int Id, string Name, int[] SubjectIds);

// Body for POST/PUT. The attributes are validated automatically by [ApiController].
public record AdventureRequest(
    [Required, StringLength(100)] string Name,
    [Required] int[] SubjectIds);
