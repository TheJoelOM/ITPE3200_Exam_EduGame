using EduGameMVC.Models;

namespace EduGameMVC.Repositories;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAccessibleAsync(string ownerId, bool isAdmin);
    Task<List<Subject>> GetOwnedAsync(string ownerId);
    Task<Subject?> GetByIdAsync(int id);
    Task<bool> AddAsync(Subject subject);
    Task<bool> UpdateAsync(Subject subject);
    Task<SubjectDeleteResult> DeleteAsync(int id);
}
