using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class ViolationConfiguration : IEntityTypeConfiguration<Violation>
    {
        public void Configure(EntityTypeBuilder<Violation> builder)
        {
            builder.HasKey(violation => violation.Id);

            builder.HasIndex(x => new { x.AttemptId, x.FocusRound, x.FocusEventId })
                .IsUnique();

            builder.Property(violation => violation.Description)
                .IsRequired();

            builder.Property(violation => violation.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.HasOne<TestAttempt>()
                .WithMany()
                .HasForeignKey(violation => violation.AttemptId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
