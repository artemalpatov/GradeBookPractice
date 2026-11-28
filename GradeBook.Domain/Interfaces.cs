namespace GradeBook.Domain;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<User?> GetByEmailAsync(string email);
    Task<bool> AnyAsync();
}

public interface ISubjectRepository
{
    Task AddAsync(Subject subject);
    Task<IReadOnlyList<Subject>> GetAllAsync();
}

public interface IGradeRepository
{
    Task AddAsync(Grade grade);
    Task<IReadOnlyList<Grade>> GetAllAsync();   // includes Student and Subject
}
