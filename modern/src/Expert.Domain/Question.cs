using System.Text;

namespace Expert.Domain;

public enum QuestionState { PendingHuman, PendingVerification, Verified }

public sealed record Question
{
    private Question(Guid id, string text, string? candidate, Guid? revision, DateTimeOffset? verifiedAt)
    {
        Id = id;
        Text = text;
        Candidate = candidate;
        AnswerRevision = revision;
        VerifiedAt = verifiedAt;
    }

    public Guid Id { get; }
    public string Text { get; }
    // Candidates are only for reviewers; public/automated answers use VerifiedAnswer.
    public string? Candidate { get; }
    public Guid? AnswerRevision { get; }
    public DateTimeOffset? VerifiedAt { get; }
    public string? VerifiedAnswer => State == QuestionState.Verified ? Candidate : null;
    public QuestionState State => VerifiedAt is not null ? QuestionState.Verified :
        Candidate is not null ? QuestionState.PendingVerification : QuestionState.PendingHuman;
    public string Key => Text.ToUpperInvariant().Normalize(NormalizationForm.FormC);

    public static Question Create(string text) => new(Guid.NewGuid(), Clean(text, 2000), null, null, null);

    // Persistence adapters may rehydrate records; never derive approval from imported free text.
    public static Question Restore(Guid id, string text, string? candidate, Guid? revision, DateTimeOffset? verifiedAt)
    {
        if (id == Guid.Empty || (candidate is null) != (revision is null) ||
            revision == Guid.Empty || (candidate is null && verifiedAt is not null) ||
            (verifiedAt is not null && verifiedAt.Value == default))
            throw new ArgumentException("invalid_persisted_question");
        return new Question(id, Clean(text, 2000), candidate is null ? null : Clean(candidate, 8000),
            revision, verifiedAt?.ToUniversalTime());
    }

    public Question WithHumanAnswer(string answer)
    {
        if (State != QuestionState.PendingHuman) throw new InvalidOperationException("question_not_pending_human");
        return new Question(Id, Text, Clean(answer, 8000), Guid.NewGuid(), null);
    }

    public Question Verify(Guid revision, DateTimeOffset verifiedAt)
    {
        CheckReview(revision);
        if (verifiedAt == default) throw new ArgumentException("invalid_verification_time", nameof(verifiedAt));
        return new Question(Id, Text, Candidate, AnswerRevision, verifiedAt.ToUniversalTime());
    }

    public Question Reject(Guid revision)
    {
        CheckReview(revision);
        return new Question(Id, Text, null, null, null);
    }

    private void CheckReview(Guid revision)
    {
        if (State != QuestionState.PendingVerification || revision == Guid.Empty || AnswerRevision != revision)
            throw new InvalidOperationException("stale_or_missing_candidate");
    }

    private static string Clean(string value, int maximum)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > maximum || string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("invalid_text", nameof(value));
        var normalized = value.Trim().Normalize(NormalizationForm.FormC);
        if (normalized.Length > maximum) throw new ArgumentException("invalid_text", nameof(value));
        return normalized;
    }
}
