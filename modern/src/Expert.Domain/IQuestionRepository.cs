namespace Expert.Domain;

// Implementations must enforce canonical uniqueness and transitions atomically.
public interface IQuestionRepository
{
    Question GetOrAdd(Question proposed);
    bool TryAdd(Question question);
    Question? Find(Guid id);
    IReadOnlyList<Question> List(int offset, int limit);
    AnswerResult TryAnswer(Guid id, string answer);
    ReviewResult TryReview(Guid id, Guid revision, bool approve, DateTimeOffset now);
}

public enum AnswerResult { Applied, Missing, AlreadyAnswered, Invalid }
public enum ReviewResult { Applied, Missing, Conflict, Invalid }
