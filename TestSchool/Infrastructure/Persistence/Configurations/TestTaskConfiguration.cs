using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class TestTaskConfiguration : IEntityTypeConfiguration<TestTask>
    {
        public void Configure(EntityTypeBuilder<TestTask> builder)
        {
            builder.HasOne<Topic>()
                .WithMany()
                .HasForeignKey(x => x.TopicId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasKey(task => task.Id);

            builder.HasIndex(task => new { task.TestId, task.TaskNumber })
                .IsUnique();

            builder.HasOne<Test>()
                .WithMany()
                .HasForeignKey(task => task.TestId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
