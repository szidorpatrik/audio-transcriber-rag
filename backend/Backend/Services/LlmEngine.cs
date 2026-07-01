using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Backend.Client.Models;
using Pgvector;

namespace Backend.Services;

public interface ILlmEngine
{
    Task<string> CleanTranscriptAsync(string rawText, CancellationToken ct = default);
    Task<string> GenerateSummaryAsync(string cleanText, CancellationToken ct = default);
    Task<string> GenerateDescriptionAsync(string cleanText, CancellationToken ct = default);

    List<TranscriptChunk> CreateSemanticChunks(Guid transcriptId, string cleanedText,
        int wordsPerChunk = 300, int overlapWords = 50);

    Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken ct = default);

    Task<List<BulletPoint>> ExtractBulletPointsAsync(string cleanText, Guid transcriptId,
        CancellationToken ct = default);

    Task<string> SendChatRequestAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);
}

public sealed partial class LlmEngine(HttpClient httpClient, AppEnvironment env, ILogger<LlmEngine> logger) : ILlmEngine
{
    public async Task<string> CleanTranscriptAsync(string rawText, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return string.Empty;

        // 1. Tokenize roughly by splitting into an array of words
        var words = rawText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // 2. If it's a short transcript (under ~3,000 words), process it in one single fast shot
        if (words.Length <= 3000)
        {
            return await CleanChunkWithContextAsync(precedingContext: string.Empty, currentText: rawText, ct);
        }

        // 3. Otherwise, initiate our sliding-window context loop
        var cleanedTranscriptBuilder = new StringBuilder();
        const int chunkSize = 2500;
        const int overlapSize = 200;
        var index = 0;

        while (index < words.Length)
        {
            // Extract the current segment of words to clean
            var currentChunkWords = words.Skip(index).Take(chunkSize).ToArray();
            var currentChunkText = string.Join(" ", currentChunkWords);

            // Extract the trailing words from the previous window to act as continuity context
            var precedingContext = string.Empty;
            if (index > 0)
            {
                var contextStart = Math.Max(0, index - overlapSize);
                var contextCount = index - contextStart;
                var contextWords = words.Skip(contextStart).Take(contextCount).ToArray();
                precedingContext = string.Join(" ", contextWords);
            }

            // Send to the LLM
            var cleanedChunk = await CleanChunkWithContextAsync(precedingContext, currentChunkText, ct);

            // Stitch the cleaned chunks together cleanly
            if (cleanedTranscriptBuilder.Length > 0 && !string.IsNullOrWhiteSpace(cleanedChunk))
            {
                cleanedTranscriptBuilder.Append(' ');
            }

            cleanedTranscriptBuilder.Append(cleanedChunk);

            // Step forward by the full chunk size (no overlap subtraction needed because overlap is read-only)
            index += chunkSize;
        }

        return cleanedTranscriptBuilder.ToString();
    }

