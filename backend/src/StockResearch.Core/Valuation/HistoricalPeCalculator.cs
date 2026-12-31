using StockResearch.Core.Domain;

namespace StockResearch.Core.Valuation;

public sealed record ComputedHistoricalPePoint(
    DateOnly AsOfDate,
    decimal ClosePrice,
    decimal NtmEps,
    decimal Fy1Weight,
    decimal Fy2Weight,
    decimal ForwardPe,
    HistoricalPeSeriesKind SeriesKind,
    EvidenceGrade Grade,
    string MethodologyNote,
    string SourceProvider,
    Guid? RawBlobId);

public static class HistoricalPeCalculator
{
    public static ComputedHistoricalPePoint? ComputePointInTime1BF(
        DateOnly asOfDate,
        decimal closePrice,
        DateOnly fy1PeriodEnd,
        decimal fy1Eps,
        decimal fy2Eps,
        HistoricalPeSeriesKind seriesKind,
        EvidenceGrade grade,
        string sourceProvider,
        Guid? rawBlobId = null)
    {
        if (closePrice <= 0)
        {
            return null;
        }

        var (fy1Weight, fy2Weight) = ValuationEngine.ComputeTimeWeights(asOfDate, fy1PeriodEnd);
        var ntmEps = Math.Round(fy1Weight * fy1Eps + fy2Weight * fy2Eps, 6, MidpointRounding.AwayFromZero);
        if (ntmEps <= 0)
        {
            return null;
        }

        var forwardPe = Math.Round(closePrice / ntmEps, 6, MidpointRounding.AwayFromZero);
        var note = seriesKind switch
        {
            HistoricalPeSeriesKind.PointInTime1BF => "Daily point-in-time blended FY1/FY2 consensus 1BF P/E.",
            HistoricalPeSeriesKind.Imported1BF => "Imported historical 1BF consensus P/E series.",
            HistoricalPeSeriesKind.RealizedForwardProxy => "Grade C free proxy: daily close divided by realized next-4-quarter SEC XBRL actual EPS.",
            HistoricalPeSeriesKind.TrailingPeProxy => "Grade C free proxy: daily close divided by trailing 12-month SEC XBRL actual EPS.",
            _ => "Computed forward P/E series."
        };

        return new ComputedHistoricalPePoint(
            asOfDate,
            closePrice,
            ntmEps,
            fy1Weight,
            fy2Weight,
            forwardPe,
            seriesKind,
            grade,
            note,
            sourceProvider,
            rawBlobId);
    }
}
