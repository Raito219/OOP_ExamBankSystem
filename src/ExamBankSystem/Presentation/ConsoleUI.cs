using System.Globalization;
using System.Text;
using ExamBankSystem.BusinessLogic.Subsystem1;
using ExamBankSystem.BusinessLogic.Subsystem2;
using ExamBankSystem.Domain;

namespace ExamBankSystem.Presentation;

public sealed class ConsoleUI
{
    private readonly IQuestionBankService _bankService;
    private readonly IExamService _examService;
    private readonly IExamSessionService _sessionService;
    private readonly IPracticeService _practiceService;
    private readonly IStatisticsService _statsService;
    private readonly string _exportDir;

    public ConsoleUI(
        IQuestionBankService bankService,
        IExamService examService,
        IExamSessionService sessionService,
        IPracticeService practiceService,
        IStatisticsService statsService,
        string? exportDir = null)
    {
        _bankService = bankService;
        _examService = examService;
        _sessionService = sessionService;
        _practiceService = practiceService;
        _statsService = statsService;
        _exportDir = string.IsNullOrWhiteSpace(exportDir)
            ? Path.Combine(AppContext.BaseDirectory, "exports")
            : exportDir;
    }

    public void Run()
    {
        while (true)
        {
            ShowMainMenu();
            string choice = (Console.ReadLine() ?? string.Empty).Trim();
            Console.WriteLine();
            try
            {
                switch (choice)
                {
                    case "1": HandleImportBank(); break;
                    case "2": HandleCreateRandomExam(); break;
                    case "3": HandleCreateCustomExam(); break;
                    case "4": HandleTakeExam(); break;
                    case "5": HandlePracticeExam(); break;
                    case "6": HandleRetryWrongQuestions(); break;
                    case "7": HandleSearchQuestions(); break;
                    case "8": HandleStatistics(); break;
                    case "9": HandleViewAndExportExam(); break;
                    case "0": Console.WriteLine("Tạm biệt!"); return;
                    default: Console.WriteLine("Lựa chọn không hợp lệ. Vui lòng nhập từ 0 đến 9."); break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LỖI] {ex.Message}");
            }
        }
    }

    private static void ShowMainMenu()
    {
        Console.WriteLine("\n========== HỆ THỐNG NGÂN HÀNG ĐỀ & CHẤM TRẮC NGHIỆM ==========");
        Console.WriteLine("1. Nạp ngân hàng đề từ tệp (UC7 - TXT/CSV/JSON)");
        Console.WriteLine("2. Tạo đề thi ngẫu nhiên (UC1)");
        Console.WriteLine("3. Tùy chỉnh đề thi thủ công (UC3)");
        Console.WriteLine("4. Thi và chấm điểm (UC4)");
        Console.WriteLine("5. Luyện tập theo đề (UC6)");
        Console.WriteLine("6. Ôn tập câu bị sai (UC2)");
        Console.WriteLine("7. Tra cứu câu hỏi (UC8)");
        Console.WriteLine("8. Xem & Reset thống kê (UC5)");
        Console.WriteLine("9. Xem chi tiết & Xuất đề thi ra tệp (.txt)");
        Console.WriteLine("0. Thoát");
        Console.Write("Chọn chức năng: ");
    }

    private void HandleImportBank()
    {
        Console.Write("Tên ngân hàng đề: ");
        string name = (Console.ReadLine() ?? string.Empty).Trim();
        Console.Write("Đường dẫn tệp (UTF-8): ");
        string path = (Console.ReadLine() ?? string.Empty).Trim().Trim('"');

        FileFormat fmt = ReadEnum<FileFormat>("Chọn định dạng (Txt/Csv/Json): ");
        QuestionType qType = ReadEnum<QuestionType>("Chọn loại câu hỏi (TrueFalse/SingleChoice/MultipleChoice): ");

        var bank = _bankService.ImportBank(name, path, fmt, qType);
        Console.WriteLine($"Nạp thành công ngân hàng '{bank.Name}' ({bank.Id}) với {bank.Questions.Count} câu hỏi.");
    }

