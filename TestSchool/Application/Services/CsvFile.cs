using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace TestSchool.Application.Services
{
    internal static class CsvFile
    {
        public const int MaxBytes = 2 * 1024 * 1024;
        public static async Task<List<(long Line, string[] Fields)>> ReadAsync(IFormFile file, string[] columns, int maxRows, CancellationToken cancellationToken)
        {
            if (file.Length == 0 || file.Length > MaxBytes)
            {
                throw SchoolException.Invalid("Выберите непустой CSV-файл размером до 2 МБ.");
            }

            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            var rows = new List<(long Line, string[] Fields)>();
            try
            {
                using var stream = file.OpenReadStream();
                using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: false);
                var firstLine = (await reader.ReadLineAsync(cancellationToken))
                    ?.TrimStart('\uFEFF') ?? "";
                var delimiter = firstLine.Contains(';') ? ";" : ",";
                using var headerParser = new TextFieldParser(new StringReader(firstLine));
                headerParser.SetDelimiters(delimiter);
                var header = headerParser.ReadFields();
                if (header is null || !header.SequenceEqual(columns, StringComparer.OrdinalIgnoreCase))
                {
                    throw SchoolException.Invalid($"Первая строка CSV должна содержать: {string.Join(delimiter, columns)}.");
                }

                using var parser = new TextFieldParser(reader);
                parser.SetDelimiters(delimiter);
                parser.TrimWhiteSpace = false;
                while (!parser.EndOfData)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var line = parser.LineNumber + 1;
                    var fields = parser.ReadFields();
                    if (fields is null || fields.Length != columns.Length)
                    {
                        throw SchoolException.Invalid($"Строка {line}: ожидается {columns.Length} столбцов.");
                    }

                    if (rows.Count == maxRows)
                    {
                        throw SchoolException.Invalid($"В CSV должно быть не больше {maxRows} строк с данными.");
                    }

                    rows.Add((line, fields));
                }
            }
            catch (MalformedLineException)
            {
                throw SchoolException.Invalid("Некорректный CSV. Проверьте разделители и кавычки.");
            }
            catch (DecoderFallbackException)
            {
                throw SchoolException.Invalid("Сохраните CSV в кодировке UTF-8.");
            }

            if (rows.Count == 0)
            {
                throw SchoolException.Invalid("Добавьте в CSV хотя бы одну строку с данными.");
            }

            return rows;
        }
    }
}
