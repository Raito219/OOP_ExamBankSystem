using ExamBankSystem.Domain;

namespace ExamBankSystem.DataAccess;

public interface IRepository<T> where T : IIdentifiable
{
    void Add(T item);
    void Update(T item);
    bool Remove(string id);
    T? FindById(string id);
    IReadOnlyList<T> GetAll();
}
