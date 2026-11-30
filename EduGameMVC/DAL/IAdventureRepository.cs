using EduGameMVC.Models;

namespace EduGameMVC.DAL;

/// <summary>
/// Data access for adventures and their subjects.
/// </summary>
public interface IAdventureRepository
{
    Task<List<Adventure>> GetAccessibleAsync(string ownerId);
    Task<Adventure?> GetAccessibleByIdAsync(int id, string ownerId);
    Task<Adventure?> GetStandardAsync();
    Task<bool> SaveAsync(Adventure adventure, IReadOnlyCollection<int> subjectIds);
    Task<bool> DeleteAsync(int id);
}
