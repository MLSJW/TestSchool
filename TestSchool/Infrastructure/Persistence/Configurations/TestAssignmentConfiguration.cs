using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class TestAssignmentConfiguration : IEntityTypeConfiguration<TestAssignment>
    {
        public void Configure(EntityTypeBuilder<TestAssignment> builder)
        {
            builder.HasKey(assignment => assignment.Id);

            builder.Property(assignment => assignment.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.HasOne<Test>()
                .WithMany()
                .HasForeignKey(assignment => assignment.TestId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
