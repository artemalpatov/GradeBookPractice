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
        ISchoolClassRepository classes = new SqlClassRepository(dbFactory);
        ITeachingAssignmentRepository assignments = new SqlTeachingAssignmentRepository(dbFactory);

        var auth = new AuthService(users);
        var gradeService = new GradeService(grades, users, assignments);
        var userService = new UserService(users);
        var teachingService = new TeachingService(assignments);

        Seed(users, subjects, grades, classes, assignments).GetAwaiter().GetResult();

        User? user = null;
        var savedEmail = SessionManager.GetSavedEmail();
        if(!string.IsNullOrEmpty(savedEmail)) user = auth.RestoreAsync(savedEmail).GetAwaiter().GetResult();

        while (true)
        {
            if (user is null)
            {
                using var login = new LoginForm(auth);
                if (login.ShowDialog() != DialogResult.OK) break;
                user = login.LoggedIn;
            }
            using var main = new MainForm(user!, users, gradeService, subjects, classes, userService, teachingService);
            Application.Run(main);

            if (!main.LogoutRequested) return;
            SessionManager.Clear();
            user = null;
        }
    }

    // Demo data on first run
    private static async Task Seed(IUserRepository users, ISubjectRepository subjects, IGradeRepository grades, ISchoolClassRepository classes, ITeachingAssignmentRepository assignments)
    {
        if (await users.AnyAsync()) return;

        var class11A = new SchoolClass { Name = "11A" };
        await classes.AddAsync(class11A );

        var teacher = new Teacher { FullName = "Math Teacher", Email = "teacher@school.lt", PasswordHash = PasswordHasher.Hash("teacher123") };
        var teacher2 = new Teacher { FullName = "Physics Teacher", Email = "physics@school.lt", PasswordHash = PasswordHasher.Hash("teacher123")};
        var student = new Student { FullName = "Artem", Email = "artem@school.lt", ClassId = class11A.Id, PasswordHash = PasswordHasher.Hash("student123") };
        var student2 = new Student { FullName = "Nikita", Email = "nikita@school.lt", ClassId = class11A.Id , PasswordHash = PasswordHasher.Hash("student123") };
        var math = new Subject { Name = "Math" };
        var physics = new Subject { Name = "Physics" };
        var chemistry = new Subject { Name = "Chemistry" };

        await users.AddAsync(new Admin { FullName = "System Admin", Email = "admin@school.lt", PasswordHash = PasswordHasher.Hash("admin123") });
        await users.AddAsync(teacher);
        await users.AddAsync(teacher2);
        await users.AddAsync(student);
        await users.AddAsync(student2);
        await subjects.AddAsync(math);
        await subjects.AddAsync(physics);
        await subjects.AddAsync(chemistry);

        await grades.AddAsync(new Grade { StudentId = student.Id, SubjectId = math.Id, TeacherId = teacher.Id, Value = 10 });
        await grades.AddAsync(new Grade { StudentId = student2.Id, SubjectId = math.Id, TeacherId = teacher.Id, Value = 10 });
        await grades.AddAsync(new Grade { StudentId = student.Id, SubjectId = physics.Id, TeacherId = teacher2.Id, Value = 9 });
        await grades.AddAsync(new Grade { StudentId = student2.Id, SubjectId = physics.Id, TeacherId = teacher2.Id, Value = 8 });

        await assignments.AddAsync(new TeachingAssignment { TeacherId = teacher.Id, SubjectId = math.Id, ClassId = class11A.Id });
        await assignments.AddAsync(new TeachingAssignment { TeacherId = teacher2.Id, SubjectId = physics.Id, ClassId = class11A.Id });
    }
}
