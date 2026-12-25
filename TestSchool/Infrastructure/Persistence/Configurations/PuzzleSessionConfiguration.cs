using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class PuzzleSessionConfiguration : IEntityTypeConfiguration<PuzzleSession>
    {
        public void Configure(EntityTypeBuilder<PuzzleSession> builder)
        {
            builder.HasIndex(x => x.TestId)
                .IsUnique();

            builder.HasKey(session => session.Id);

            builder.HasOne<Test>()
                .WithMany()
                .HasForeignKey(session => session.TestId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Puzzle>()
                .WithMany()
                .HasForeignKey(session => session.PuzzleId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
