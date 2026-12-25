using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Configurations
{
    public class PuzzlePieceConfiguration : IEntityTypeConfiguration<PuzzlePiece>
    {
        public void Configure(EntityTypeBuilder<PuzzlePiece> builder)
        {
            builder.HasKey(piece => piece.Id);

            builder.Property(piece => piece.ImagePath)
                .IsRequired();

            builder.HasIndex(piece => new { piece.PuzzleSessionId, piece.PieceNumber })
                .IsUnique();

            builder.HasOne<PuzzleSession>()
                .WithMany()
                .HasForeignKey(piece => piece.PuzzleSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
