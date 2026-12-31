using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using StockResearch.Core.Interfaces;
using UglyToad.PdfPig;

namespace StockResearch.Modules.CompanyDesk.Services;

public static partial class DocumentChunker
{
    public static IReadOnlyList<(int PageNo, string? Heading, string Text)> ExtractPdfChunks(Stream pdfStream)
    {
        var chunks = new List<(int PageNo, string? Heading, string Text)>();
        using var document = PdfDocument.Open(pdfStream);
        foreach (var page in document.GetPages())
        {
            var text = page.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var heading = lines.Length > 0 ? lines[0][..Math.Min(lines[0].Length, 120)] : null;
            chunks.Add((page.Number, heading, text));
        }

        return chunks;
    }

    public static IReadOnlyList<(int PageNo, string? Heading, string Text)> ExtractTextOrHtmlChunks(string rawText)
    {
        var stripped = HtmlTagRegex().Replace(rawText, " ");
        var normalized = WhitespaceRegex().Replace(stripped, " ").Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Array.Empty<(int, string?, string)>();
        }

        const int chunkSize = 1800;
        var chunks = new List<(int PageNo, string? Heading, string Text)>();
        var page = 1;
        for (var i = 0; i < normalized.Length; i += chunkSize)
        {
            var len = Math.Min(chunkSize, normalized.Length - i);
            var slice = normalized.Substring(i, len);
            chunks.Add((page++, $"Section {chunks.Count + 1}", slice));
        }

        return chunks;
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRegex();
}

