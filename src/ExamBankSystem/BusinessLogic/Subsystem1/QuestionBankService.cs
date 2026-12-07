using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem1;

public interface IQuestionBankService
{
    QuestionBank ImportBank(string name, string filePath, FileFormat format, QuestionType type);
    IReadOnlyList<QuestionBank> GetAllBanks();
    QuestionBank? GetBankById(string bankId);
    Question? GetQuestionById(QuestionRef qRef);
    IReadOnlyList<Question> SearchQuestions(string keyword, IReadOnlyCollection<string>? bankIds = null);
}

public sealed class QuestionBankService : IQuestionBankService
{
    private readonly IRepository<QuestionBank> _bankRepo;
    private readonly Dictionary<FileFormat, IQuestionFileParser> _parsers;

    public QuestionBankService(IRepository<QuestionBank> bankRepo, IEnumerable<IQuestionFileParser> parsers)
    {
        _bankRepo = bankRepo ?? throw new ArgumentNullException(nameof(bankRepo));
        _parsers = (parsers ?? throw new ArgumentNullException(nameof(parsers)))
            .ToDictionary(p => p.SupportedFormat);
    }

    public QuestionBank ImportBank(string name, string filePath, FileFormat format, QuestionType type)
    {
        string trimmedName = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName))
            throw new ArgumentException("Tên ngân hàng đề không được rỗng.");

        if (_bankRepo.GetAll().Any(b => string.Equals(b.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Tên ngân hàng đề '{trimmedName}' đã tồn tại.");

        if (!_parsers.TryGetValue(format, out var parser))
            throw new NotSupportedException($"Định dạng tệp '{format}' không được hỗ trợ.");

        // D13: Sinh BankId trước khi parse; toàn bộ lỗi trong parse sẽ hủy nạp nguyên tử
        string bankId = $"BANK-{Guid.NewGuid():N}"[..13];
        var questions = parser.Parse(filePath, type, bankId);

        if (questions.Count == 0)
            throw new InvalidOperationException("Không có câu hỏi hợp lệ nào được nạp.");

        var bank = new QuestionBank(bankId, trimmedName, DateTime.UtcNow, questions);
        _bankRepo.Add(bank);
        return bank;
    }

    public IReadOnlyList<QuestionBank> GetAllBanks() => _bankRepo.GetAll();

    public QuestionBank? GetBankById(string bankId) => _bankRepo.FindById(bankId);

    public Question? GetQuestionById(QuestionRef qRef)
    {
        ArgumentNullException.ThrowIfNull(qRef);
        var bank = _bankRepo.FindById(qRef.BankId);
        return bank?.Questions.FirstOrDefault(q => string.Equals(q.Id, qRef.QuestionId, StringComparison.Ordinal));
    }

    public IReadOnlyList<Question> SearchQuestions(string keyword, IReadOnlyCollection<string>? bankIds = null)
    {
        string trimmed = keyword?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new ArgumentException("Từ khóa tìm kiếm không được rỗng.");

        IEnumerable<QuestionBank> banks = _bankRepo.GetAll();
        if (bankIds is { Count: > 0 })
        {
            var idSet = new HashSet<string>(bankIds, StringComparer.Ordinal);
            banks = banks.Where(b => idSet.Contains(b.Id));
        }

        return banks
            .SelectMany(b => b.Questions)
            .Where(q => q.Content.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                     || q.Options.Any(o => o.Content.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
            .ToList()
            .AsReadOnly();
    }
}
