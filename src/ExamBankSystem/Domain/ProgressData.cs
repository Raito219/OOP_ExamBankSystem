namespace ExamBankSystem.Domain;

public sealed class ProgressData
{
    public List<ExamAttempt> Attempts { get; set; } = new();
    public List<ExamResult> Results { get; set; } = new();
    public List<WrongQuestionEntry> WrongQuestions { get; set; } = new();
    public StatisticsSummary Statistics { get; set; } = new();
}