public sealed class AiFilingDistillationService(IChatClient? chatClient = null) : IAiProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<FilingBriefDraft> GenerateFilingBriefAsync(
        string ticker,
        string companyName,
        string thesisSummary,
        IReadOnlyList<string> kpiLabels,
        IReadOnlyList<string> openQuestions,
        IReadOnlyList<(int PageNo, string? Heading, string Text)> chunks,
        CancellationToken ct = default)
    {
        if (chatClient is null || chunks.Count == 0)
        {
            return BuildDeterministicBrief(ticker, kpiLabels, openQuestions, chunks);
        }

        var contextText = string.Join("\n\n", chunks.Take(12).Select(c => $"[Page {c.PageNo} | {c.Heading}] {c.Text}"));
        var prompt = $$"""
            You are a single-user equity research assistant. Distill the filing excerpts for {{ticker}} ({{companyName}}) into strict JSON.
            Active thesis: {{thesisSummary}}
            Tracked KPIs: {{string.Join(", ", kpiLabels)}}
            Open questions: {{string.Join("; ", openQuestions)}}

            Excerpts:
            {{contextText}}

            Return ONLY JSON matching:
            {
              "kpiScorecard": [{"kpiLabel": "...", "currentValue": "...", "priorValue": "...", "quoteCitation": "...", "pageNo": 1}],
              "qoqChanges": ["..."],
              "thesisVerdict": "...",
              "modelName": "configured-llm"
            }
            """;

        try
        {
            var response = await chatClient.GetResponseAsync(prompt, cancellationToken: ct);
            var text = response.Text ?? "";
            var jsonStart = text.IndexOf('{');
            var jsonEnd = text.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var parsed = JsonSerializer.Deserialize<FilingBriefDraft>(text[jsonStart..(jsonEnd + 1)], JsonOptions);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
        }
        catch
        {
            // Fall back to deterministic cited extraction if LLM call fails
        }

        return BuildDeterministicBrief(ticker, kpiLabels, openQuestions, chunks);
    }

    public async Task<FilingQaAnswer> AnswerFilingQuestionAsync(
        string ticker,
        string question,
        IReadOnlyList<(int PageNo, string? Heading, string Text)> retrievedChunks,
        CancellationToken ct = default)
    {
        if (retrievedChunks.Count == 0)
        {
            return new FilingQaAnswer(
                $"No grounded excerpts were found in {ticker}'s archived filings for: \"{question}\". Upload a filing or refine the query.",
                Array.Empty<FilingQaCitation>(),
                chatClient is null ? "deterministic-grounding" : "configured-llm",
                IsGrounded: false);
        }

        if (chatClient is null)
        {
            var citations = retrievedChunks.Take(3).Select(c =>
            {
                var snippet = c.Text.Length > 240 ? c.Text[..240] + "..." : c.Text;
                return new FilingQaCitation(c.PageNo, c.Heading, snippet);
            }).ToList();

            var summary = $"Grounded answer from {retrievedChunks.Count} archived excerpt(s) for {ticker}: {citations[0].Quote}";
            return new FilingQaAnswer(summary, citations, "deterministic-grounding", IsGrounded: true);
        }

        var context = string.Join("\n\n", retrievedChunks.Take(6).Select(c => $"[Page {c.PageNo} | {c.Heading}] {c.Text}"));
        var prompt = $$"""
            Answer the question about {{ticker}} using ONLY the provided filing excerpts. Every claim must cite a page number and exact quote.
            If the excerpts do not contain the answer, state that explicitly.
            Question: {{question}}

            Excerpts:
            {{context}}

            Return ONLY JSON:
            {
              "answer": "...",
              "citations": [{"pageNo": 1, "sectionHeading": "...", "quote": "..."}],
              "modelName": "configured-llm",
              "isGrounded": true
            }
            """;

        try
        {
            var response = await chatClient.GetResponseAsync(prompt, cancellationToken: ct);
            var text = response.Text ?? "";
            var jsonStart = text.IndexOf('{');
            var jsonEnd = text.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var parsed = JsonSerializer.Deserialize<FilingQaAnswer>(text[jsonStart..(jsonEnd + 1)], JsonOptions);
                if (parsed is not null && parsed.Citations.Count > 0)
                {
                    return parsed;
                }
            }
        }
        catch
        {
            // Fall back to deterministic grounded excerpts
        }

        var fallbackCitations = retrievedChunks.Take(2).Select(c =>
            new FilingQaCitation(c.PageNo, c.Heading, c.Text.Length > 220 ? c.Text[..220] + "..." : c.Text)).ToList();

        return new FilingQaAnswer(
            $"Grounded excerpt match for {ticker}: {fallbackCitations[0].Quote}",
            fallbackCitations,
            "deterministic-grounding",
            IsGrounded: true);
    }

    private static FilingBriefDraft BuildDeterministicBrief(
        string ticker,
        IReadOnlyList<string> kpiLabels,
        IReadOnlyList<string> openQuestions,
        IReadOnlyList<(int PageNo, string? Heading, string Text)> chunks)
    {
        var scorecard = kpiLabels.Select((label, idx) =>
        {
            var match = chunks.FirstOrDefault(c => c.Text.Contains(label.Split(' ')[0], StringComparison.OrdinalIgnoreCase));
            var page = match.PageNo > 0 ? match.PageNo : (chunks.Count > 0 ? chunks[0].PageNo : 1);
            var quote = match.Text is not null
                ? match.Text[..Math.Min(match.Text.Length, 160)]
                : (chunks.Count > idx ? chunks[idx].Text[..Math.Min(chunks[idx].Text.Length, 160)] : "N/D");
            return new FilingKpiUpdateDto(label, "See cited excerpt", "N/D", quote, page);
        }).ToList();

        var changes = chunks.Take(3)
            .Select(c => $"Page {c.PageNo}: {(c.Text.Length > 140 ? c.Text[..140] + "..." : c.Text)}")
            .ToList();

        var verdict = openQuestions.Count > 0
            ? $"Reviewed {chunks.Count} archived page(s) for {ticker}; {openQuestions.Count} open question(s) remain under verification."
            : $"Reviewed {chunks.Count} archived page(s) for {ticker}; no ungrounded claims added.";

        return new FilingBriefDraft(scorecard, changes, verdict, "deterministic-grounding");
    }
}
