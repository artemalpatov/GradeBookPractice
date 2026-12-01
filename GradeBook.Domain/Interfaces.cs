namespace GradeBook.Domain;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(User user);
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<User?> GetByEmailAsync(string email);
    Task<IReadOnlyList<Student>> GetStudentsAsync();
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
    Task UpdateAsync(Grade grade);
    Task DeleteAsync(Grade grade);
    Task<IReadOnlyList<Grade>> GetAllAsync();   // includes Student and Subject
}

public interface ISchoolClassRepository
{
    Task AddAsync(SchoolClass schoolClass);
    Task<IReadOnlyList<SchoolClass>> GetAllAsync();
}
