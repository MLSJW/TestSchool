using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class AttemptTaskOptionConfiguration : IEntityTypeConfiguration<AttemptTaskOption>
    {
        public void Configure(EntityTypeBuilder<AttemptTaskOption> builder)
        {
            builder.HasOne<TaskItem>()
                .WithMany()
                .HasForeignKey(x => x.TaskItemId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.AttemptId, x.TaskItemId })
                .IsUnique();

            builder.HasIndex(x => new { x.AttemptId, x.TestTaskId, x.Difficulty })
                .IsUnique()
                .HasFilter("\"TaskItemId\" IS NOT NULL");

            builder.HasIndex(x => x.AttemptId)
                .IsUnique()
                .HasFilter("\"Status\" = 1");

            builder.HasIndex(x => new { x.Status, x.DeadlineAt });

            builder.HasKey(option => option.Id);

            builder.HasIndex(option => new { option.AttemptId, option.TestTaskId });

            builder.HasOne<TestAttempt>()
                .WithMany()
                .HasForeignKey(option => option.AttemptId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<TestTask>()
                .WithMany()
                .HasForeignKey(option => option.TestTaskId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