    /// <summary>
    /// Sub-handler that injects continuity context to the prompt, ensuring the LLM only outputs the newly cleaned segment.
    /// </summary>
    private async Task<string> CleanChunkWithContextAsync(string precedingContext, string currentText,
        CancellationToken ct)
    {
        var systemPrompt =
            """
            You are cleaning an automatically generated Whisper transcript.
            Your task is transcript restoration, NOT rewriting.

            Rules:
            - Preserve the speaker's original language and meaning, tone, wording, and speaking style.
            - Keep profanity, slang, filler words, and rhetorical phrasing when intentional.
            - Fix obvious transcription errors, spelling mistakes, punctuation, capitalization, and sentence boundaries.
            - Break long run-on text into readable paragraphs.
            - Preserve spoken cadence and personality.
            - Do NOT summarize.
            - Do NOT paraphrase unless necessary to fix broken grammar.
            - Do NOT add new information.
            - Do NOT change opinions, claims, or emphasis.
            - Do NOT make the speaker sound more formal or professional.
            - If a phrase is unclear, prefer preserving the original wording rather than inventing meaning.
            - Keep proper nouns exactly as spoken unless the correction is highly certain.
            - Output ONLY the cleaned transcript text.
            """;

        string userPrompt;

        // If we have history, instruct Qwen to use it for continuity but NOT to emit it
        if (!string.IsNullOrWhiteSpace(precedingContext))
        {
            systemPrompt +=
                "\n\nCRITICAL: You will be provided with 'Preceding Context' to maintain sentence and punctuation continuity. Do NOT include, repeat, or re-clean any text from the Preceding Context in your final output response. Output ONLY the cleaned version of 'Current Text to Clean'.";

            userPrompt =
                $"""
                 Preceding Context (For reference only. Do NOT clean or output this):
                 ... {precedingContext}

                 Current Text to Clean:
                 {currentText}
                 """;
        }
        else
        {
            userPrompt = currentText;
        }

        var llmResult = await ExecuteChatCompletionAsync(systemPrompt, userPrompt, requestJson: false, ct);
        return CleanLlmTranscript(llmResult);
    }

