namespace ExamBankSystem.Domain;

public enum QuestionType
{
    TrueFalse,
    SingleChoice,
    MultipleChoice
}

public enum FileFormat
{
    Txt,
    Csv,
    Json
}

public enum AttemptStatus
{
    InProgress,
    Submitted,
    Cancelled
}
