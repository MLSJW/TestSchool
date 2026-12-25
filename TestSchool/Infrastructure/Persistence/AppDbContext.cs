using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence
{
    public class ApplicationRole : IdentityRole<long>
    {
    }

    public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, long>
    {
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<AttemptTaskOption> AttemptTaskOptions { get; set; }
        public DbSet<Puzzle> Puzzles { get; set; }
        public DbSet<PuzzleAward> PuzzleAwards { get; set; }
        public DbSet<PuzzlePiece> PuzzlePieces { get; set; }
        public DbSet<PuzzleSession> PuzzleSessions { get; set; }
        public DbSet<TaskItem> TaskItems { get; set; }
        public DbSet<Test> Tests { get; set; }
        public DbSet<TestAssignment> TestAssignments { get; set; }
        public DbSet<TestAttempt> TestAttempts { get; set; }
        public DbSet<TestTask> TestTasks { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<Violation> Violations { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
