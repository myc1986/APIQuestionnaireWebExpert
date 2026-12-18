namespace Expert.Domain;

// Implementations must enforce uniqueness and answer transitions atomically.
public interface IQuestionRepository
{
    bool TryAdd(Question question);
    Question? Find(Guid id);
    IReadOnlyList<Question> List(int offset, int limit);
    AnswerResult TryAnswer(Guid id, string answer);
}

public enum AnswerResult { Applied, Missing, AlreadyAnswered, Invalid }
