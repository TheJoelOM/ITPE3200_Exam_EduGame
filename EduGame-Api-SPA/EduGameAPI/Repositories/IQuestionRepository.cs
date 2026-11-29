using EduGameAPI.Models;

namespace EduGameAPI.Repositories
{
    public interface IQuestionRepository
    {
        Task<List<Question>> GetAllAsync();
        Task<List<Question>> SearchAsync(string? text, string? subject, string? difficulty);
        Task<Question?> GetRandomForBattleAsync(string? ownerId, IReadOnlyCollection<string> subjects);
        Task<Question?> GetByIdAsync(int id);
        Task<Question?> GetRandomForAdventureAsync(string subject, string? ownerId, bool shared);
        Task<List<string>> GetSubjectsForOwnerAsync(string ownerId);
        Task AddAsync(Question question);
        Task UpdateAsync(Question question);
        Task DeleteAsync(int id);
    }
}
