using System.ComponentModel.DataAnnotations;

namespace EduGameAPI.Dtos;

// Subject as it is sent to the client.
public record SubjectDto(int Id, string Name);

// Body for creating or renaming a subject.
public record SubjectRequest([Required, StringLength(100)] string Name);
