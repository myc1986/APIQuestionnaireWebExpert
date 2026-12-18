using Expert.Domain;

var q = Question.Create("  café  ");
Check(q.Text == "café", "Trim and NFC");
Check(q.Key == Question.Create("CAFE\u0301").Key, "Unicode canonical identity");
Check(q.State == QuestionState.PendingHuman && q.VerifiedAnswer is null, "Pending human");
var candidate = q.WithHumanAnswer("  oui ");
Check(candidate.Id == q.Id && candidate.Candidate == "oui" && candidate.VerifiedAnswer is null, "Unverified candidate hidden");
Check(candidate.State == QuestionState.PendingVerification && q.State == QuestionState.PendingHuman, "Immutable transition");
Throws<InvalidOperationException>(() => candidate.WithHumanAnswer("non"));
Throws<InvalidOperationException>(() => candidate.Verify(Guid.NewGuid(), DateTimeOffset.UtcNow));
var approved = candidate.Verify(candidate.AnswerRevision!.Value, DateTimeOffset.UtcNow);
Check(approved.VerifiedAnswer == "oui" && approved.VerifiedAt is not null && approved.State == QuestionState.Verified, "Approval exposes source");
Throws<InvalidOperationException>(() => approved.WithHumanAnswer("non"));
var rejected = candidate.Reject(candidate.AnswerRevision.Value);
Check(rejected.State == QuestionState.PendingHuman && rejected.VerifiedAnswer is null, "Rejection");
var newCandidate = rejected.WithHumanAnswer("nouvelle");
Throws<InvalidOperationException>(() => newCandidate.Verify(candidate.AnswerRevision.Value, DateTimeOffset.UtcNow));
Throws<ArgumentException>(() => Question.Create(" "));
Throws<ArgumentException>(() => Question.Create(new string('a', 2001)));
Throws<ArgumentNullException>(() => Question.Create(null!));
Throws<ArgumentException>(() => q.WithHumanAnswer(" "));
Throws<ArgumentException>(() => q.WithHumanAnswer(new string('a', 8001)));
var restored = Question.Restore(approved.Id, approved.Text, approved.Candidate, approved.AnswerRevision, approved.VerifiedAt);
Check(restored == approved, "Restore verified provenance");
Throws<ArgumentException>(() => Question.Restore(q.Id, q.Text, null, null, DateTimeOffset.UtcNow));
Throws<ArgumentException>(() => Question.Restore(q.Id, q.Text, "unverified", null, null));
Console.WriteLine("19 checks passed.");

static void Check(bool condition, string name) { if (!condition) throw new Exception(name); }
static void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}");
}
