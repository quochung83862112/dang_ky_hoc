
using Microsoft.EntityFrameworkCore;
using CourseCapacityEntity = CourseCapacity.Service.Models.CourseCapacity;

namespace CourseCapacity.Service.Data;

public class CapacityDbContext : DbContext
{
    public CapacityDbContext(
        DbContextOptions<CapacityDbContext> options)
        : base(options)
    {
    }

    public DbSet<CourseCapacityEntity> CourseCapacities =>
        Set<CourseCapacityEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CourseCapacityEntity>(entity =>
        {
            entity.ToTable("CourseCapacities", table =>
            {
                table.HasCheckConstraint(
                    "CK_CourseCapacities_Capacity",
                    "\"Capacity\" >= 0");

                table.HasCheckConstraint(
                    "CK_CourseCapacities_RegisteredCount",
                    "\"RegisteredCount\" >= 0 AND \"RegisteredCount\" <= \"Capacity\"");
            });

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.CourseId)
                .IsUnique();

            entity.Property(x => x.Capacity)
                .IsRequired();

            entity.Property(x => x.RegisteredCount)
                .IsRequired();

            entity.Ignore(x => x.RemainingSlots);
        });
    }
}
