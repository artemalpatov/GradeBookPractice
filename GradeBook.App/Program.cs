using GradeBook.Domain;
using GradeBook.Infrastructure;

namespace GradeBook.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Composition root: concrete classes are created only here
        var dbFactory = new GradeBookDbContextFactory($"Data Source={Path.Combine(AppContext.BaseDirectory, "gradebook.db")}");
        dbFactory.EnsureCreated();

        IUserRepository users = new SqlUserRepository(dbFactory);
        ISubjectRepository subjects = new SqlSubjectRepository(dbFactory);
        IGradeRepository grades = new SqlGradeRepository(dbFactory);

        Seed(users, subjects, grades).GetAwaiter().GetResult();

        Application.Run(new MainForm(users, grades));
    }

    // Demo data on first run
    private static async Task Seed(IUserRepository users, ISubjectRepository subjects, IGradeRepository grades)
    {
        if (await users.AnyAsync()) return;

        var teacher = new Teacher { FullName = "Ihor", Email = "teacher@school.lt" };
        var student = new Student { FullName = "Artem", Email = "student@school.lt", ClassName = "11A" };
        var math = new Subject { Name = "Math" };

        await users.AddAsync(new Admin { FullName = "System Admin", Email = "admin@school.lt" });
        await users.AddAsync(teacher);
        await users.AddAsync(student);
        await subjects.AddAsync(math);
        await grades.AddAsync(new Grade { StudentId = student.Id, SubjectId = math.Id, TeacherId = teacher.Id, Value = 10 });
    }
}
