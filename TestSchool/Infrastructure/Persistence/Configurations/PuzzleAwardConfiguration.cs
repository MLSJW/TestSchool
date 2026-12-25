using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class PuzzleAwardConfiguration : IEntityTypeConfiguration<PuzzleAward>
    {
        public void Configure(EntityTypeBuilder<PuzzleAward> builder)
        {
            builder.HasIndex(x => x.PuzzlePieceId)
                .IsUnique();

            builder.HasIndex(x => x.TestAttemptedId)
                .IsUnique();

            builder.HasKey(award => award.Id);

            builder.Property(award => award.AwardedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.HasOne<TestAttempt>()
                .WithMany()
                .HasForeignKey(award => award.TestAttemptedId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<PuzzlePiece>()
                .WithMany()
                .HasForeignKey(award => award.PuzzlePieceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
