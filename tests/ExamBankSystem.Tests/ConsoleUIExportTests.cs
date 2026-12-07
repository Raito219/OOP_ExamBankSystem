using ExamBankSystem.Domain;
using ExamBankSystem.Presentation;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ConsoleUIExportTests
{
    [Fact]
    public void ViewAndExportExam_GeneratesStudentAndAnswerKeyTxtFiles_AndHandlesEmptyList()
    {
        using var env = new TestEnvironment();
        string exportDir = Path.Combine(env.RootDir, "exports");

        var ui = new ConsoleUI(
            env.BankService,
            env.ExamService,
            env.SessionService,
            env.PracticeService,
            env.StatsService,
            exportDir);

        // 1. Khi chưa có đề thi -> thông báo phù hợp
        string emptyOut = RunConsoleInteraction(ui, "9\n0\n");
        Assert.Contains("Chưa có đề thi nào.", emptyOut);

        // 2. Tạo đề và xuất bản thí sinh (3) + bản đáp án (4)
        var bank = env.SeedSingleChoiceBank("BankExport", 2);
        env.ExamService.CreateCustomExam(new ExamConfig
        {
            ExamCode = "DE_EXP",
            PassingRate = 60.0,
            SelectedQuestions = bank.Questions.Select(q => q.Ref).ToList()
        });

        string exportOut = RunConsoleInteraction(ui, "9\nDE_EXP\n3\n9\nDE_EXP\n4\n0\n");
        Assert.Contains("Đã xuất đề thi (bản thí sinh)", exportOut);
        Assert.Contains("Đã xuất đề thi kèm đáp án", exportOut);

        string studentFile = Path.Combine(exportDir, "DE_EXP_de_thi.txt");
        string answerFile = Path.Combine(exportDir, "DE_EXP_dap_an.txt");
        Assert.True(File.Exists(studentFile));
        Assert.True(File.Exists(answerFile));

        string studentText = File.ReadAllText(studentFile);
        Assert.Contains("DE_EXP", studentText);
        Assert.DoesNotContain("[ĐÚNG]", studentText);
        Assert.DoesNotContain("Đáp án đúng:", studentText);

        string answerText = File.ReadAllText(answerFile);
        Assert.Contains("[ĐÚNG]", answerText);
        Assert.Contains("Đáp án đúng: A", answerText);
    }

    private static string RunConsoleInteraction(ConsoleUI ui, string simulatedInput)
    {
        var origIn = Console.In;
        var origOut = Console.Out;
        try
        {
            using var reader = new StringReader(simulatedInput);
            using var writer = new StringWriter();
            Console.SetIn(reader);
            Console.SetOut(writer);
            ui.Run();
            return writer.ToString();
        }
        finally
        {
            Console.SetIn(origIn);
            Console.SetOut(origOut);
        }
    }
}
