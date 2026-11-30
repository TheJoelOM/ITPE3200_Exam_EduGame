namespace EduGameMVC.DAL;

/// <summary>
/// Result of trying to delete a subject, so the controller can show the right message.
/// </summary>
public enum SubjectDeleteResult
{
    Deleted,
    NotFound,
    InUse,
    Failed
}
