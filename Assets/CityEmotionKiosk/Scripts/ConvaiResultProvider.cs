using System;
using System.Collections;
using System.Text;
using Convai.Domain.DomainEvents.Runtime;
using Convai.Domain.DomainEvents.Transcript;
using Convai.Runtime;
using Convai.Runtime.Components;
using UnityEngine;

public sealed class ConvaiResultProvider : MonoBehaviour, IAIResultProvider
{
    [Header("기존 씬의 Convai 컴포넌트")]
    [SerializeField] private ConvaiManager convaiManager;
    [SerializeField] private ConvaiCharacter convaiCharacter;
    [SerializeField] private ConvaiPlayer convaiPlayer;

    [Header("Fallback")]
    [SerializeField] private MockAIResultGenerator mockFallback;

    [Header("응답")]
    [SerializeField, Min(5f)] private float responseTimeoutSeconds = 45f;

    public IEnumerator GenerateResult(
        SelectedColorData selectedColor,
        AnswersData answers,
        Action<CityMemoryResult> onSuccess,
        Action<string> onError)
    {
        ResolveReferences();
        string configurationError = GetConfigurationError();
        if (!string.IsNullOrEmpty(configurationError))
        {
            CompleteWithFallback(configurationError, selectedColor, answers, onSuccess, onError);
            yield break;
        }

        bool connectionFailed = false;
        string connectionError = null;
        if (!convaiCharacter.IsInConversation)
        {
            yield return convaiCharacter.StartConversationAsync().ToCoroutine(
                _ => { },
                error =>
                {
                    connectionFailed = true;
                    connectionError = error.Message;
                });
        }

        if (connectionFailed || !convaiCharacter.IsInConversation)
        {
            CompleteWithFallback(
                $"Convai character connection failed: {connectionError ?? "character is not ready"}",
                selectedColor, answers, onSuccess, onError);
            yield break;
        }

        ResolveReferences();
        if (convaiPlayer == null)
        {
            CompleteWithFallback("Convai Player is not available after connection.",
                selectedColor, answers, onSuccess, onError);
            yield break;
        }

        // Convai maps bot-llm-text to interim transcripts and bot-transcription
        // to final transcripts. The former preserves the raw LLM JSON while the
        // latter is intended for subtitles/TTS and can omit JSON keys.
        var llmResponseBuilder = new StringBuilder(1024);
        var subtitleResponseBuilder = new StringBuilder(1024);
        string responseError = null;
        bool responseFinished = false;
        float lastTranscriptTime = -1f;

        void HandleTranscript(CharacterTranscriptReceived transcript)
        {
            if (!string.Equals(transcript.CharacterId, convaiCharacter.CharacterId, StringComparison.Ordinal))
                return;

            if (!string.IsNullOrEmpty(transcript.Text))
            {
                StringBuilder target = transcript.IsInterim
                    ? llmResponseBuilder
                    : subtitleResponseBuilder;
                AppendTranscriptChunk(target, transcript.Text);
                lastTranscriptTime = Time.realtimeSinceStartup;
            }
        }

        void HandleTurnCompleted(CharacterTurnCompleted turn)
        {
            if (!string.Equals(turn.CharacterId, convaiCharacter.CharacterId, StringComparison.Ordinal))
                return;

            responseFinished = true;
        }

        try
        {
            convaiManager.Events.OnCharacterTranscriptReceived += HandleTranscript;
            convaiManager.Events.OnCharacterTurnCompleted += HandleTurnCompleted;
            convaiPlayer.SendTextMessage(new CityMemoryConvaiRequest(selectedColor, answers).BuildPrompt());

            float elapsed = 0f;
            while (!responseFinished && elapsed < responseTimeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;

                // Some SDK/backend combinations can omit the turn-completed signal.
                // A complete JSON object that has been quiet for two seconds is safe to parse.
                if (lastTranscriptTime >= 0f &&
                    Time.realtimeSinceStartup - lastTranscriptTime >= 2f &&
                    (ContainsCompleteJsonObject(llmResponseBuilder) ||
                     ContainsCompleteJsonObject(subtitleResponseBuilder)))
                {
                    responseFinished = true;
                }

                yield return null;
            }

            if (!responseFinished)
                responseError = $"Convai response timed out after {responseTimeoutSeconds:0.#} seconds.";
        }
        finally
        {
            if (convaiManager != null && convaiManager.IsInitialized)
            {
                convaiManager.Events.OnCharacterTranscriptReceived -= HandleTranscript;
                convaiManager.Events.OnCharacterTurnCompleted -= HandleTurnCompleted;
            }
        }

        if (!string.IsNullOrEmpty(responseError))
        {
            CompleteWithFallback(responseError, selectedColor, answers, onSuccess, onError);
            yield break;
        }

        string llmResponse = llmResponseBuilder.ToString();
        string subtitleResponse = subtitleResponseBuilder.ToString();
        CityMemoryResult result = null;
        string parseError = null;

        bool parsed = TryParseResponse(llmResponse, out result, out parseError);
        if (!parsed && !string.IsNullOrWhiteSpace(subtitleResponse))
            parsed = TryParseResponse(subtitleResponse, out result, out parseError);

        if (!parsed)
        {
            string diagnostic =
                $"{parseError} LLM stream length={llmResponse.Length}, subtitle stream length={subtitleResponse.Length}.";
            Debug.Log(
                $"[ConvaiResultProvider] Unparseable Convai streams. " +
                $"LLM={ToDiagnosticText(llmResponse)} Subtitle={ToDiagnosticText(subtitleResponse)}");
            CompleteWithFallback(diagnostic, selectedColor, answers, onSuccess, onError);
            yield break;
        }

        result.source = "convai";
        onSuccess?.Invoke(result);
    }

