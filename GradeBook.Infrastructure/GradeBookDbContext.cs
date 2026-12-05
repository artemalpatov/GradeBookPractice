using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;

namespace GradeBook.Infrastructure;

public class GradeBookDbContext : DbContext
{
    public GradeBookDbContext(DbContextOptions<GradeBookDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<SchoolClass> Classes => Set<SchoolClass>();
    public DbSet<TeachingAssignment> TeachingAssignments => Set<TeachingAssignment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasDiscriminator<string>("UserType")
                .HasValue<Admin>("Admin")
                .HasValue<Teacher>("Teacher")
                .HasValue<Student>("Student");
        });

        b.Entity<Grade>(e =>
        {
            e.HasOne(g => g.Student).WithMany().HasForeignKey(g => g.StudentId).OnDelete(DeleteBehavior.Cascade);   // When a student is deleted, their grades are also deleted
            e.HasOne(g => g.Subject).WithMany().HasForeignKey(g => g.SubjectId).OnDelete(DeleteBehavior.Restrict);  // When a subject is deleted, grades are not deleted (restrict)
            e.HasOne<User>().WithMany().HasForeignKey(g => g.TeacherId).OnDelete(DeleteBehavior.Restrict);  // When a teacher is deleted, grades are not deleted (restrict)
            e.ToTable("Grades", t => t.HasCheckConstraint("CK_Grades_Value", "\"Value\" BETWEEN 1 AND 10"));
        });

        b.Entity<SchoolClass>().HasIndex(c => c.Name).IsUnique();
        b.Entity<Subject>().HasIndex(s => s.Name).IsUnique();

        b.Entity<Student>().HasOne(s => s.Class).WithMany().HasForeignKey(s => s.ClassId).OnDelete(DeleteBehavior.SetNull);     // When a class is deleted, students are not deleted, but their ClassId is set to null

        b.Entity<TeachingAssignment>(e =>
        {
            e.HasIndex(a => new { a.TeacherId, a.SubjectId, a.ClassId }).IsUnique();
            e.HasOne(a => a.Teacher).WithMany().HasForeignKey(a => a.TeacherId).OnDelete(DeleteBehavior.Cascade);   // When a teacher is deleted, their teaching assignments are also deleted
            e.HasOne(a => a.Subject).WithMany().HasForeignKey(a => a.SubjectId).OnDelete(DeleteBehavior.Restrict);  // When a subject is deleted, teaching assignments are not deleted (restrict)
            e.HasOne(a => a.Class).WithMany().HasForeignKey(a => a.ClassId).OnDelete(DeleteBehavior.Cascade);    // When a class is deleted, their teaching assignments are also deleted
        });
    }
}

/// <summary>Creates a short-lived DbContext per operation.</summary>
public class GradeBookDbContextFactory : IDbContextFactory<GradeBookDbContext>
{
    private readonly DbContextOptions<GradeBookDbContext> _options;

    public GradeBookDbContextFactory(string connectionString) =>
        _options = new DbContextOptionsBuilder<GradeBookDbContext>().UseSqlite(connectionString).Options;

    public GradeBookDbContext CreateDbContext() => new(_options);

    public void EnsureCreated()
    {
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }
}
