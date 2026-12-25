using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.BusinessLogic.Subsystem2;
using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;

namespace ExamBankSystem.Tests;

internal sealed class TestEnvironment : IDisposable
{
    public string RootDir { get; }
    public string BanksFile => Path.Combine(RootDir, "banks.json");
    public string ExamsFile => Path.Combine(RootDir, "exams.json");
    public string ProgressFile => Path.Combine(RootDir, "progress.json");

    public IRepository<QuestionBank> BankRepo { get; }
    public IRepository<Exam> ExamRepo { get; }
    public IProgressStore ProgressStore { get; }
    public IQuestionFactory Factory { get; }
    public IQuestionBankService BankService { get; }
    public IExamService ExamService { get; }
    public IExamSessionService SessionService { get; }
    public IPracticeService PracticeService { get; }
    public IStatisticsService StatsService { get; }
    public WrongQuestionObserver WrongObserver { get; }
    public StatisticsObserver StatsObserver { get; }

    public TestEnvironment()
    {
        RootDir = Path.Combine(Path.GetTempPath(), $"ExamTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(RootDir);

        BankRepo = new JsonFileRepository<QuestionBank>(BanksFile);
        ExamRepo = new JsonFileRepository<Exam>(ExamsFile);
        ProgressStore = new JsonProgressStore(ProgressFile);

        Factory = new QuestionFactory();
        BankService = new QuestionBankService(BankRepo, new IQuestionFileParser[]
        {
            new TxtQuestionParser(Factory),
            new CsvQuestionParser(Factory),
            new JsonQuestionParser(Factory)
        });
        ExamService = new ExamService(BankService, ExamRepo);
        SessionService = new ExamSessionService(ExamService, ProgressStore);
        PracticeService = new PracticeService(ExamService, BankService, ProgressStore);
        StatsService = new StatisticsService(ProgressStore, BankService);

        WrongObserver = new WrongQuestionObserver();
        StatsObserver = new StatisticsObserver();
        SessionService.Attach(WrongObserver);
        SessionService.Attach(StatsObserver);
        PracticeService.Attach(WrongObserver);
        PracticeService.Attach(StatsObserver);
    }

    public QuestionBank SeedSingleChoiceBank(string bankName, int count)
    {
        string file = Path.Combine(RootDir, $"{Guid.NewGuid():N}.txt");
        var blocks = Enumerable.Range(1, count).Select(i =>
            $"Q: Câu hỏi {bankName} #{i}\n*A: Đáp án đúng {i}\nB: Đáp án sai {i}");
        File.WriteAllText(file, string.Join("\n\n", blocks));
        return BankService.ImportBank(bankName, file, FileFormat.Txt, QuestionType.SingleChoice);
    }

    public void Dispose()
    {
        if (Directory.Exists(RootDir))
            Directory.Delete(RootDir, recursive: true);
    }
}
