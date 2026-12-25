using ExamBankSystem.Domain;

namespace ExamBankSystem.DataAccess;

public interface IProgressStore
{
    ProgressData Load();
    void Save(ProgressData data);
    TResult ExecuteAtomic<TResult>(Func<ProgressData, TResult> action);
    void ExecuteAtomic(Action<ProgressData> action);
}
