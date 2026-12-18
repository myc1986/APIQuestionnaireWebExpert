using Expert.Domain;

var q = Question.Create("  café  ");
Check(q.Text == "café", "Trim and NFC");
Check(q.Key == Question.Create("CAFE\u0301").Key, "Unicode canonical identity");
Check(q.Answer is null && q.Id != Guid.Empty, "Unanswered initial state");
var answered = q.WithAnswer("  oui ");
Check(answered.Id == q.Id && answered.Answer == "oui" && q.Answer is null, "Immutable answer transition");
Throws<InvalidOperationException>(() => answered.WithAnswer("non"));
Throws<ArgumentException>(() => Question.Create(" "));
Throws<ArgumentException>(() => Question.Create(new string('a', 2001)));
Throws<ArgumentNullException>(() => Question.Create(null!));
Throws<ArgumentException>(() => q.WithAnswer(" "));
Throws<ArgumentException>(() => q.WithAnswer(new string('a', 8001)));
Console.WriteLine("10 checks passed.");

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}
static void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}");
}
