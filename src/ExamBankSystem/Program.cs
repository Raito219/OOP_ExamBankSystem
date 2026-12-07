using System.Text;
using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.BusinessLogic.Subsystem2;
using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;
using ExamBankSystem.Presentation;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

string storageRoot = ResolveStorageRoot();
string dataDir = Path.Combine(storageRoot, "data");
string exportDir = Path.Combine(storageRoot, "exports");
Directory.CreateDirectory(dataDir);
Directory.CreateDirectory(exportDir);

Console.WriteLine($"Thư mục dữ liệu (JSON) : {dataDir}");
Console.WriteLine($"Thư mục xuất đề (.txt) : {exportDir}");

// Data Access
IRepository<QuestionBank> bankRepo = new JsonFileRepository<QuestionBank>(Path.Combine(dataDir, "question_banks.json"));
IRepository<Exam> examRepo = new JsonFileRepository<Exam>(Path.Combine(dataDir, "exams.json"));
IProgressStore progressStore = new JsonProgressStore(Path.Combine(dataDir, "progress_data.json"));

// Subsystem 1
IQuestionFactory questionFactory = new QuestionFactory();
IQuestionFileParser[] parsers =
{
    new TxtQuestionParser(questionFactory),
    new CsvQuestionParser(questionFactory),
    new JsonQuestionParser(questionFactory)
};
IQuestionBankService bankService = new QuestionBankService(bankRepo, parsers);
IExamService examService = new ExamService(bankService, examRepo);

// Subsystem 2 + Đăng ký Observer tập trung đúng 1 lần
IExamSessionService sessionService = new ExamSessionService(examService, progressStore);
IPracticeService practiceService = new PracticeService(examService, bankService, progressStore);
IStatisticsService statsService = new StatisticsService(progressStore, bankService);

var wrongObserver = new WrongQuestionObserver();
var statsObserver = new StatisticsObserver();

sessionService.Attach(wrongObserver);
sessionService.Attach(statsObserver);
practiceService.Attach(wrongObserver);
practiceService.Attach(statsObserver);

// Presentation
var ui = new ConsoleUI(bankService, examService, sessionService, practiceService, statsService, exportDir);
ui.Run();

static string ResolveStorageRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "ExamBankSystem.sln")))
            return dir.FullName;
        dir = dir.Parent;
    }

    // Nếu chạy bản đóng gói độc lập (không có .sln), lưu ngay cạnh tệp thực thi
    return AppContext.BaseDirectory;
}
