using System.Text;
using ExamBankSystem.DataAccess;
using ExamBankSystem.Domain;
using Xunit;

namespace ExamBankSystem.Tests;

public sealed class ImportAndPersistenceTests
{
    [Fact]
    public void Import_CsvEscapedPipe_TxtExtendedOptions_JsonValidAndInvalid_AndAtomicRollbackOnError()
    {
        using var env = new TestEnvironment();

        // CSV chứa ký tự \| được escape và dấu phẩy trong ngoặc kép
        string csvPath = Path.Combine(env.RootDir, "valid.csv");
        File.WriteAllText(csvPath,
            "Content,Options,CorrectOptionIds,Explanation\n" +
            "\"Toán tử OR, ký hiệu nào?\",\"A:A\\|B|B:A&B|C:A^B\",A,\"Ký hiệu | trong C#\"\n",
            new UTF8Encoding(false));
        var csvBank = env.BankService.ImportBank("CSV_OK", csvPath, FileFormat.Csv, QuestionType.SingleChoice);
        Assert.Equal("A|B", csvBank.Questions[0].Options[0].Content);

        // TXT hỗ trợ mở rộng A..E
        string txtPath = Path.Combine(env.RootDir, "ext.txt");
        File.WriteAllText(txtPath,
            "Q: Chọn 2 số nguyên tố?\n*A: 2\nB: 4\n*C: 5\nD: 6\nE: 9\nEXPLAIN: 2 và 5\n",
            new UTF8Encoding(false));
        var txtBank = env.BankService.ImportBank("TXT_OK", txtPath, FileFormat.Txt, QuestionType.MultipleChoice);
        Assert.Equal(5, txtBank.Questions[0].Options.Count);

        // JSON hợp lệ (TrueFalse)
        string jsonPath = Path.Combine(env.RootDir, "valid.json");
        File.WriteAllText(jsonPath, """
        [
          {
            "content": "Lớp static trong C# không thể bị kế thừa?",
            "options": [
              { "optionId": "A", "content": "Đúng", "isCorrect": true },
              { "optionId": "B", "content": "Sai", "isCorrect": false }
            ],
            "explanation": "Lớp static mặc định là sealed và abstract."
          }
        ]
        """, new UTF8Encoding(false));
        var jsonBank = env.BankService.ImportBank("JSON_OK", jsonPath, FileFormat.Json, QuestionType.TrueFalse);
        Assert.Single(jsonBank.Questions);

        // 1 dòng lỗi hủy toàn bộ lần import (Atomic)
        string badTxt = Path.Combine(env.RootDir, "bad.txt");
        File.WriteAllText(badTxt,
            "Q: Câu hợp lệ\n*A: Đúng\nB: Sai\n\nQ: Câu trùng nhãn\n*A: Một\nA: Hai\n",
            new UTF8Encoding(false));
        Assert.Throws<FormatException>(() => env.BankService.ImportBank("BAD_BANK", badTxt, FileFormat.Txt, QuestionType.SingleChoice));
        Assert.DoesNotContain(env.BankService.GetAllBanks(), b => b.Name == "BAD_BANK");

        // File rỗng, sai encoding UTF-8, thiếu header CSV
        string emptyFile = Path.Combine(env.RootDir, "empty.txt");
        File.WriteAllText(emptyFile, "");
        Assert.Throws<FormatException>(() => env.BankService.ImportBank("E_EMPTY", emptyFile, FileFormat.Txt, QuestionType.SingleChoice));

        string badUtf8 = Path.Combine(env.RootDir, "bad_utf8.txt");
        File.WriteAllBytes(badUtf8, new byte[] { 0xFF, 0xFE, 0x80, 0x81 });
        Assert.Throws<DecoderFallbackException>(() => env.BankService.ImportBank("E_ENC", badUtf8, FileFormat.Txt, QuestionType.SingleChoice));

        string badHeader = Path.Combine(env.RootDir, "bad_header.csv");
        File.WriteAllText(badHeader, "WrongHeader\n1,2,3,4\n");
        Assert.Throws<FormatException>(() => env.BankService.ImportBank("E_HDR", badHeader, FileFormat.Csv, QuestionType.SingleChoice));
    }

    [Fact]
    public void Persistence_LegacyJsonCompatibility_AndCorruptFileNotSilentlyOverwritten()
    {
        using var env = new TestEnvironment();

        string legacyExamFile = Path.Combine(env.RootDir, "legacy_exams.json");
        File.WriteAllText(legacyExamFile, """
        [
          {
            "Id": "OLD01",
            "ExamCode": "OLD01",
            "Title": "Đề cũ",
            "CreatedAt": "2025-01-01T00:00:00Z",
            "Questions": []
          }
        ]
        """);
        var legacyExamRepo = new JsonFileRepository<Exam>(legacyExamFile);
        Assert.Equal(50.0, legacyExamRepo.FindById("OLD01")!.PassingRate);

        string legacyProgressFile = Path.Combine(env.RootDir, "legacy_progress.json");
        File.WriteAllText(legacyProgressFile, """
        {
          "Results": [
            {
              "Id": "RES-OLD",
              "AttemptId": "ATT-OLD",
              "ExamCode": "OLD01",
              "CorrectCount": 3,
              "TotalCount": 5,
              "ScorePercentage": 60.0,
              "IsPassed": true,
              "GradedAt": "2025-01-01T00:00:00Z"
            }
          ]
        }
        """);
        var legacyStore = new JsonProgressStore(legacyProgressFile);
        var loaded = legacyStore.Load();
        Assert.Null(loaded.Results[0].PassingRateUsed);
        Assert.True(loaded.Results[0].IsPassed);
        Assert.Empty(loaded.Results[0].QuestionOutcomes);

        string corruptFile = Path.Combine(env.RootDir, "corrupt.json");
        File.WriteAllText(corruptFile, "{ invalid json !!!");
        Assert.Throws<InvalidDataException>(() => new JsonFileRepository<Exam>(corruptFile));
        Assert.Equal("{ invalid json !!!", File.ReadAllText(corruptFile));
    }
}
