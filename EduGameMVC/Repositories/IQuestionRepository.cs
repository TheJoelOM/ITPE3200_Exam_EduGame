using EduGameMVC.Models;

namespace EduGameMVC.Repositories;

public interface IQuestionRepository
{
    Task<List<Question>> SearchAsync(string ownerId, bool isAdmin, string? searchText, int? subjectId, string? difficulty);
    Task<Question?> GetByIdAsync(int id);
    Task<Question?> GetRandomForAdventureAsync(int adventureId, string? ownerId, bool isAdmin);
    Task AddAsync(Question question);
    Task UpdateAsync(Question question);
    Task DeleteAsync(int id);
}
