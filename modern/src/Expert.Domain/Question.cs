using System.Text;

namespace Expert.Domain;

public sealed record Question
{
    private Question(Guid id, string text, string? answer)
    {
        Id = id;
        Text = text;
        Answer = answer;
    }

    public Guid Id { get; }
    public string Text { get; }
    public string? Answer { get; }
    public string Key => Text.ToUpperInvariant().Normalize(NormalizationForm.FormC);

    public static Question Create(string text) => new(Guid.NewGuid(), Clean(text, 2000), null);

    public Question WithAnswer(string answer)
    {
        if (Answer is not null)
        {
            throw new InvalidOperationException("question_already_answered");
        }
        return new Question(Id, Text, Clean(answer, 8000));
    }

    private static string Clean(string value, int maximum)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > maximum || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("invalid_text", nameof(value));
        }
        var normalized = value.Trim().Normalize(NormalizationForm.FormC);
        if (normalized.Length > maximum)
        {
            throw new ArgumentException("invalid_text", nameof(value));
        }
        return normalized;
    }
}
