using EduGameAPI.Models;

namespace EduGameAPI.Repositories
{
    public interface IQuestionRepository
    {
        Task<List<Question>> SearchAsync(string? text, string? subject, string? difficulty);
        Task<Question?> GetRandomForBattleAsync(string? ownerId, IReadOnlyCollection<string> subjects);
        Task<Question?> GetByIdAsync(int id);
        Task AddAsync(Question question);
        Task UpdateAsync(Question question);
        Task DeleteAsync(int id);
    }
}
