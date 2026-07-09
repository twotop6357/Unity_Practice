using System;
using UnityEngine;

/// <summary>
/// Convai 응답 텍스트에서 JSON을 추출해 RemnantsResult로 파싱한다.
/// 코드블록(```), 앞뒤 설명 문장이 섞여 있어도 { ... } 범위를 찾아 시도하고,
/// 실패하면 원문을 reportBody로 담은 안전한 fallback 결과를 만든다.
/// </summary>
public static class RemnantsStoryResponseParser
{
    private static readonly string[] ValidStoryTypes =
    {
        "DailyTrace", "StoredMemory", "TravelingMemory",
        "UnsentMessage", "SecretArchive", "EmotionalEcho",
    };

    /// <summary>응답에서 RemnantsResult 파싱을 시도한다. 실패하면 false.</summary>
public static bool TryParse(string rawResponse, out RemnantsResult result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(rawResponse)) return false;

        string cleaned = StripCodeFences(rawResponse);
        int firstBrace = cleaned.IndexOf('{');
        int lastBrace = cleaned.LastIndexOf('}');
        if (firstBrace < 0 || lastBrace <= firstBrace) return false;

        string json = cleaned.Substring(firstBrace, lastBrace - firstBrace + 1);
        RemnantsResult parsed;
        try
        {
            parsed = JsonUtility.FromJson<RemnantsResult>(json);
        }
        catch (Exception)
        {
            return false;
        }

        // Streaming data is incomplete until every display field has arrived.
        if (parsed == null ||
            string.IsNullOrWhiteSpace(parsed.storyType) ||
            string.IsNullOrWhiteSpace(parsed.storyTypeKo) ||
            string.IsNullOrWhiteSpace(parsed.reportTitle) ||
            string.IsNullOrWhiteSpace(parsed.shortSentence) ||
            string.IsNullOrWhiteSpace(parsed.reportBody) ||
            string.IsNullOrWhiteSpace(parsed.finalSentence) ||
            string.IsNullOrWhiteSpace(parsed.visualKeyword) ||
            Array.IndexOf(ValidStoryTypes, parsed.storyType) < 0)
        {
            return false;
        }

        Normalize(parsed);
        result = parsed;
        return true;
    }

    /// <summary>파싱 불가능한 응답을 위한 안전한 fallback 결과. 원문을 본문으로 보여준다.</summary>
    public static RemnantsResult CreateFallback(string rawResponse)
    {
        return new RemnantsResult
        {
            source = "convai_parse_failed_fallback",
            storyType = "EmotionalEcho",
            storyTypeKo = "감정 잔향형",
            emotionalLevel = 50,
            archiveLevel = 50,
            interpretationLevel = 50,
            reportTitle = "선택된 단서들이 하나의 조용한 기록으로 갈무리되었습니다.",
            shortSentence = "응답 형식은 완전하지 않았지만, 선택된 단서들을 바탕으로 기록을 구성했습니다.",
            reportBody = string.IsNullOrWhiteSpace(rawResponse) ? "(빈 응답)" : rawResponse.Trim(),
            finalSentence = "이 결과는 선택된 단서를 바탕으로 구성된 가상의 기록입니다.",
            visualKeyword = "fallback_archive",
        };
    }

    // ---- 내부 처리 ----

    /// <summary>마크다운 코드블록 표시(``` 또는 ```json)를 제거한다.</summary>
    private static string StripCodeFences(string text)
    {
        return text
            .Replace("```json", string.Empty)
            .Replace("```JSON", string.Empty)
            .Replace("```", string.Empty);
    }

    /// <summary>필수 필드 보정: 잘못된 유형/빈 필드/범위 밖 수치를 안전한 값으로 채운다.</summary>
    private static void Normalize(RemnantsResult result)
    {
        if (string.IsNullOrWhiteSpace(result.source))
            result.source = "convai_remnants_story_generator";

        if (Array.IndexOf(ValidStoryTypes, result.storyType) < 0)
        {
            result.storyType = "EmotionalEcho";
            result.storyTypeKo = "감정 잔향형";
        }
        else if (string.IsNullOrWhiteSpace(result.storyTypeKo) ||
                 result.storyTypeKo != RemnantsScoreCalculator.ToKoreanName(result.storyType))
        {
            result.storyTypeKo = RemnantsScoreCalculator.ToKoreanName(result.storyType);
        }

        result.emotionalLevel = Mathf.Clamp(result.emotionalLevel, 0, 100);
        result.archiveLevel = Mathf.Clamp(result.archiveLevel, 0, 100);
        result.interpretationLevel = Mathf.Clamp(result.interpretationLevel, 0, 100);

        if (string.IsNullOrWhiteSpace(result.shortSentence))
            result.shortSentence = "선택된 단서들이 하나의 기억 이야기로 이어졌습니다.";

        if (string.IsNullOrWhiteSpace(result.finalSentence))
            result.finalSentence = "이 결과는 선택된 단서를 바탕으로 구성된 가상의 기록입니다.";

        if (string.IsNullOrWhiteSpace(result.visualKeyword))
            result.visualKeyword = "remnants_archive";
    }
}
