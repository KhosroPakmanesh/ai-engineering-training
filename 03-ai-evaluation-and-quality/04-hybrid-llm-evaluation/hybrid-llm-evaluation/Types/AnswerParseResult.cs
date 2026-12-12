namespace HybridLlmEvaluation;

public sealed record AnswerParseResult(
    bool? JsonValidBool,
    bool? StructureValidBool,
    ParsedAnswer? ParsedAnswer,
    string? DetailString);
