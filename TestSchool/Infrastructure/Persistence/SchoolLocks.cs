using Microsoft.EntityFrameworkCore;

namespace TestSchool.Infrastructure.Persistence
{
    internal static class SchoolLocks
    {
        public static Task<int> StudentAsync(this AppDbContext database, long id, CancellationToken cancellationToken) => database.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"AspNetUsers\" WHERE \"Id\" = {id} FOR UPDATE", cancellationToken);
        public static Task<int> AssignmentAsync(this AppDbContext database, long id, CancellationToken cancellationToken) => database.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"TestAssignments\" WHERE \"Id\" = {id} FOR UPDATE", cancellationToken);
        public static Task<int> SessionAsync(this AppDbContext database, long id, CancellationToken cancellationToken) => database.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"PuzzleSessions\" WHERE \"Id\" = {id} FOR UPDATE", cancellationToken);
        public static Task<int> TestAsync(this AppDbContext database, long id, CancellationToken cancellationToken) => database.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Tests\" WHERE \"Id\" = {id} FOR UPDATE", cancellationToken);
    }
}
