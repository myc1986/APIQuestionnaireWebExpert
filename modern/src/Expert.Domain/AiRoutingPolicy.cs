namespace Expert.Domain;

public sealed record ModelBenchmark(decimal Precision, decimal AbstentionRecall, int P95LatencyMs, int MedianInputTokens, int MedianOutputTokens, DateTimeOffset ValidUntil);

public sealed record RoutingCriteria(decimal MinimumPrecision = 0.95m, decimal MinimumAbstentionRecall = 0.99m, int MaximumP95LatencyMs = 10000,
    decimal CostWeight = 0.45m, decimal QualityWeight = 0.30m, decimal LatencyWeight = 0.15m, decimal TokenWeight = 0.10m);

public sealed record HistoryModel(
    string Id, bool Enabled, bool Local, bool ApprovedForHistorySelection,
    string[] SupportedLocales, int MaxBillableInputTokens, int MaxOutputTokens,
    decimal InputEurPerMillion, decimal OutputEurPerMillion, decimal FixedEur,
    DateTimeOffset PriceValidUntil, ModelBenchmark? Benchmark = null)
{
    // Conservative maximum, not a quoted actual invoice. Positive costs round upward.
    public decimal MaximumChargeEur => Math.Ceiling(
        (InputEurPerMillion * MaxBillableInputTokens / 1_000_000m +
         OutputEurPerMillion * MaxOutputTokens / 1_000_000m + FixedEur) * 1_000_000m) / 1_000_000m;
}

public static class AiRoutingPolicy
{
    public static IReadOnlyList<HistoryModel> Eligible(IEnumerable<HistoryModel> catalog,
        string locale, int conservativeInputTokens, DateTimeOffset now, bool allowExternal, RoutingCriteria? criteria = null)
    {
        if (conservativeInputTokens <= 0) throw new ArgumentOutOfRangeException(nameof(conservativeInputTokens));
        criteria ??= new RoutingCriteria();
        if (criteria.MinimumPrecision is < 0 or > 1 || criteria.MinimumAbstentionRecall is < 0 or > 1 ||
            criteria.MaximumP95LatencyMs <= 0 || criteria.CostWeight < 0 || criteria.QualityWeight < 0 ||
            criteria.LatencyWeight < 0 || criteria.TokenWeight < 0 ||
            criteria.CostWeight + criteria.QualityWeight + criteria.LatencyWeight + criteria.TokenWeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(criteria));
        var eligible = catalog.Where(m =>
                !string.IsNullOrWhiteSpace(m.Id) && m.Enabled && m.ApprovedForHistorySelection &&
                (m.Local || allowExternal) && m.PriceValidUntil > now &&
                m.MaxBillableInputTokens >= conservativeInputTokens && m.MaxBillableInputTokens <= 128_000 &&
                m.MaxOutputTokens is >= 32 and <= 4096 &&
                m.InputEurPerMillion is >= 0 and <= 10_000 &&
                m.OutputEurPerMillion is >= 0 and <= 10_000 && m.FixedEur is >= 0 and <= 1000 &&
                m.Benchmark is { } benchmark && benchmark.ValidUntil > now &&
                benchmark.Precision >= criteria.MinimumPrecision && benchmark.Precision <= 1m &&
                benchmark.AbstentionRecall >= criteria.MinimumAbstentionRecall && benchmark.AbstentionRecall <= 1m &&
                benchmark.P95LatencyMs > 0 && benchmark.P95LatencyMs <= criteria.MaximumP95LatencyMs &&
                benchmark.MedianInputTokens > 0 && benchmark.MedianInputTokens <= m.MaxBillableInputTokens &&
                benchmark.MedianOutputTokens > 0 && benchmark.MedianOutputTokens <= m.MaxOutputTokens &&
                m.SupportedLocales is not null &&
                m.SupportedLocales.Any(l => l == "*" || string.Equals(l, locale, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        // Local-first among qualified candidates; compare the quality/efficiency trade-off within each tier.
        if (eligible.Length == 0) return eligible;
        var maxCost = Math.Max(0.000001m, eligible.Max(m => m.MaximumChargeEur));
        var maxTokens = eligible.Max(m => m.Benchmark!.MedianInputTokens + m.Benchmark.MedianOutputTokens);
        return eligible.OrderByDescending(m => m.Local)
            .ThenBy(m => Score(m, criteria, maxCost, maxTokens))
            .ThenBy(m => m.MaximumChargeEur).ThenBy(m => m.Id, StringComparer.Ordinal).ToArray();
    }

    private static decimal Score(HistoryModel model, RoutingCriteria criteria, decimal maxCost, int maxTokens)
    {
        var b = model.Benchmark!;
        var qualityLoss = 1m - (b.Precision + b.AbstentionRecall) / 2m;
        return criteria.CostWeight * model.MaximumChargeEur / maxCost +
               criteria.QualityWeight * qualityLoss +
               criteria.LatencyWeight * b.P95LatencyMs / criteria.MaximumP95LatencyMs +
               criteria.TokenWeight * (b.MedianInputTokens + b.MedianOutputTokens) / maxTokens;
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
    bool TryResolveOriginalQuestion(Guid questionId, Guid verifiedRevision, DateTimeOffset now);
}
