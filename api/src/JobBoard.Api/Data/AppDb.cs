using Microsoft.EntityFrameworkCore;

namespace JobBoard.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Application> Applications => Set<Application>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>().HasIndex(u => u.Email).IsUnique();
        mb.Entity<Job>().HasIndex(j => j.IsActive);
        mb.Entity<Job>().HasIndex(j => j.CreatedAt);
        mb.Entity<Application>().HasIndex(a => new { a.JobId, a.CandidateId }).IsUnique();
        if (!Database.IsNpgsql())
            mb.Entity<Job>().Ignore(j => j.SearchVector);
        if (Database.IsNpgsql())
        {
            mb.Entity<Job>().HasGeneratedTsVectorColumn(
                j => j.SearchVector!,
                "english",
                j => new { j.Title, j.Company, j.Location, j.Description, j.Requirements })
              .HasIndex(j => j.SearchVector)
              .HasMethod("GIN");
        }
    }
}
