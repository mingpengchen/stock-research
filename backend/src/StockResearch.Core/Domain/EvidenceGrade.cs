namespace StockResearch.Core.Domain;

public enum EvidenceGrade
{
    A,
    AMinus,
    B,
    C,
    M
}

public static class EvidenceGradeExtensions
{
    public static string ToDbString(this EvidenceGrade grade) => grade switch
    {
        EvidenceGrade.A => "A",
        EvidenceGrade.AMinus => "A-",
        EvidenceGrade.B => "B",
        EvidenceGrade.C => "C",
        EvidenceGrade.M => "M",
        _ => throw new ArgumentOutOfRangeException(nameof(grade), grade, "Unsupported evidence grade")
    };

    public static EvidenceGrade ParseDbString(string value) => value switch
    {
        "A" => EvidenceGrade.A,
        "A-" => EvidenceGrade.AMinus,
        "B" => EvidenceGrade.B,
        "C" => EvidenceGrade.C,
        "M" => EvidenceGrade.M,
        _ => throw new ArgumentException($"Unknown evidence grade '{value}'", nameof(value))
    };
}
