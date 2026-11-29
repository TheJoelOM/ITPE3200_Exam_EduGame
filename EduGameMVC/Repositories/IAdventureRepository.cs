using EduGameMVC.Models;

namespace EduGameMVC.Repositories;

public interface IAdventureRepository
{
    Task<List<Adventure>> GetAccessibleAsync(string ownerId, bool isAdmin);
    Task<Adventure?> GetByIdAsync(int id);
    Task<Adventure?> GetAccessibleByIdAsync(int id, string ownerId, bool isAdmin);
    Task<Adventure?> GetStandardAsync();
    Task SaveAsync(Adventure adventure, IReadOnlyCollection<int> subjectIds);
    Task DeleteAsync(int id);
}
