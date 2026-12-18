namespace Expert.Domain;

// Independent human reassessment does not silently overwrite the historical source.
public sealed record HumanReassessment(Guid SourceId, Guid SourceRevision, Question Request);
public interface IHumanReassessmentRepository
{
    HumanReassessment Create(Guid sourceId, Guid sourceRevision, string question);
    HumanReassessment? Find(Guid id);
    IReadOnlyList<HumanReassessment> Pending(int limit);
    AnswerResult TryAnswer(Guid id, string text);
    ReviewResult TryReview(Guid id, Guid revision, bool approve, DateTimeOffset now);
}