    private void HandleCreateRandomExam()
    {
        var banks = _bankService.GetAllBanks();
        if (banks.Count == 0) { Console.WriteLine("Chưa có ngân hàng đề nào. Hãy nạp ở mục 1 trước."); return; }

        Console.Write("Nhập mã đề (nhập 'CANCEL' để hủy): ");
        string code = (Console.ReadLine() ?? string.Empty).Trim();
        if (code.Equals("CANCEL", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("Đã hủy tạo đề."); return; }

        double passingRate = ReadPassingRate();
        int tf = ReadNonNegativeInt("Số câu TrueFalse: ");
        int sc = ReadNonNegativeInt("Số câu SingleChoice: ");
        int mc = ReadNonNegativeInt("Số câu MultipleChoice: ");

        var cfg = new ExamConfig
        {
            ExamCode = code,
            PassingRate = passingRate,
            TotalQuestions = tf + sc + mc,
            TypeQuotas = new()
            {
                [QuestionType.TrueFalse] = tf,
                [QuestionType.SingleChoice] = sc,
                [QuestionType.MultipleChoice] = mc
            }
        };

        var exam = _examService.CreateRandomExam(cfg);
        Console.WriteLine($"Đã tạo đề ngẫu nhiên '{exam.ExamCode}' ({exam.Questions.Count} câu, ngưỡng đạt {exam.PassingRate:F2}%).");
        PromptQuickExport(exam);
    }

    private void HandleCreateCustomExam()
    {
        var banks = _bankService.GetAllBanks();
        if (banks.Count == 0) { Console.WriteLine("Chưa có ngân hàng đề nào."); return; }

        var allQuestions = banks.SelectMany(b => b.Questions.Select(q => (BankName: b.Name, Question: q))).ToList();
        for (int i = 0; i < allQuestions.Count; i++)
            Console.WriteLine($"{i + 1}. [{allQuestions[i].BankName}] ({allQuestions[i].Question.Type}) {allQuestions[i].Question.Content}");

        Console.Write("Nhập số thứ tự các câu theo thứ tự muốn chọn (cách nhau bằng dấu phẩy, nhập 'CANCEL' để hủy): ");
        string raw = (Console.ReadLine() ?? string.Empty).Trim();
        if (raw.Equals("CANCEL", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("Đã hủy tạo đề."); return; }

        var selectedRefs = new List<QuestionRef>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(part.Trim(), out int idx) || idx < 1 || idx > allQuestions.Count)
                throw new FormatException($"Số thứ tự '{part}' không hợp lệ.");
            selectedRefs.Add(allQuestions[idx - 1].Question.Ref);
        }

        double passingRate = ReadPassingRate();

        // UC3: Giữ nguyên lựa chọn và ngưỡng đạt khi nhập lại mã đề bị trùng
        while (true)
        {
            Console.Write("Nhập mã đề (hoặc 'CANCEL' để hủy): ");
            string code = (Console.ReadLine() ?? string.Empty).Trim();
            if (code.Equals("CANCEL", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("Đã hủy tạo đề."); return; }

            var cfg = new ExamConfig { ExamCode = code, PassingRate = passingRate, SelectedQuestions = selectedRefs };
            try
            {
                var exam = _examService.CreateCustomExam(cfg);
                Console.WriteLine($"Đã tạo đề tùy chỉnh '{exam.ExamCode}' ({exam.Questions.Count} câu, ngưỡng đạt {exam.PassingRate:F2}%).");
                PromptQuickExport(exam);
                return;
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"[Cảnh báo] {ex.Message} Vui lòng nhập mã đề khác (danh sách câu và ngưỡng đạt vẫn được giữ).");
            }
        }
    }

    private void HandleViewAndExportExam()
    {
        var exams = _examService.GetAllExams();
        if (exams.Count == 0) { Console.WriteLine("Chưa có đề thi nào."); return; }

        Console.WriteLine("Danh sách đề thi đã tạo:");
        foreach (var e in exams)
            Console.WriteLine($"- {e.ExamCode} | {e.Questions.Count} câu | Ngưỡng đạt: {e.PassingRate:F2}% | Tạo lúc: {e.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}");

        Console.Write("Nhập mã đề muốn xem/xuất: ");
        string code = (Console.ReadLine() ?? string.Empty).Trim();
        var exam = _examService.FindByCode(code);
        if (exam is null) { Console.WriteLine("Không tìm thấy mã đề."); return; }

        Console.WriteLine("Chọn thao tác:");
        Console.WriteLine("  1. Xem nội dung đề (không lộ đáp án)");
        Console.WriteLine("  2. Xem nội dung đề kèm đáp án & giải thích");
        Console.WriteLine("  3. Xuất đề thi (bản thí sinh - không đáp án) ra tệp .txt");
        Console.WriteLine("  4. Xuất đề thi kèm đáp án & giải thích ra tệp .txt");
        Console.Write("Lựa chọn: ");
        string action = (Console.ReadLine() ?? string.Empty).Trim();

        switch (action)
        {
            case "1":
                Console.WriteLine(FormatExamText(exam, includeAnswers: false));
                break;
            case "2":
                Console.WriteLine(FormatExamText(exam, includeAnswers: true));
                break;
            case "3":
                string studentFile = ExportExamToTextFile(exam, includeAnswers: false);
                Console.WriteLine($"Đã xuất đề thi (bản thí sinh) tới: {studentFile}");
                break;
            case "4":
                string keyFile = ExportExamToTextFile(exam, includeAnswers: true);
                Console.WriteLine($"Đã xuất đề thi kèm đáp án tới: {keyFile}");
                break;
            default:
                Console.WriteLine("Lựa chọn không hợp lệ.");
                break;
        }
    }