    private void ResolveReferences()
    {
        if (convaiManager == null)
            convaiManager = ConvaiManager.ActiveManager;

        if (convaiManager == null)
            return;

        if (convaiCharacter == null)
        {
            convaiCharacter = convaiManager.ActiveConversationCharacter;
            if (convaiCharacter == null && convaiManager.Characters.Count > 0)
                convaiCharacter = convaiManager.Characters[0];
        }

        if (convaiPlayer == null)
            convaiPlayer = convaiManager.Player;
    }

    private string GetConfigurationError()
    {
        if (ConvaiSettings.Instance == null || !ConvaiSettings.Instance.HasApiKey)
            return "Convai API Key is not configured.";
        if (convaiManager == null)
            return "Convai Manager was not found.";
        if (!convaiManager.IsInitialized)
            return "Convai Manager is not initialized.";
        if (convaiCharacter == null)
            return "Convai Character was not found.";
        if (string.IsNullOrWhiteSpace(convaiCharacter.CharacterId))
            return "Convai Character ID is not configured.";
        return null;
    }

    private void CompleteWithFallback(
        string reason,
        SelectedColorData selectedColor,
        AnswersData answers,
        Action<CityMemoryResult> onSuccess,
        Action<string> onError)
    {
        Debug.LogWarning($"[ConvaiResultProvider] {reason} Using Mock fallback.");
        onError?.Invoke(reason);

        if (mockFallback == null)
        {
            Debug.LogError("[ConvaiResultProvider] Mock fallback is not assigned.");
            return;
        }

        CityMemoryResult fallback = mockFallback.GenerateResult(selectedColor, answers);
        fallback.source = "mock-fallback";
        onSuccess?.Invoke(fallback);
    }

    public static bool TryParseResponse(string response, out CityMemoryResult result, out string error)
    {
        result = null;
        error = null;

        if (string.IsNullOrWhiteSpace(response))
        {
            error = "Convai returned an empty response.";
            return false;
        }

        int firstBrace = response.IndexOf('{');
        int lastBrace = response.LastIndexOf('}');
        if (firstBrace < 0 || lastBrace <= firstBrace)
        {
            error = "Convai response did not contain a JSON object.";
            return false;
        }

        string json = response.Substring(firstBrace, lastBrace - firstBrace + 1);
        string[] requiredProperties =
        {
            "\"emotionType\"", "\"resultTitle\"", "\"shortSentence\"",
            "\"cardBody\"", "\"waveKeyword\"", "\"recommendedWaveSpeed\"",
            "\"recommendedWaveIntensity\""
        };

        foreach (string property in requiredProperties)
        {
            if (json.IndexOf(property, StringComparison.Ordinal) < 0)
            {
                error = $"Convai response is missing required field {property}.";
                return false;
            }
        }

        try
        {
            result = JsonUtility.FromJson<CityMemoryResult>(json);
        }
        catch (Exception exception)
        {
            error = $"Convai JSON parsing failed: {exception.Message}";
            return false;
        }

        if (result == null ||
            string.IsNullOrWhiteSpace(result.emotionType) ||
            string.IsNullOrWhiteSpace(result.resultTitle) ||
            string.IsNullOrWhiteSpace(result.shortSentence) ||
            string.IsNullOrWhiteSpace(result.cardBody) ||
            string.IsNullOrWhiteSpace(result.waveKeyword))
        {
            error = "Convai response contains an empty required field.";
            result = null;
            return false;
        }

        if (!IsValidEmotion(result.emotionType))
        {
            error = "Convai response contains an invalid emotion type.";
            result = null;
            return false;
        }

        if (string.IsNullOrWhiteSpace(result.emotionTypeKo))
            result.emotionTypeKo = GetKoreanEmotion(result.emotionType);
        else if (!IsMatchingKoreanEmotion(result.emotionType, result.emotionTypeKo))
        {
            error = "Convai response contains a Korean emotion type that does not match emotionType.";
            result = null;
            return false;
        }

        result.waveKeyword = NormalizeWaveKeyword(result.waveKeyword);
        if (!IsValidWaveKeyword(result.waveKeyword))
        {
            error = "Convai response contains an invalid wave keyword.";
            result = null;
            return false;
        }

        result.recommendedWaveSpeed = Mathf.Clamp(result.recommendedWaveSpeed, 0.3f, 1.5f);
        result.recommendedWaveIntensity = Mathf.Clamp(result.recommendedWaveIntensity, 0.2f, 1f);
        result.rawJson = json;
        return true;
    }

