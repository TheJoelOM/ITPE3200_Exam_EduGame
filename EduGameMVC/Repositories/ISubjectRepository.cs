using EduGameMVC.Models;

namespace EduGameMVC.Repositories;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAccessibleAsync(string ownerId, bool isAdmin);
    Task<List<Subject>> GetOwnedAsync(string ownerId);
    Task<Subject?> GetByIdAsync(int id);
    Task AddAsync(Subject subject);
    Task UpdateAsync(Subject subject);
    Task<bool> DeleteAsync(int id);
}