    private void PromptQuickExport(Exam exam)
    {
        Console.Write("Bạn có muốn xuất đề vừa tạo ra tệp .txt ngay không? (Y/N): ");
        if (!(Console.ReadLine() ?? string.Empty).Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
            return;

        string studentFile = ExportExamToTextFile(exam, includeAnswers: false);
        string keyFile = ExportExamToTextFile(exam, includeAnswers: true);
        Console.WriteLine($"- Bản thí sinh (không đáp án): {studentFile}");
        Console.WriteLine($"- Bản đáp án & giải thích    : {keyFile}");
    }

    private string ExportExamToTextFile(Exam exam, bool includeAnswers)
    {
        Directory.CreateDirectory(_exportDir);
        string safeCode = SanitizeFileName(exam.ExamCode);
        string suffix = includeAnswers ? "dap_an" : "de_thi";
        string fullPath = Path.GetFullPath(Path.Combine(_exportDir, $"{safeCode}_{suffix}.txt"));

        string content = FormatExamText(exam, includeAnswers);
        // UTF-8 có BOM để mở trực tiếp trên Windows Notepad hiển thị đúng tiếng Việt
        File.WriteAllText(fullPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return fullPath;
    }

    private static string FormatExamText(Exam exam, bool includeAnswers)
    {
        var sb = new StringBuilder();
        sb.AppendLine("============================================================");
        sb.AppendLine(includeAnswers
            ? $"ĐỀ THI & ĐÁP ÁN: {exam.ExamCode}"
            : $"ĐỀ THI TRẮC NGHIỆM: {exam.ExamCode}");
        sb.AppendLine($"Số lượng câu hỏi : {exam.Questions.Count}");
        sb.AppendLine($"Ngưỡng đạt       : {exam.PassingRate:F2}%");
        sb.AppendLine($"Ngày tạo         : {exam.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}");
        sb.AppendLine("============================================================");
        sb.AppendLine();

        for (int i = 0; i < exam.Questions.Count; i++)
        {
            var q = exam.Questions[i];
            sb.AppendLine($"Câu {i + 1} [{q.Type}]: {q.Content}");
            foreach (var opt in q.Options)
            {
                string marker = includeAnswers && opt.IsCorrect ? " [ĐÚNG]" : string.Empty;
                sb.AppendLine($"   {opt.OptionId}. {opt.Content}{marker}");
            }

            if (includeAnswers)
            {
                string correctIds = string.Join(", ", q.Options.Where(o => o.IsCorrect).Select(o => o.OptionId));
                sb.AppendLine($"   => Đáp án đúng: {correctIds}");
                if (!string.IsNullOrWhiteSpace(q.Explanation))
                    sb.AppendLine($"   => Giải thích : {q.Explanation}");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string SanitizeFileName(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars().ToHashSet();
        var sb = new StringBuilder(raw.Length);
        foreach (char c in raw)
            sb.Append(invalid.Contains(c) ? '_' : c);
        return sb.Length == 0 ? "exam" : sb.ToString();
    }

    private void HandleTakeExam()
    {
        var exams = _examService.GetAllExams();
        if (exams.Count == 0) { Console.WriteLine("Chưa có đề thi nào."); return; }

        foreach (var e in exams)
            Console.WriteLine($"- {e.ExamCode} | {e.Questions.Count} câu | Ngưỡng đạt: {e.PassingRate:F2}%");

        Console.Write("Nhập mã đề muốn thi: ");
        string code = (Console.ReadLine() ?? string.Empty).Trim();
        var exam = _examService.FindByCode(code);
        if (exam is null) { Console.WriteLine("Không tìm thấy mã đề."); return; }

        var attempt = _sessionService.StartExam(exam.ExamCode);
        Console.WriteLine($"Bắt đầu lượt thi {attempt.Id}. Gõ 'EXIT' để hủy giữa chừng, để trống để bỏ qua câu.");

        for (int i = 0; i < exam.Questions.Count; i++)
        {
            var q = exam.Questions[i];
            PrintQuestionWithoutAnswers(i + 1, q);
            Console.Write("Đáp án của bạn (tách bằng ';' nếu nhiều đáp án): ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            if (input.Equals("EXIT", StringComparison.OrdinalIgnoreCase))
            {
                Console.Write("Bạn chắc chắn muốn hủy bài thi (không lưu kết quả/thống kê)? (Y/N): ");
                if ((Console.ReadLine() ?? string.Empty).Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
                {
                    _sessionService.CancelExam(attempt.Id);
                    Console.WriteLine("Đã hủy bài thi.");
                    return;
                }
                i--;
                continue;
            }

            if (!string.IsNullOrEmpty(input))
            {
                var ids = input.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                try
                {
                    _sessionService.SetAnswer(attempt.Id, q.Ref, ids);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Lỗi đáp án] {ex.Message} Hãy nhập lại.");
                    i--;
                }
            }
        }

        var current = _sessionService.GetAttemptById(attempt.Id)!;
        int unanswered = exam.Questions.Count - current.Answers.Count;
        if (unanswered > 0)
        {
            Console.Write($"Cảnh báo: Còn {unanswered} câu bỏ trống (sẽ tính sai). Nộp bài ngay? (Y/N): ");
            if (!(Console.ReadLine() ?? string.Empty).Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
            {
                _sessionService.CancelExam(attempt.Id);
                Console.WriteLine("Đã hủy bài thi.");
                return;
            }
        }

        var result = _sessionService.SubmitExam(attempt.Id);
        Console.WriteLine($"\n>>> KẾT QUẢ: {result.CorrectCount}/{result.TotalCount} ({result.ScorePercentage:F2}%) | Ngưỡng: {result.PassingRateUsed:F2}% | {(result.IsPassed ? "ĐẠT" : "KHÔNG ĐẠT")}");
    }

    private void HandlePracticeExam()
    {
        var exams = _examService.GetAllExams();
        if (exams.Count == 0) { Console.WriteLine("Chưa có đề thi nào."); return; }

        foreach (var e in exams) Console.WriteLine($"- {e.ExamCode} ({e.Questions.Count} câu)");
        Console.Write("Nhập mã đề luyện tập: ");
        var exam = _examService.FindByCode((Console.ReadLine() ?? string.Empty).Trim());
        if (exam is null) { Console.WriteLine("Không tìm thấy mã đề."); return; }

        for (int i = 0; i < exam.Questions.Count; i++)
        {
            var q = exam.Questions[i];
            PrintQuestionWithoutAnswers(i + 1, q);
            Console.Write("Đáp án (gõ 'EXIT' để dừng, giữ kết quả các câu đã làm): ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();
            if (input.Equals("EXIT", StringComparison.OrdinalIgnoreCase)) return;

            var ids = input.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
            try
            {
                bool ok = _practiceService.CheckAnswer(exam.ExamCode, q.Ref, ids);
                Console.WriteLine(ok ? "-> CHÍNH XÁC!" : $"-> SAI! {(q.Explanation is not null ? "Giải thích: " + q.Explanation : "")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Lỗi đáp án] {ex.Message} Hãy nhập lại.");
                i--;
            }
        }
    }

    private void HandleRetryWrongQuestions()
    {
        var wrongs = _practiceService.GetWrongQuestions();
        if (wrongs.Count == 0) { Console.WriteLine("Danh sách câu sai hiện đang trống."); return; }

        Console.WriteLine($"Hiện có {wrongs.Count} câu cần ôn lại. Chọn: [1] Ôn từng câu | [2] Xóa tất cả");
        string opt = (Console.ReadLine() ?? string.Empty).Trim();
        if (opt == "2")
        {
            Console.Write("Xác nhận xóa toàn bộ danh sách câu sai? (Y/N): ");
            if ((Console.ReadLine() ?? string.Empty).Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
            {
                _practiceService.ClearAllWrongQuestions();
                Console.WriteLine("Đã xóa toàn bộ danh sách câu sai.");
            }
            return;
        }

        for (int i = 0; i < wrongs.Count; i++)
        {
            var q = wrongs[i];
            PrintQuestionWithoutAnswers(i + 1, q);
            Console.Write("Đáp án (gõ 'EXIT' để dừng): ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();
            if (input.Equals("EXIT", StringComparison.OrdinalIgnoreCase)) return;

            var ids = input.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
            try
            {
                bool ok = _practiceService.RetryWrongQuestion(q.Ref, ids);
                Console.WriteLine(ok ? "-> Đúng! Đã xóa câu này khỏi danh sách sai." : "-> Vẫn sai, giữ lại để ôn tiếp.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Lỗi đáp án] {ex.Message} Hãy nhập lại.");
                i--;
            }
        }
    }

    private void HandleSearchQuestions()
    {
        var banks = _bankService.GetAllBanks();
        if (banks.Count == 0) { Console.WriteLine("Chưa có ngân hàng đề nào."); return; }

        Console.Write("Nhập từ khóa tra cứu: ");
        string keyword = (Console.ReadLine() ?? string.Empty).Trim();
        var matches = _bankService.SearchQuestions(keyword);

        if (matches.Count == 0) { Console.WriteLine("Không tìm thấy câu hỏi nào phù hợp."); return; }

        var bankNames = banks.ToDictionary(b => b.Id, b => b.Name, StringComparer.Ordinal);
        foreach (var q in matches)
            Console.WriteLine($"[{bankNames.GetValueOrDefault(q.BankId, q.BankId)}] ({q.Type}) {q.Content}");
    }

    private void HandleStatistics()
    {
        var report = _statsService.GetStatistics();
        Console.WriteLine($"Tổng số câu ngân hàng  : {report.TotalBankQuestions}");
        Console.WriteLine($"Số câu duy nhất đã làm : {report.TotalUniqueAnswered}");
        Console.WriteLine($"Số lượt trả lời sai    : {report.TotalWrongAttempts}");
        Console.WriteLine($"Số câu bỏ trống        : {report.TotalUnanswered}");
        Console.WriteLine($"Số bài thi đã nộp / Đạt: {report.ExamsTaken} / {report.ExamsPassed}");
        Console.WriteLine($"Số câu trong sổ ôn sai : {report.CurrentWrongListCount}");
        foreach (var b in report.PerBankStats)
            Console.WriteLine($"  - {b.BankName}: {b.AnsweredUniqueCount}/{b.TotalQuestions} câu duy nhất");

        Console.Write("Bạn có muốn Reset số liệu thống kê không? (Y/N): ");
        if ((Console.ReadLine() ?? string.Empty).Trim().Equals("Y", StringComparison.OrdinalIgnoreCase))
        {
            Console.Write("Xác nhận lần cuối — Reset sẽ đưa chỉ số học tập về 0 (giữ nguyên ngân hàng và danh sách câu sai)? (YES/NO): ");
            if ((Console.ReadLine() ?? string.Empty).Trim().Equals("YES", StringComparison.OrdinalIgnoreCase))
            {
                _statsService.ResetStatistics();
                Console.WriteLine("Đã Reset thống kê học tập.");
            }
        }
    }

    private static void PrintQuestionWithoutAnswers(int index, Question q)
    {
        Console.WriteLine($"\nCâu {index} [{q.Type}]: {q.Content}");
        foreach (var opt in q.Options)
            Console.WriteLine($"   {opt.OptionId}. {opt.Content}");
    }

    private static T ReadEnum<T>(string prompt) where T : struct, Enum
    {
        while (true)
        {
            Console.Write(prompt);
            if (Enum.TryParse<T>((Console.ReadLine() ?? string.Empty).Trim(), ignoreCase: true, out var val))
                return val;
            Console.WriteLine("Giá trị không hợp lệ, vui lòng nhập lại.");
        }
    }

    private static double ReadPassingRate()
    {
        Console.Write("Ngưỡng đạt PassingRate % (Enter để mặc định 50.0): ");
        string raw = (Console.ReadLine() ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw)) return Exam.DefaultPassingRate;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double rate))
            throw new FormatException("Ngưỡng đạt phải là số thực (dùng dấu chấm '.' cho phần thập phân, vd: 75.5).");
        return rate;
    }

    private static int ReadNonNegativeInt(string prompt)
    {
        Console.Write(prompt);
        if (!int.TryParse((Console.ReadLine() ?? string.Empty).Trim(), out int val) || val < 0)
            throw new FormatException("Giá trị phải là số nguyên không âm.");
        return val;
    }
}
