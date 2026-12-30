using Microsoft.EntityFrameworkCore;
using Registration.API.Models;
using RegistrationEntity = Registration.API.Models.Registration;

namespace Registration.API.Data;

public class RegistrationDbContext : DbContext
{
    public RegistrationDbContext(DbContextOptions<RegistrationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Student> Students => Set<Student>();

    public DbSet<RegistrationEntity> Registrations => Set<RegistrationEntity>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.EntityType)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Action)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.DetailsJson)
                .HasColumnType("jsonb");

            entity.HasIndex(x => x.CreatedAt);
            entity.HasIndex(x => x.EntityId);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses", table =>
            {
                table.HasCheckConstraint(
                    "CK_Courses_Credits",
                    "\"Credits\" > 0 AND \"Credits\" <= 10");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CourseCode)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(x => x.CourseCode)
                .IsUnique();
        });

        modelBuilder.Entity<RegistrationEntity>(entity =>
        {
            entity.ToTable("Registrations");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(x => x.CourseId);

            entity.HasIndex(x => new { x.StudentId, x.CourseId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Registered'");

            entity.HasOne(x => x.Course)
                .WithMany(x => x.Registrations)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Student)
                .WithMany(x => x.Registrations)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.StudentCode)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(x => x.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(x => x.Email)
                .IsUnique();

            entity.HasIndex(x => x.StudentCode)
                .IsUnique();
        });
    }
}
