using EduGameMVC.Models;

namespace EduGameMVC.DAL;

/// <summary>
/// Data access for questions (Repository pattern). The controllers only use this interface, so it can be mocked in tests.
/// </summary>
public interface IQuestionRepository
{
    Task<List<Question>> SearchAsync(string ownerId, bool isAdmin, string? searchText, int? subjectId, string? difficulty);
    Task<Question?> GetByIdAsync(int id);
    Task<Question?> GetRandomForAdventureAsync(int adventureId, string? ownerId);
    Task<bool> AddAsync(Question question);
    Task<bool> UpdateAsync(Question question);
    Task<bool> DeleteAsync(int id);
}
