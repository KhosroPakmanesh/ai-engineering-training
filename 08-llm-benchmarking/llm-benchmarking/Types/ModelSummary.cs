using System.Text.Json.Serialization;

namespace LlmBenchmarking;

// Null means there were no applicable observations for a measurement.
public sealed record ModelSummary(
    [property: JsonPropertyName("attempt_count")] int AttemptCountInt,
    [property: JsonPropertyName("json_valid_rate")] double JsonValidRateDouble,
    [property: JsonPropertyName("shape_valid_rate")] double ShapeValidRateDouble,
    [property: JsonPropertyName("required_fact_recall")] double? FactRecallDouble,
    [property: JsonPropertyName("forbidden_fact_rate")] double? ForbiddenFactRateDouble,
    [property: JsonPropertyName("exact_match_rate")] double? ExactMatchRateDouble,
    [property: JsonPropertyName("evidence_pass_rate")] double? EvidencePassRateDouble,
    [property: JsonPropertyName("error_rate")] double ErrorRateDouble,
    [property: JsonPropertyName("p50_ms")] double? P50MillisecondsDouble,
    [property: JsonPropertyName("p95_ms")] double? P95MillisecondsDouble);
