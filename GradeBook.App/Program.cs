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

        User? user = null;

        var savedEmail = SessionManager.GetSavedEmail();
        if(!string.IsNullOrEmpty(savedEmail)) user = users.GetByEmailAsync(savedEmail).GetAwaiter().GetResult();

        while (true)
        {
            if (user is null)
            {
                using var login = new LoginForm(users);
                if (login.ShowDialog() != DialogResult.OK) break;
                user = login.LoggedIn;
            }
            using var main = new MainForm(user!, users, grades, subjects);
            Application.Run(main);

            if (!main.LogoutRequested) return;
            SessionManager.Clear();
            user = null;
        }
    }

    // Demo data on first run
    private static async Task Seed(IUserRepository users, ISubjectRepository subjects, IGradeRepository grades)
    {
        if (await users.AnyAsync()) return;

        var teacher = new Teacher { FullName = "Ihor", Email = "teacher@school.lt", PasswordHash = PasswordHasher.Hash("teacher123") };
        var student = new Student { FullName = "Artem", Email = "student@school.lt", ClassName = "11A", PasswordHash = PasswordHasher.Hash("student123") };
        var math = new Subject { Name = "Math" };

        await users.AddAsync(new Admin { FullName = "System Admin", Email = "admin@school.lt", PasswordHash = PasswordHasher.Hash("admin123") });
        await users.AddAsync(teacher);
        await users.AddAsync(student);
        await subjects.AddAsync(math);
        await grades.AddAsync(new Grade { StudentId = student.Id, SubjectId = math.Id, TeacherId = teacher.Id, Value = 10 });
    }
}
