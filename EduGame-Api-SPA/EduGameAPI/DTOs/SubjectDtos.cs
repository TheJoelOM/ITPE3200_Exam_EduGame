using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

public record SubjectDto(int Id, string Name);

public record SubjectRequest([Required, StringLength(100)] string Name);
