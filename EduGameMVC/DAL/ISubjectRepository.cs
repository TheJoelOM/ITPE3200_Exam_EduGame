using EduGameMVC.Models;

namespace EduGameMVC.DAL;

/// <summary>
/// Data access for subjects.
/// </summary>
public interface ISubjectRepository
{
    Task<List<Subject>> GetAccessibleAsync(string ownerId);
    Task<Subject?> GetByIdAsync(int id);
    Task<bool> AddAsync(Subject subject);
    Task<bool> UpdateAsync(Subject subject);
    Task<SubjectDeleteResult> DeleteAsync(int id);
}
