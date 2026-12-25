using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem1;

public interface IExamService
{
    Exam CreateRandomExam(ExamConfig config);
    Exam CreateCustomExam(ExamConfig config);
    IReadOnlyList<Exam> GetAllExams();
    Exam? FindByCode(string examCode);
}

public sealed class ExamService : IExamService
{
    private readonly IQuestionBankService _bankService;
    private readonly IRepository<Exam> _examRepo;
    private readonly IExamCreationStrategy _randomStrategy;
    private readonly IExamCreationStrategy _customStrategy;

    // D22: Không mở SetStrategy() công khai ra ConsoleUI
    public ExamService(
        IQuestionBankService bankService,
        IRepository<Exam> examRepo,
        IExamCreationStrategy? randomStrategy = null,
        IExamCreationStrategy? customStrategy = null)
    {
        _bankService = bankService ?? throw new ArgumentNullException(nameof(bankService));
        _examRepo = examRepo ?? throw new ArgumentNullException(nameof(examRepo));
        _randomStrategy = randomStrategy ?? new RandomExamStrategy();
        _customStrategy = customStrategy ?? new CustomExamStrategy();
    }

    public Exam CreateRandomExam(ExamConfig config) => CreateInternal(config, _randomStrategy);

    public Exam CreateCustomExam(ExamConfig config) => CreateInternal(config, _customStrategy);

    private Exam CreateInternal(ExamConfig config, IExamCreationStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.ValidateCommon();

        if (FindByCode(config.ExamCode) is not null)
            throw new InvalidOperationException($"Mã đề '{config.ExamCode}' đã tồn tại (không phân biệt hoa/thường).");

        var banks = _bankService.GetAllBanks();
        var questions = strategy.SelectQuestions(banks, config);

        var exam = new Exam(config.ExamCode, questions, config.PassingRate, config.Title);
        _examRepo.Add(exam);
        return exam;
    }

    public IReadOnlyList<Exam> GetAllExams() => _examRepo.GetAll();

    public Exam? FindByCode(string examCode)
    {
        if (string.IsNullOrWhiteSpace(examCode)) return null;
        string trimmed = examCode.Trim();
        return _examRepo.GetAll().FirstOrDefault(e => string.Equals(e.ExamCode, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
