using EduGameAPI.Models;

namespace EduGameAPI.Repositories;

/// <summary>
/// Data access for adventures. All methods only return the owner's adventures.
/// </summary>
public interface IAdventureRepository
{
    Task<List<Adventure>> GetAllForOwnerAsync(string ownerId);
    Task<Adventure?> GetByIdAsync(int id, string ownerId);
    Task AddAsync(Adventure adventure);
    Task UpdateAsync(Adventure adventure);
    Task DeleteAsync(Adventure adventure);
}
