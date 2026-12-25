using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExamBankSystem.Domain;

namespace ExamBankSystem.DataAccess;

public sealed class JsonFileRepository<T> : IRepository<T> where T : IIdentifiable
{
    private readonly string _filePath;
    private Dictionary<string, T> _cache = new(StringComparer.Ordinal);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonFileRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Đường dẫn tệp lưu trữ không được rỗng.", nameof(filePath));
        _filePath = filePath;
        Load();
    }

    private void Load()
    {
        if (!File.Exists(_filePath))
        {
            _cache = new Dictionary<string, T>(StringComparer.Ordinal);
            return;
        }

        try
        {
            string json = File.ReadAllText(_filePath, new UTF8Encoding(false, true));
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException($"Tệp dữ liệu '{_filePath}' bị rỗng hoặc hỏng.");

            var list = JsonSerializer.Deserialize<List<T>>(json, JsonOptions)
                ?? throw new InvalidDataException($"Không thể đọc danh sách dữ liệu từ '{_filePath}'.");

            var loaded = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var item in list)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.Id))
                    throw new InvalidDataException($"Phát hiện bản ghi thiếu Id trong '{_filePath}'.");
                if (!loaded.TryAdd(item.Id, item))
                    throw new InvalidDataException($"Phát hiện trùng Id '{item.Id}' trong '{_filePath}'.");
            }
            _cache = loaded;
        }
        catch (Exception ex) when (ex is JsonException or IOException or InvalidDataException or DecoderFallbackException or ArgumentException or InvalidOperationException)
        {
            // D18: Báo lỗi rõ, không âm thầm ghi đè tệp hỏng
            throw new InvalidDataException($"Lỗi đọc dữ liệu JSON từ '{_filePath}': {ex.Message}", ex);
        }
    }

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (string.IsNullOrWhiteSpace(item.Id))
            throw new ArgumentException("Id của đối tượng không được rỗng.");
        if (_cache.ContainsKey(item.Id))
            throw new InvalidOperationException($"Bản ghi với Id '{item.Id}' đã tồn tại.");

        var staged = new Dictionary<string, T>(_cache, StringComparer.Ordinal) { [item.Id] = Copy(item) };
        SaveAtomic(staged.Values);
        _cache = staged; // D18: Chỉ cập nhật cache sau khi ghi đĩa thành công
    }

    public void Update(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_cache.ContainsKey(item.Id))
            throw new KeyNotFoundException($"Không tìm thấy bản ghi với Id '{item.Id}' để cập nhật.");

        var staged = new Dictionary<string, T>(_cache, StringComparer.Ordinal) { [item.Id] = Copy(item) };
        SaveAtomic(staged.Values);
        _cache = staged;
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || !_cache.ContainsKey(id))
            return false;

        var staged = new Dictionary<string, T>(_cache, StringComparer.Ordinal);
        staged.Remove(id);
        SaveAtomic(staged.Values);
        _cache = staged;
        return true;
    }

    public T? FindById(string id) =>
        !string.IsNullOrWhiteSpace(id) && _cache.TryGetValue(id, out var item) ? Copy(item) : default;

    public IReadOnlyList<T> GetAll() => _cache.Values.Select(Copy).ToList().AsReadOnly();

    private static T Copy(T item)
    {
        if (item is Exam or QuestionBank) return item;
        var copy = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(item, JsonOptions), JsonOptions);
        if (copy is null) throw new InvalidDataException("Không thể sao chép dữ liệu.");
        return copy;
    }

    private void SaveAtomic(IEnumerable<T> items)
    {
        string? dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        string tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            string json = JsonSerializer.Serialize(items.ToList(), JsonOptions);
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
