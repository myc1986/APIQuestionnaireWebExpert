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
var date = DateTimeOffset.UtcNow;
HistoryModel Model(string id, decimal price, bool local = false, bool qualified = true, string language = "fr") =>
    new(id, true, local, qualified, [language], 4096, 64, price, price, 0m, date.AddDays(1), new ModelBenchmark(0.99m, 1m, 500, 300, 30, date.AddDays(1)));
var cheapest = Model("cheapest", 1m);
var expensive = Model("expensive", 2m);
var unqualified = Model("unqualified", 0m, qualified: false);
var foreign = Model("foreign", 0m, language: "en");
var local = Model("local", 0m, local: true);
var expired = Model("expired", 0m) with { PriceValidUntil = date.AddDays(-1) };
Check(AiRoutingPolicy.Eligible([expensive, unqualified, cheapest, foreign, expired], "fr", 100, date, true).Select(x=>x.Id).SequenceEqual(["cheapest","expensive"]), "Cost-ranked and qualified");
Check(AiRoutingPolicy.Eligible([cheapest, local], "fr", 100, date, false).Single().Id == "local", "Remote opt-in");
Check(AiRoutingPolicy.Eligible([local], "fr", 5000, date, false).Count == 0, "Context capacity");
Check(local.MaximumChargeEur == 0m && cheapest.MaximumChargeEur > 0m, "Conservative cost");
var slow = Model("slow", 0m, local: true) with { Benchmark = new ModelBenchmark(0.99m, 1m, 20000, 300, 30, date.AddDays(1)) };
var unsafeModel = Model("unsafe", 0m, local: true) with { Benchmark = new ModelBenchmark(0.80m, 0.90m, 100, 100, 10, date.AddDays(1)) };
Check(AiRoutingPolicy.Eligible([slow, unsafeModel, cheapest], "fr", 100, date, true).Single().Id == "cheapest", "Quality and latency gates");
var expensiveLocal = Model("local-qualified", 2m, local: true);
Check(AiRoutingPolicy.Eligible([cheapest, expensiveLocal], "fr", 100, date, true).First().Id == "local-qualified", "Local-first qualified");
var efficientLocal = Model("fast-local", 0m, local: true) with { Benchmark = new ModelBenchmark(0.99m, 1m, 100, 100, 10, date.AddDays(1)) };
Check(AiRoutingPolicy.Eligible([local, efficientLocal], "fr", 100, date, true).First().Id == "fast-local", "Latency and token ranking");
// Authorization acceptance: verified issuer/subject, scope and explicit assignments.
var ownerIdentity = new AccessIdentity("https://id.example.test", "owner");
var otherIdentity = new AccessIdentity("https://id.example.test", "other");
var expertIdentity = new AccessIdentity("https://id.example.test", "expert");
var reviewerIdentity = new AccessIdentity("https://id.example.test", "reviewer");
var ownerActor = new AccessActor(ownerIdentity, "scope-a", AccessRole.Requester);
var expertActor = new AccessActor(expertIdentity, "scope-a", AccessRole.Expert);
var reviewerActor = new AccessActor(reviewerIdentity, "scope-a", AccessRole.Reviewer);
var resource = new RequestAccess(Guid.NewGuid(), "scope-a", ownerIdentity, expertIdentity, reviewerIdentity, expertIdentity);
Check(!ResourceAccessPolicy.Allows(null, resource, RequestOperation.Read), "Unauthenticated denied");
Check(ResourceAccessPolicy.Allows(ownerActor, resource, RequestOperation.Read), "Owner reads own request");
Check(!ResourceAccessPolicy.Allows(ownerActor with { Identity = otherIdentity }, resource, RequestOperation.Read), "Other requester denied");
Check(!ResourceAccessPolicy.Allows(ownerActor with { Scope = "scope-b" }, resource, RequestOperation.Read), "Cross scope denied");
Check(!ResourceAccessPolicy.Allows(ownerActor with { Identity = new AccessIdentity("https://other.example.test", "owner") }, resource, RequestOperation.Read), "Issuer collision denied");
Check(ResourceAccessPolicy.Allows(ownerActor, resource, RequestOperation.RequestHumanReview), "Owner can request human review");
Check(!ResourceAccessPolicy.Allows(ownerActor, resource, RequestOperation.SubmitAnswer), "Requester cannot submit an expert answer");
Check(ResourceAccessPolicy.Allows(expertActor, resource, RequestOperation.SubmitAnswer), "Assigned expert can answer");
Check(!ResourceAccessPolicy.Allows(expertActor, resource with { AssignedExpert = otherIdentity }, RequestOperation.SubmitAnswer), "Unassigned expert denied");
Check(ResourceAccessPolicy.Allows(reviewerActor, resource, RequestOperation.VerifyAnswer), "Independent assigned reviewer can verify");
Check(!ResourceAccessPolicy.Allows(reviewerActor, resource with { AnswerAuthor = reviewerIdentity }, RequestOperation.VerifyAnswer), "Self verification denied");
Check(!ResourceAccessPolicy.Allows(reviewerActor, resource with { AnswerAuthor = null }, RequestOperation.VerifyAnswer), "Missing provenance denied");
Check(!ResourceAccessPolicy.Allows(ownerActor with { Role = AccessRole.Administrator }, resource, RequestOperation.Read), "Administrator has no implicit read access");
Check(!ResourceAccessPolicy.Allows(ownerActor, resource, (RequestOperation)999), "Unknown operation denied");
Check(!ResourceAccessPolicy.Allows(ownerActor, resource with { Id = Guid.Empty }, RequestOperation.Read), "Invalid resource denied");
Console.WriteLine("41 checks passed.");

static void Check(bool condition, string name) { if (!condition) throw new Exception(name); }
static void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}");
}
