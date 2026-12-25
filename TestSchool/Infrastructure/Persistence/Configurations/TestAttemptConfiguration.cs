using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class TestAttemptConfiguration : IEntityTypeConfiguration<TestAttempt>
    {
        public void Configure(EntityTypeBuilder<TestAttempt> builder)
        {
            builder.HasIndex(x => x.TestAssignmentId)
                .IsUnique();

            builder.HasIndex(x => new { x.Status, x.OverallDeadlineAt });

            builder.HasKey(attempt => attempt.Id);

            builder.HasOne<TestAssignment>()
                .WithMany()
                .HasForeignKey(attempt => attempt.TestAssignmentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
