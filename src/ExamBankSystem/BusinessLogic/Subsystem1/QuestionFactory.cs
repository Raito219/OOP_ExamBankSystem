using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem1;

public interface IQuestionFactory
{
    Question Create(QuestionType type, string bankId, string content, List<AnswerOption> options, string? explanation = null);
}

public sealed class QuestionFactory : IQuestionFactory
{
    public Question Create(QuestionType type, string bankId, string content, List<AnswerOption> options, string? explanation = null)
    {
        // D01: Tự sinh QuestionId duy nhất, Parser không tự gán theo số dòng
        string generatedId = $"Q-{Guid.NewGuid():N}"[..14];

        Question question = type switch
        {
            QuestionType.TrueFalse => new TrueFalseQuestion(generatedId, bankId, content, options, explanation),
            QuestionType.SingleChoice => new SingleChoiceQuestion(generatedId, bankId, content, options, explanation),
            QuestionType.MultipleChoice => new MultipleChoiceQuestion(generatedId, bankId, content, options, explanation),
            _ => throw new ArgumentOutOfRangeException(nameof(type), $"Loại câu hỏi '{type}' không được hỗ trợ.")
        };

        question.Validate();
        return question;
    }
}
