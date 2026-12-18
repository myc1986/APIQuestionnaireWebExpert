namespace Expert.Domain;

public sealed record HistoryModel(
    string Id, bool Enabled, bool Local, bool ApprovedForHistorySelection,
    string[] SupportedLocales, int MaxBillableInputTokens, int MaxOutputTokens,
    decimal InputEurPerMillion, decimal OutputEurPerMillion, decimal FixedEur,
    DateTimeOffset PriceValidUntil)
{
    // Conservative maximum, not a quoted actual invoice. Positive costs round upward.
    public decimal MaximumChargeEur => Math.Ceiling(
        (InputEurPerMillion * MaxBillableInputTokens / 1_000_000m +
         OutputEurPerMillion * MaxOutputTokens / 1_000_000m + FixedEur) * 1_000_000m) / 1_000_000m;
}

public static class AiRoutingPolicy
{
    public static IReadOnlyList<HistoryModel> Eligible(IEnumerable<HistoryModel> catalog,
        string locale, int conservativeInputTokens, DateTimeOffset now, bool allowExternal)
    {
        if (conservativeInputTokens <= 0) throw new ArgumentOutOfRangeException(nameof(conservativeInputTokens));
        return catalog.Where(m =>
                !string.IsNullOrWhiteSpace(m.Id) && m.Enabled && m.ApprovedForHistorySelection &&
                (m.Local || allowExternal) && m.PriceValidUntil > now &&
                m.MaxBillableInputTokens >= conservativeInputTokens && m.MaxBillableInputTokens <= 128_000 &&
                m.MaxOutputTokens is >= 32 and <= 4096 &&
                m.InputEurPerMillion is >= 0 and <= 10_000 &&
                m.OutputEurPerMillion is >= 0 and <= 10_000 && m.FixedEur is >= 0 and <= 1000 &&
                m.SupportedLocales is not null &&
                m.SupportedLocales.Any(l => l == "*" || string.Equals(l, locale, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(m => m.MaximumChargeEur).ThenByDescending(m => m.Local).ThenBy(m => m.Id, StringComparer.Ordinal)
            .ToArray();
    }
}

public interface IAiBudgetLedger
{
    // Atomic: a reservation consumes the maximum possible cost for the UTC month.
    // Unknown/failed API billing is never automatically refunded.
    bool TryReserve(DateTimeOffset now, decimal monthlyLimitEur, decimal maximumChargeEur);
}

public sealed record HumanFallbackRequest(Guid Id, Guid QuestionId, string Reason,
    DateTimeOffset CreatedAt, DateTimeOffset? ResolvedAt, Guid? VerifiedRevision);

public interface IHumanFallbackQueue
{
    HumanFallbackRequest GetOrCreate(Guid questionId, string reason, DateTimeOffset now);
    HumanFallbackRequest? Find(Guid requestId);
    IReadOnlyList<HumanFallbackRequest> Pending(int limit);
    bool TryResolve(Guid requestId, Guid verifiedRevision, DateTimeOffset now);
}
