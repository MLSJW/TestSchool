using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class AttemptTaskOptionConfiguration : IEntityTypeConfiguration<AttemptTaskOption>
    {
        public void Configure(EntityTypeBuilder<AttemptTaskOption> builder)
        {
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