    public async Task<string> GenerateSummaryAsync(string cleanText, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cleanText)) return string.Empty;
        var systemPrompt =
            $"""
             You are a structured data extraction system specialized in creating highly optimized summaries from audio transcripts. These summaries are used directly as RAG (Retrieval-Augmented Generation) metadata and displayed in a corporate learning UI.

             Rules:
             - Preserve the original language.
             - Provide a concise summary: Exactly 2-4 sentences. Use clear, neutral, professional business language. Focus only on high-level corporate facts, core decisions, risks, and outcomes.

             RAG & DATABASE RETRIEVAL OPTIMIZATION:
             - NO ANAPHORA/AMBIGUOUS PRONOUNS: Avoid relying on pronouns like "they," "this company," "the platform," or "the sequel." Always explicitly use the actual proper nouns so each data chunk is independently searchable.
             - HIGH KEYWORD DENSITY: Ensure core industry mechanisms (e.g., "self-publishing," "third-party exclusivity," "market trends," "distribution rights") are explicitly stated to maximize semantic search match rates.

             CRITICAL DATA INTEGRITY & ENTITY PROTECTION:
             - DATA BINDING: Any percentage, financial metric, or market statistic MUST remain strictly bound to the exact entity it belongs to in the text.
             - NO CORPORATE WARPING: Maintain an objective tone, but do not rewrite the underlying facts to force an informal transcript into a conventional corporate narrative. If a detail is missing or ambiguous, omit it entirely. Do not extrapolate.

             Output ONLY the raw unformatted summary text block. Do not include any JSON wrapper tags or markdown code fences.
             """;

        var llmResult = await ExecuteChatCompletionAsync(systemPrompt, cleanText, requestJson: false, ct);
        return CleanLlmTranscript(llmResult);
    }

    public async Task<string> GenerateDescriptionAsync(string cleanText,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cleanText)) return string.Empty;
        const string systemPrompt =
            $"""
             You are a structured data extraction system specialized in creating highly optimized summary titles from audio transcripts used directly as RAG metadata.

             Rules:
             - Preserve the original language.
             - Generate a summary title: Maximum 20 words. Clear, professional, and focused on the core strategic business topic.
             - NO ANAPHORA/AMBIGUOUS PRONOUNS: Always explicitly use the actual proper nouns instead of pronouns.

             Output ONLY the raw unformatted title text. Do not include markdown code fences or quotes.
             """;

        var llmResult = await ExecuteChatCompletionAsync(systemPrompt, cleanText, requestJson: false, ct);
        return CleanLlmTranscript(llmResult);
    }

    public async Task<List<BulletPoint>> ExtractBulletPointsAsync(string cleanText, Guid transcriptId,
        CancellationToken ct = default)
    {
        var bulletPoints = new List<BulletPoint>();
        if (string.IsNullOrWhiteSpace(cleanText)) return bulletPoints;

        const string systemPrompt =
            """
            You are a structured data extraction system specialized in creating highly optimized, deeply descriptive bullet points from audio transcripts used directly as RAG metadata.
            You are a strict JSON-only responder. Return ONLY valid JSON. Do not include any explanations, markdown, or code fences.

            Required JSON schema:
            {
              "bulletpoints": [
                {
                  "title": "string",
                  "details": "string"
                }
              ]
            }

            BULLETPOINT CONSTRAINTS & DENSITY:
            - LANGUAGE: Preserve the original language.
            - EXHAUSTIVE DETAIL & COMPREHENSIVENESS: The "details" field for each bullet point must be thorough, long, and highly descriptive. Avoid brief or superficial summaries. Each point should read like an information-dense paragraph explaining the underlying mechanics completely.
            - MANDATORY ACRONYM & TECHNICAL EXPANSION: Whenever an acronym, abbreviations, or specialized industry term is encountered (e.g., NCB, CBTL, IECEE, CMC, TRF), you MUST explicitly spell out its full title in uppercase and provide a comprehensive explanation of its operational role, meaning, and hierarchy.
            - THEMATIC CONSOLIDATION: Each bullet point must cover a completely distinct, non-overlapping concept. If multiple events feed into the same overarching narrative or controversy, consolidate them into a single comprehensive bullet point instead of splitting them across multiple entries.

            RAG & DATABASE RETRIEVAL OPTIMIZATION:
            - NO ANAPHORA/AMBIGUOUS PRONOUNS: Avoid relying on pronouns like "they," "this company," etc. Always explicitly use the actual proper nouns so each data chunk is independently searchable.
            - HIGH KEYWORD DENSITY: Ensure core industry mechanisms are explicitly stated to maximize semantic search match rates.
            - SOURCING INTEGRITY: Explicitly distinguish between the Speaker's opinion, specific individuals or commenters quoted, and broader external organizations. Never conflate a single user's comment with a systematic institutional stance.
            """;

        try
        {
            var jsonResult = await ExecuteChatCompletionAsync(systemPrompt, cleanText, requestJson: true, ct);
            var wrapper = JsonSerializer.Deserialize<BulletPointJsonWrapper>(jsonResult, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (wrapper?.Bulletpoints != null)
            {
                bulletPoints.AddRange(wrapper.Bulletpoints.Select((item, i) => new BulletPoint
                {
                    TranscriptId = transcriptId,
                    Title = item.Title ?? "Key Takeaway",
                    Content = item.Details ?? string.Empty,
                    Position = i,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }));
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to parse structured JSON bullet points matching your schema constraints.");
        }

        return bulletPoints;
    }

    private async Task<string> ExecuteChatCompletionAsync(string systemPrompt, string userPrompt, bool requestJson,
        CancellationToken ct)
    {
        logger.LogInformation("Dispatching prompt block execution context to target inference server: {Url}",
            env.LlmUrl);

        var payload = new ChatCompletionRequest
        {
            Model = "default",
            Temperature = 0.3,
            Messages =
            [
                new ChatMessage { Role = "system", Content = systemPrompt },
                new ChatMessage { Role = "user", Content = userPrompt }
            ]
        };

        if (requestJson)
        {
            payload.ResponseFormat = new ChatResponseFormat { Type = "json_object" };
        }

        using var response = await httpClient.PostAsJsonAsync(new Uri(env.LlmUrl), payload, ct);

        if (!response.IsSuccessStatusCode)
        {
            var errorReason = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("LLM Container returned a status error {Code}. Details: {Details}", response.StatusCode,
                errorReason);
            throw new HttpRequestException($"LLM endpoint processing failed with status code {response.StatusCode}.");
        }

        var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(cancellationToken: ct);
        return completion?.Choices?.FirstOrDefault()?.Message?.Content.Trim() ?? string.Empty;
    }

    private static string CleanLlmTranscript(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var cleaned = WebUtility.HtmlDecode(text);

        // 1. Strip Markdown wrappers entirely (replace with empty string)
        cleaned = MarkdownCodeFenceRegex().Replace(cleaned, "");

        // 2. Clear out unprintable or noise control entities
        cleaned = InvalidCharacterRegex().Replace(cleaned, "");

        // 3. Keep multiple blank lines grouped into a clean double-newline paragraph break \n\n
        cleaned = MultipleBlankLinesRegex().Replace(cleaned, "\n\n");

        // 4. Compress multiple spaces/tabs into a SINGLE space (" ") instead of clearing them out entirely
        cleaned = MultipleWhitespaceRegex().Replace(cleaned, " ");

        return cleaned.Trim();
    }

    public List<TranscriptChunk> CreateSemanticChunks(Guid transcriptId, string cleanedText,
        int wordsPerChunk = 300, int overlapWords = 50)
    {
        var chunks = new List<TranscriptChunk>();
        if (string.IsNullOrWhiteSpace(cleanedText)) return chunks;

        var words = cleanedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return chunks;

        var index = 0;
        var chunkIndex = 0;

        while (index < words.Length)
        {
            var take = Math.Min(wordsPerChunk, words.Length - index);
            var chunkWords = words.Skip(index).Take(take).ToArray();
            var content = string.Join(" ", chunkWords).Trim();

            chunks.Add(new TranscriptChunk
            {
                TranscriptId = transcriptId,
                ChunkIndex = chunkIndex++,
                Content = content,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            index += wordsPerChunk - overlapWords;
            if (index < 0) index = 0;
        }

        return chunks;
    }

    public async Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        try
        {
            using var client = new HttpClient();
            var payload = new { text = text.Length > 8000 ? text[..8000] : text };

            var response = await client.PostAsJsonAsync(env.EmbeddingUrl, payload, ct);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(ct);

            if (result?.Embedding == null || result.Embedding.Count == 0)
            {
                logger.LogWarning("Received empty or null embedding for text");
                return null;
            }

            var embeddingArray = result.Embedding.ToArray();
            return new Vector(embeddingArray);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get embedding from {Url}", env.EmbeddingUrl);
            return null;
        }
    }

    public async Task<string> SendChatRequestAsync(string systemPrompt, string userPrompt,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userPrompt)) return string.Empty;

        return await ExecuteChatCompletionAsync(systemPrompt, userPrompt, requestJson: false, ct);
    }

    #region OpenAI Payload Models

    private sealed class ChatCompletionRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = "default";

        [JsonPropertyName("messages")]
        public List<ChatMessage> Messages { get; set; } = [];

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.3;

        [JsonPropertyName("response_format")]
        public ChatResponseFormat? ResponseFormat { get; set; }
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    private sealed class ChatResponseFormat
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "text";
    }

    private sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<ChatChoice>? Choices { get; set; }
    }

    private sealed class ChatChoice
    {
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; set; }
    }

    private sealed class BulletPointJsonWrapper
    {
        [JsonPropertyName("bulletpoints")]
        public List<BulletPointJsonItem>? Bulletpoints { get; set; }
    }

    private sealed class BulletPointJsonItem
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("details")]
        public string? Details { get; set; }
    }

    #endregion


    private sealed class EmbeddingResponse
    {
        public List<float> Embedding { get; set; } = [];
    }

    [GeneratedRegex(@"^```[a-zA-Z]*\n|```$", RegexOptions.Multiline)]
    private static partial Regex MarkdownCodeFenceRegex();

    [GeneratedRegex(@"[♪ÿ\ufffd\x00-\x1f\x7f-\x9f\ufeff]")]
    private static partial Regex InvalidCharacterRegex();

    [GeneratedRegex(@"[ \t]+")]
    private static partial Regex MultipleWhitespaceRegex();

    [GeneratedRegex(@"\n\s*\n+")]
    private static partial Regex MultipleBlankLinesRegex();
}
