using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class TestAssignmentConfiguration : IEntityTypeConfiguration<TestAssignment>
    {
        public void Configure(EntityTypeBuilder<TestAssignment> builder)
        {
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.TestId, x.StudentId })
                .IsUnique();

            builder.ToTable("TestAssignments", table => table
                .HasCheckConstraint(
                    "CK_TestAssignments_AllowedLevels",
                    "\"AllowedLevels\" BETWEEN 1 AND 7"));

            builder.HasKey(assignment => assignment.Id);

            builder.Property(assignment => assignment.AssignedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.HasOne<Test>()
                .WithMany()
                .HasForeignKey(assignment => assignment.TestId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
