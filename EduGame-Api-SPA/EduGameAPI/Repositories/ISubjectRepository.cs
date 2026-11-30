using EduGameAPI.Models;

namespace EduGameAPI.Repositories;

/// <summary>
/// Data access for subjects. All methods only return the owner's subjects.
/// </summary>
public interface ISubjectRepository
{
    Task<List<Subject>> GetAllForOwnerAsync(string ownerId);
    Task<Subject?> GetByIdAsync(int id, string ownerId);
    Task<List<Subject>> GetByIdsAsync(int[] ids, string ownerId);
    Task AddAsync(Subject subject);
    Task UpdateAsync(Subject subject);
    Task DeleteAsync(Subject subject);
}
