using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Infrastructure.Persistence;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Application.Services
{
    public sealed class StudentAccounts(AppDbContext database, UserManager<ApplicationUser> users)
    {
        public const int MaxCsvBytes = CsvFile.MaxBytes;

        public async Task<StudentDto[]> ListAsync(long teacher, CancellationToken cancellationToken) =>
            await database.Users
                .AsNoTracking()
                .Where(x => x.TeacherId == teacher && !x.IsArchived)
                .OrderBy(x => x.LastName)
                .ThenBy(x => x.FirstName)
                .Select(x => new StudentDto(x.Id, x.UserName!, x.FirstName, x.LastName, x.IsActive))
                .ToArrayAsync(cancellationToken);

        public async Task<StudentDto> CreateAsync(long teacher, StudentRequest input, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var student = await CreateStudentAsync(teacher, input);
            await transaction.CommitAsync(cancellationToken);
            return ToDto(student);
        }

        public async Task<int> ImportAsync(long teacher, IFormFile file, CancellationToken cancellationToken)
        {
            var rows = await CsvFile.ReadAsync(file, ["FirstName", "LastName", "Login", "Password"], 100, cancellationToken);
            var students = new List<(long Line, StudentRequest Request)>();
            var logins = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (line, fields) in rows)
            {
                var input = new StudentRequest(fields[2].Trim(), fields[0].Trim(), fields[1].Trim(), fields[3]);
                if (input.Login.Length is 0 or > 256
                    || input.FirstName.Length is 0 or > 100
                    || input.LastName.Length is 0 or > 100
                    || input.Password.Length is 0 or > 256
                    || string.IsNullOrWhiteSpace(input.Password)
                    || input.Password.Contains('\r')
                    || input.Password.Contains('\n')
                    || fields.Any(value => value.Contains('\0')))
                {
                    throw SchoolException.Invalid($"Строка {line}: заполните все поля и проверьте их длину.");
                }

                if (!logins.Add(users.NormalizeName(input.Login)!))
                {
                    throw SchoolException.Invalid($"Строка {line}: логин повторяется в файле.");
                }

                students.Add((line, input));
            }

            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            foreach (var (line, input) in students)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await CreateStudentAsync(teacher, input);
                }
                catch (SchoolException error)
                {
                    throw SchoolException.Invalid($"Строка {line}: {error.Message}");
                }
            }

            await transaction.CommitAsync(cancellationToken);
            return students.Count;
        }

        private async Task<ApplicationUser> CreateStudentAsync(long teacher, StudentRequest input)
        {
            var login = input.Login.Trim();
            var existing = await users.FindByNameAsync(login);
            if (existing is { IsArchived: true, IsActive: false } && existing.TeacherId == teacher)
            {
                await ReleaseLoginAsync(existing);
            }

            var student = new ApplicationUser
            {
                UserName = login,
                FirstName = input.FirstName.Trim(),
                LastName = input.LastName.Trim(),
                TeacherId = teacher,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            SchoolException.Check(await users.CreateAsync(student, input.Password));
            SchoolException.Check(await users.AddToRoleAsync(student, AppRoles.Student));
            return student;
        }

        public async Task<StudentDto> UpdateAsync(long teacher, long id, StudentUpdate input, CancellationToken cancellationToken)
        {
            var student = await FindAsync(teacher, id, cancellationToken);
            student.FirstName = input.FirstName.Trim();
            student.LastName = input.LastName.Trim();
            student.UpdatedAt = DateTimeOffset.UtcNow;
            if (student.IsActive != input.IsActive)
            {
                student.IsActive = input.IsActive;
                SchoolException.Check(await users.UpdateSecurityStampAsync(student));
            }
            else
            {
                SchoolException.Check(await users.UpdateAsync(student));
            }

            return ToDto(student);
        }

        public async Task ResetAsync(long teacher, long id, string password, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var student = await FindAsync(teacher, id, cancellationToken);
            var token = await users.GeneratePasswordResetTokenAsync(student);
            SchoolException.Check(await users.ResetPasswordAsync(student, token, password));
            SchoolException.Check(await users.SetLockoutEndDateAsync(student, null));
            SchoolException.Check(await users.ResetAccessFailedCountAsync(student));
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DeleteAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            var student = await FindAsync(teacher, id, cancellationToken);
            student.IsArchived = true;
            student.IsActive = false;
            await ReleaseLoginAsync(student);
        }

        private async Task ReleaseLoginAsync(ApplicationUser student)
        {
            student.UserName = $"archived-{student.Id}-{Guid.NewGuid():N}";
            student.UpdatedAt = DateTimeOffset.UtcNow;
            SchoolException.Check(await users.UpdateSecurityStampAsync(student));
        }

        private async Task<ApplicationUser> FindAsync(long teacher, long id, CancellationToken cancellationToken) =>
            await database.Users
                .SingleOrDefaultAsync(x => x.TeacherId == teacher && x.Id == id && !x.IsArchived, cancellationToken)
                ?? throw SchoolException.Missing();

        private static StudentDto ToDto(ApplicationUser student) =>
            new(student.Id, student.UserName!, student.FirstName, student.LastName, student.IsActive);
    }
}
