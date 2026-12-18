namespace Expert.Domain;

public enum AskOutcome { VerifiedHistory, PendingHuman, PendingVerification }

// Only this type is returned to the automated answer path. Candidate text is never included.
public sealed record HistoryResult(Guid QuestionId, AskOutcome Outcome, string? Answer, DateTimeOffset? VerifiedAt);

public sealed class HistoryAnswerService(IQuestionRepository repository)
{
    public HistoryResult Ask(string text)
    {
        var question = repository.GetOrAdd(Question.Create(text));
        return question.State switch
        {
            QuestionState.Verified => new HistoryResult(question.Id, AskOutcome.VerifiedHistory, question.VerifiedAnswer, question.VerifiedAt),
            QuestionState.PendingVerification => new HistoryResult(question.Id, AskOutcome.PendingVerification, null, null),
            _ => new HistoryResult(question.Id, AskOutcome.PendingHuman, null, null)
        };
    }
}
