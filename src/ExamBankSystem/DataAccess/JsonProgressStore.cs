using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExamBankSystem.Domain;

namespace ExamBankSystem.DataAccess;

public sealed class JsonProgressStore : IProgressStore
{
    private readonly string _filePath;
    private readonly object _syncRoot = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonProgressStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Đường dẫn tệp ProgressData không được rỗng.", nameof(filePath));
        _filePath = filePath;
    }

    public ProgressData Load()
    {
        lock (_syncRoot)
        {
            if (!File.Exists(_filePath))
                return new ProgressData();

            try
            {
                string json = File.ReadAllText(_filePath, new UTF8Encoding(false, true));
                if (string.IsNullOrWhiteSpace(json))
                    throw new InvalidDataException($"Tệp tiến độ '{_filePath}' bị rỗng hoặc hỏng.");

                var data = JsonSerializer.Deserialize<ProgressData>(json, JsonOptions)
                    ?? throw new InvalidDataException($"Không thể phân tích ProgressData từ '{_filePath}'.");

                data.Attempts ??= new();
                data.Results ??= new();
                data.WrongQuestions ??= new();
                data.Statistics ??= new();
                data.Statistics.NormalizeComparers();
                return data;
            }
            catch (Exception ex) when (ex is JsonException or IOException or InvalidDataException or DecoderFallbackException or ArgumentException or InvalidOperationException)
            {
                throw new InvalidDataException($"Lỗi đọc dữ liệu tiến độ từ '{_filePath}': {ex.Message}", ex);
            }
        }
    }

    public void Save(ProgressData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        lock (_syncRoot)
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                string json = JsonSerializer.Serialize(data, JsonOptions);
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
                throw;
            }
        }
    }

    public TResult ExecuteAtomic<TResult>(Func<ProgressData, TResult> action)
    {
        lock (_syncRoot)
        {
            var data = Load();
            var result = action(data);
            Save(data); // D19: Lưu toàn bộ ProgressData bằng 1 lần ghi file tạm -> thay thế file chính
            return result;
        }
    }

    public void ExecuteAtomic(Action<ProgressData> action)
    {
        ExecuteAtomic(data =>
        {
            action(data);
            return true;
        });
    }
}
