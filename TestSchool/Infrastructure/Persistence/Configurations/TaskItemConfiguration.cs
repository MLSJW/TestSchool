using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
    {
        public void Configure(EntityTypeBuilder<TaskItem> builder)
        {
            builder.HasKey(item => item.Id);

            builder.Property(item => item.Condition)
                .IsRequired();

            builder.Property(item => item.CorrectAnswer)
                .IsRequired();

            builder.HasIndex(item => new { item.TopicId, item.Difficulty });

            builder.HasOne(item => item.Topic)
                .WithMany()
                .HasForeignKey(item => item.TopicId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
