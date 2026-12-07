namespace ExamBankSystem.Domain;

public sealed class ExamConfig
{
    public string ExamCode { get; set; } = string.Empty;
    public string? Title { get; set; }
    public double PassingRate { get; set; } = Exam.DefaultPassingRate;
    public int TotalQuestions { get; set; }
    public Dictionary<QuestionType, int> TypeQuotas { get; set; } = new();
    public List<string>? SourceBankIds { get; set; }
    public List<QuestionRef> SelectedQuestions { get; set; } = new();

    public static void ValidatePassingRate(double rate)
    {
        if (double.IsNaN(rate) || double.IsInfinity(rate) || rate <= 0.0 || rate > 100.0)
            throw new ArgumentOutOfRangeException(nameof(rate), "Ngưỡng đạt (PassingRate) phải thuộc khoảng (0, 100].");
    }

    public void ValidateCommon()
    {
        ExamCode = ExamCode?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ExamCode))
            throw new ArgumentException("Mã đề (ExamCode) không được để trống.");
        ValidatePassingRate(PassingRate);
    }

    public void ValidateForRandom()
    {
        ValidateCommon();
        if (TotalQuestions <= 0)
            throw new ArgumentException("Tổng số câu hỏi (TotalQuestions) phải lớn hơn 0.");
        if (SelectedQuestions.Count > 0)
            throw new InvalidOperationException("Chế độ tạo đề ngẫu nhiên không sử dụng SelectedQuestions.");

        int quotaSum = 0;
        foreach (var kv in TypeQuotas)
        {
            if (kv.Value < 0)
                throw new ArgumentException($"Quota cho loại {kv.Key} không được âm.");
            quotaSum += kv.Value;
        }
        if (quotaSum != TotalQuestions)
            throw new ArgumentException($"Tổng quota ({quotaSum}) phải bằng TotalQuestions ({TotalQuestions}).");
    }

    public void ValidateForCustom()
    {
        ValidateCommon();
        if (SelectedQuestions is null || SelectedQuestions.Count < 1)
            throw new ArgumentException("Đề tùy chỉnh phải chọn ít nhất 1 câu hỏi.");

        var seen = new HashSet<QuestionRef>();
        foreach (var qRef in SelectedQuestions)
        {
            if (!seen.Add(qRef))
                throw new ArgumentException($"Câu hỏi '{qRef}' bị chọn trùng trong SelectedQuestions.");
        }
        TotalQuestions = SelectedQuestions.Count;
    }
}