    private static void AppendTranscriptChunk(StringBuilder builder, string chunk)
    {
        if (builder.Length == 0)
        {
            builder.Append(chunk);
            return;
        }

        int maxOverlap = Mathf.Min(builder.Length, chunk.Length);
        int overlap = 0;
        for (int length = maxOverlap; length > 0; length--)
        {
            bool matches = true;
            int builderStart = builder.Length - length;
            for (int i = 0; i < length; i++)
            {
                if (builder[builderStart + i] == chunk[i]) continue;
                matches = false;
                break;
            }

            if (!matches) continue;
            overlap = length;
            break;
        }

        builder.Append(chunk, overlap, chunk.Length - overlap);
    }

    private static bool ContainsCompleteJsonObject(StringBuilder builder)
    {
        if (builder.Length < 2) return false;
        int firstBrace = -1;
        int lastBrace = -1;
        for (int i = 0; i < builder.Length; i++)
        {
            if (firstBrace < 0 && builder[i] == '{') firstBrace = i;
            if (builder[i] == '}') lastBrace = i;
        }
        return firstBrace >= 0 && lastBrace > firstBrace;
    }

    private static string ToDiagnosticText(string value)
    {
        if (string.IsNullOrEmpty(value)) return "<empty>";
        const int maxLength = 600;
        string escaped = value
            .Replace("\\", "\\\\")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t");
        return escaped.Length <= maxLength
            ? $"\"{escaped}\""
            : $"\"{escaped.Substring(0, maxLength)}...\"";
    }

    private static bool IsValidEmotion(string value) =>
        value == MockAIResultGenerator.TypeCalm ||
        value == MockAIResultGenerator.TypeVital ||
        value == MockAIResultGenerator.TypeLonely ||
        value == MockAIResultGenerator.TypeDreamy;

    private static bool IsMatchingKoreanEmotion(string type, string korean)
    {
        switch (type)
        {
            case MockAIResultGenerator.TypeCalm: return korean == "고요한 도시";
            case MockAIResultGenerator.TypeVital: return korean == "활기찬 도시";
            case MockAIResultGenerator.TypeLonely: return korean == "외로운 도시";
            case MockAIResultGenerator.TypeDreamy: return korean == "몽환적인 도시";
            default: return false;
        }
    }

    private static string GetKoreanEmotion(string type)
    {
        switch (type)
        {
            case MockAIResultGenerator.TypeCalm: return "고요한 도시";
            case MockAIResultGenerator.TypeVital: return "활기찬 도시";
            case MockAIResultGenerator.TypeLonely: return "외로운 도시";
            case MockAIResultGenerator.TypeDreamy: return "몽환적인 도시";
            default: return string.Empty;
        }
    }

    private static string NormalizeWaveKeyword(string value)
    {
        switch (value)
        {
            case "fast_pulse": return "bright_wave";
            case "scattered_light": return "distant_flicker";
            case "floating_wave": return "dreamy_orbit";
            default: return value;
        }
    }

    private static bool IsValidWaveKeyword(string value) =>
        value == "slow_pulse" ||
        value == "bright_wave" ||
        value == "distant_flicker" ||
        value == "dreamy_orbit";
}
