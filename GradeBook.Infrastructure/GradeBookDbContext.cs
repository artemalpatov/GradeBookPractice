using GradeBook.Domain;
using Microsoft.EntityFrameworkCore;

namespace GradeBook.Infrastructure;

public class GradeBookDbContext : DbContext
{
    public GradeBookDbContext(DbContextOptions<GradeBookDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Grade> Grades => Set<Grade>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Admin / Teacher / Student share one table "Users"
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
            e.HasOne(g => g.Student).WithMany().HasForeignKey(g => g.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(g => g.Subject).WithMany().HasForeignKey(g => g.SubjectId).OnDelete(DeleteBehavior.Restrict);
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
