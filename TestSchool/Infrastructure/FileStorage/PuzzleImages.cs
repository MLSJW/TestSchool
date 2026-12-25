using SkiaSharp;
using TestSchool.Application.Services;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.FileStorage
{
    public sealed class PuzzleImages(IWebHostEnvironment environment, IConfiguration configuration)
    {
        public const int MaxUploadBytes = 8 * 1024 * 1024;
        private readonly string root = Path.GetFullPath(configuration["PuzzleStorage:Path"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "Puzzles"), environment.ContentRootPath);
        public async Task<string> SaveOriginalAsync(IFormFile file, CancellationToken cancellationToken, int minimumSide = 100)
        {
            if (file.Length is < 1 or > MaxUploadBytes)
            {
                throw SchoolException.Invalid("Размер изображения должен быть от 1 байта до 8 МБ.");
            }

            using var stream = file.OpenReadStream();
            using var codec = SKCodec.Create(stream);
            if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            {
                throw SchoolException.Invalid("Загрузите изображение JPEG, PNG или WebP.");
            }

            var info = codec.Info;
            if (info.Width < minimumSide || info.Height < minimumSide || (long)info.Width * info.Height > 12_000_000)
            {
                throw SchoolException.Invalid($"Изображение должно быть не меньше {minimumSide} × {minimumSide} и не больше 12 мегапикселей.");
            }

            using var bitmap = SKBitmap.Decode(codec);
            if (bitmap is null)
            {
                throw SchoolException.Invalid("Не удалось прочитать изображение.");
            }

            Directory.CreateDirectory(root);
            var name = $"{Guid.NewGuid():N}.png";
            try
            {
                await SaveAsync(bitmap, name, cancellationToken);
            }
            catch
            {
                Delete(name);
                throw;
            }

            return name;
        }

        public async Task<List<PuzzlePiece>> CutAsync(Puzzle puzzle, PuzzleSession session, CancellationToken cancellationToken)
        {
            using var bitmap = SKBitmap.Decode(FullPath(puzzle.Path)) ?? throw SchoolException.Invalid("Исходное изображение пазла недоступно.");
            var pieces = new List<PuzzlePiece>();
            try
            {
                foreach (var rect in Rectangles(bitmap.Width, bitmap.Height, session.PieceCount))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var crop = new SKBitmap();
                    if (!bitmap.ExtractSubset(crop, rect))
                    {
                        throw new InvalidOperationException("Не удалось вырезать фрагмент.");
                    }

                    var path = $"{Guid.NewGuid():N}.png";
                    pieces.Add(new PuzzlePiece { PuzzleSessionId = session.Id, PieceNumber = pieces.Count + 1, X = rect.Left, Y = rect.Top, Width = rect.Width, Height = rect.Height, ImagePath = path });
                    await SaveAsync(crop, path, cancellationToken);
                }

                return pieces;
            }
            catch
            {
                foreach (var piece in pieces)
                {
                    Delete(piece.ImagePath);
                }

                throw;
            }
        }

        private static IEnumerable<SKRectI> Rectangles(int width, int height, int pieces)
        {
            var rows = (int)Math.Sqrt(pieces);
            for (var row = 0; row < rows; row++)
            {
                var columns = pieces / rows + (row < pieces % rows ? 1 : 0);
                for (var col = 0; col < columns; col++)
                {
                    yield return new SKRectI(col * width / columns, row * height / rows, (col + 1) * width / columns, (row + 1) * height / rows);
                }
            }
        }

        public string FullPath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath) || relativePath != Path.GetFileName(relativePath))
            {
                throw SchoolException.Missing();
            }

            return Path.Combine(root, relativePath);
        }

        public void Delete(string name) => File.Delete(FullPath(name));
        private async Task SaveAsync(SKBitmap bitmap, string name, CancellationToken cancellationToken)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100) ?? throw new InvalidOperationException("Не удалось сохранить изображение.");
            await using var target = File.Create(FullPath(name));
            await using var encoded = data.AsStream();
            await encoded.CopyToAsync(target, cancellationToken);
        }
    }
}
