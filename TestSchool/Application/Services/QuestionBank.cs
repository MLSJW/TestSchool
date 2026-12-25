using Microsoft.EntityFrameworkCore;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Domain.Enums;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence;

namespace TestSchool.Application.Services
{
    public sealed class QuestionBank(AppDbContext database, PuzzleImages images)
    {
        public const int MaxCsvBytes = CsvFile.MaxBytes;
        private const int MaxCsvItems = 2000;

        public Task<TopicDto[]> TopicsAsync(long teacher, CancellationToken cancellationToken) =>
            database.Topics
                .Where(x => x.TeacherId == teacher)
                .OrderBy(x => x.TopicName)
                .Select(x => new TopicDto(x.Id, x.TopicName))
                .ToArrayAsync(cancellationToken);

        public async Task<TopicDto> SaveTopicAsync(long teacher, long? id, TopicRequest request, CancellationToken cancellationToken)
        {
            var topic = id is long existing ? await TopicAsync(teacher, existing, cancellationToken) : new Topic
            {
                TeacherId = teacher
            };
            topic.TopicName = request.Name.Trim();
            if (id is null)
            {
                database.Topics.Add(topic);
            }

            await database.SaveChangesAsync(cancellationToken);
            return new TopicDto(topic.Id, topic.TopicName);
        }

        public async Task DeleteTopicAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            var topic = await TopicAsync(teacher, id, cancellationToken);
            if (await database.TaskItems.AnyAsync(x => x.TopicId == id, cancellationToken)
                || await database.TestTasks.AnyAsync(x => x.TopicId == id, cancellationToken))
            {
                throw SchoolException.Conflict("Тема используется в банке или самостоятельной.");
            }

            database.Topics.Remove(topic);
            await database.SaveChangesAsync(cancellationToken);
        }

        public Task<BankItemDto[]> ItemsAsync(long teacher, long? topic, CancellationToken cancellationToken) =>
            database.TaskItems
                .Where(x => !x.IsArchived && x.Topic.TeacherId == teacher && (topic == null || x.TopicId == topic))
                .OrderBy(x => x.TopicId)
                .ThenBy(x => x.Id)
                .Select(x => new BankItemDto(
                    x.Id,
                    x.TopicId,
                    x.Difficulty,
                    x.Condition,
                    x.CorrectAnswer,
                    x.ImagePath != null))
                .ToArrayAsync(cancellationToken);

        public async Task<BankItemDto> AddItemAsync(long teacher, BankItemRequest request, IFormFile? image, CancellationToken cancellationToken)
        {
            var condition = request.Condition?.Trim() ?? string.Empty;
            if (condition.Length == 0 && image is null)
            {
                throw SchoolException.Invalid("Введите условие или прикрепите изображение.");
            }

            var topic = await TopicAsync(teacher, request.TopicId, cancellationToken);
            var path = image is null ? null : await images.SaveOriginalAsync(image, cancellationToken, minimumSide: 1);
            var item = new TaskItem
            {
                TopicId = topic.Id,
                Difficulty = request.Difficulty!.Value,
                Condition = condition,
                ImagePath = path,
                CorrectAnswer = request.CorrectAnswer.Trim()
            };
            try
            {
                database.TaskItems.Add(item);
                await database.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                if (path is not null)
                {
                    images.Delete(path);
                }

                throw;
            }

            return new BankItemDto(item.Id, item.TopicId, item.Difficulty, item.Condition, item.CorrectAnswer, path is not null);
        }

        public async Task<int> ImportAsync(long teacher, long topicId, IFormFile file, CancellationToken cancellationToken)
        {
            await TopicAsync(teacher, topicId, cancellationToken);
            var rows = await CsvFile.ReadAsync(file, ["Difficulty", "Condition", "CorrectAnswer"], MaxCsvItems, cancellationToken);
            var items = new List<TaskItem>();
            foreach (var (line, fields) in rows)
            {
                var difficulty = Array.Find(Enum.GetNames<DifficultyLevel>(), name => name.Equals(fields[0].Trim(), StringComparison.OrdinalIgnoreCase));
                if (difficulty is null)
                {
                    throw SchoolException.Invalid($"Строка {line}: сложность должна быть Easy, Medium или Hard.");
                }

                var condition = fields[1].Trim();
                var answer = fields[2].Trim();
                if (condition.Length is 0 or > 8000 || answer.Length is 0 or > 2000 || condition.Contains('\0') || answer.Contains('\0'))
                {
                    throw SchoolException.Invalid($"Строка {line}: проверьте условие (до 8000 символов) и ответ (до 2000 символов).");
                }

                items.Add(new TaskItem
                {
                    TopicId = topicId,
                    Difficulty = Enum.Parse<DifficultyLevel>(difficulty),
                    Condition = condition,
                    CorrectAnswer = answer
                });
            }

            database.TaskItems.AddRange(items);
            await database.SaveChangesAsync(cancellationToken);
            return items.Count;
        }

        public async Task DeleteItemAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            if (await ArchiveAsync(teacher, id, null, cancellationToken) == 0)
            {
                throw SchoolException.Missing();
            }
        }

        public Task<int> ArchiveAsync(long teacher, long? id, long? topic, CancellationToken cancellationToken) =>
            database.TaskItems
                .Where(x => !x.IsArchived
                    && x.Topic.TeacherId == teacher
                    && (id == null || x.Id == id)
                    && (topic == null || x.TopicId == topic))
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsArchived, true), cancellationToken);

        public async Task<string> ImageAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            var path = await database.TaskItems
                .Where(x => !x.IsArchived && x.Id == id && x.Topic.TeacherId == teacher)
                .Select(x => x.ImagePath)
                .SingleOrDefaultAsync(cancellationToken);

            if (path is null || !File.Exists(images.FullPath(path)))
            {
                throw SchoolException.Missing();
            }

            return images.FullPath(path);
        }

        private async Task<Topic> TopicAsync(long teacher, long id, CancellationToken cancellationToken) =>
            await database.Topics
                .SingleOrDefaultAsync(x => x.Id == id && x.TeacherId == teacher, cancellationToken)
                ?? throw SchoolException.Missing();
    }
}
