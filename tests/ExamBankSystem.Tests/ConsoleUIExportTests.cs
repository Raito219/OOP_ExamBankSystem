using ExamBankSystem.Domain;
using ExamBankSystem.Presentation;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ConsoleUIExportTests
{
    [Fact]
    public void QuickExport_GeneratesFilesAfterRandomAndCustomCreation_AndRejectsMenuNine()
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

        // Mục 9 đã bị loại bỏ; menu chỉ nhận 0–8.
        string invalidOut = RunConsoleInteraction(ui, "9\n0\n");
        Assert.Contains("Vui lòng nhập từ 0 đến 8.", invalidOut);
        Assert.DoesNotContain("9. Xem chi tiết", invalidOut);

        // UC1 và UC3 vẫn có thể xuất nhanh sau khi lưu đề.
        env.SeedSingleChoiceBank("BankExport", 2);
        string exportOut = RunConsoleInteraction(ui,
            "2\nDE_EXP\n60\n0\n2\n0\nY\n3\n1,2\n60\nDE_CUSTOM\nY\n3\n1\n60\nDE_SKIP\nN\n0\n");
        Assert.Contains("Bản thí sinh (không đáp án)", exportOut);
        Assert.Contains("Bản đáp án & giải thích", exportOut);
        Assert.True(File.Exists(Path.Combine(exportDir, "DE_CUSTOM_de_thi.txt")));
        Assert.True(File.Exists(Path.Combine(exportDir, "DE_CUSTOM_dap_an.txt")));
        Assert.False(File.Exists(Path.Combine(exportDir, "DE_SKIP_de_thi.txt")));
        Assert.False(File.Exists(Path.Combine(exportDir, "DE_SKIP_dap_an.txt")));
        Assert.NotNull(env.ExamService.FindByCode("DE_SKIP"));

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
