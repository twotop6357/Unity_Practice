using System;
using UnityEngine;

/// <summary>
/// 외부 API 호출 없이 내부 규칙으로 감정 결과를 생성하는 Mock AI 생성기.
///
/// [API 교체 가이드]
/// 나중에 GPT / Convai API로 교체할 때는 GenerateResultAsync 내부만
/// 실제 비동기 호출(UnityWebRequest 등)로 바꾸고, 응답 JSON을
/// EmotionResultData로 매핑한 뒤 onComplete를 호출하면 된다.
/// 호출부(KioskFlowManager)는 수정할 필요가 없다.
/// </summary>
public class MockAIResultGenerator : MonoBehaviour
{
    public const string TypeCalm = "Calm";
    public const string TypeVital = "Vital";
    public const string TypeLonely = "Lonely";
    public const string TypeDreamy = "Dreamy";

    /// <summary>
    /// 비동기 스타일 진입점. Mock에서는 즉시 계산해 콜백을 호출한다.
    /// </summary>
    public void GenerateResultAsync(SelectedColorData color, AnswersData answers, Action<CityMemoryResult> onComplete)
    {
        CityMemoryResult result = GenerateResult(color, answers);
        onComplete?.Invoke(result);
    }

    /// <summary>answers 기반 점수 계산 후 결과 데이터를 생성한다.</summary>
    public CityMemoryResult GenerateResult(SelectedColorData color, AnswersData answers)
    {
        string type = CalculateEmotionType(answers);
        string colorWord = GetColorWord(color.ToColor());
        return BuildResult(type, colorWord);
    }

    /// <summary>emotionType의 한국어 표시명.</summary>
    public static string GetKoreanTypeName(string emotionType)
    {
        switch (emotionType)
        {
            case TypeCalm: return "고요한 도시";
            case TypeVital: return "활기찬 도시";
            case TypeLonely: return "외로운 도시";
            case TypeDreamy: return "몽환적인 도시";
            default: return emotionType;
        }
    }

    // ---- 내부 규칙 ----

    /// <summary>
    /// 답변별 가중치를 합산해 가장 높은 감정 타입을 고른다.
    /// 동점일 경우 Calm → Dreamy → Vital → Lonely 우선순위.
    /// </summary>
    private string CalculateEmotionType(AnswersData a)
    {
        int calm = 0, vital = 0, lonely = 0, dreamy = 0;

        // Q1. 시간대: 새벽 / 낮 / 저녁 / 밤
        switch (a.timeIndex)
        {
            case 0: calm++; break;
            case 1: vital++; break;
            case 2: dreamy++; break;
            case 3: lonely++; break;
        }

        // Q2. 감정: 고요함 / 설렘 / 외로움 / 활기
        switch (a.emotionIndex)
        {
            case 0: calm++; break;
            case 1: dreamy++; break;
            case 2: lonely++; break;
            case 3: vital++; break;
        }

        // Q3. 소리: 지하철 / 대화 / 빗소리 / 자동차 불빛과 바람
        switch (a.soundIndex)
        {
            case 0: lonely++; break;
            case 1: vital++; break;
            case 2: calm++; lonely++; break;
            case 3: vital++; dreamy++; break;
        }

        // Q4. 빛: 차분히 / 빠르게 / 멀리서 깜빡 / 강하게
        switch (a.lightIndex)
        {
            case 0: calm++; break;
            case 1: vital++; break;
            case 2: lonely++; dreamy++; break;
            case 3: vital++; break;
        }

        int best = calm;
        string type = TypeCalm;
        if (dreamy > best) { best = dreamy; type = TypeDreamy; }
        if (vital > best) { best = vital; type = TypeVital; }
        if (lonely > best) { best = lonely; type = TypeLonely; }
        return type;
    }

    /// <summary>선택 색상을 결과 문장에 녹이기 위한 한국어 색 표현.</summary>
    private string GetColorWord(Color c)
    {
        float h, s, v;
        Color.RGBToHSV(c, out h, out s, out v);

        if (v < 0.18f) return "칠흑빛";
        if (s < 0.14f) return v > 0.75f ? "은빛" : "잿빛";

        float deg = h * 360f;
        if (deg < 20f || deg >= 335f) return "붉은";
        if (deg < 45f) return "주황빛";
        if (deg < 70f) return "금빛";
        if (deg < 160f) return "초록빛";
        if (deg < 200f) return "청록빛";
        if (deg < 250f) return "푸른";
        if (deg < 300f) return "보랏빛";
        return "분홍빛";
    }

    /// <summary>타입별 결과 텍스트와 파형 파라미터를 조립한다.</summary>
    private CityMemoryResult BuildResult(string type, string colorWord)
    {
        CityMemoryResult result = new CityMemoryResult();
        result.source = "mock";
        result.emotionType = type;
        result.emotionTypeKo = GetKoreanTypeName(type);

        switch (type)
        {
            case TypeVital:
                result.resultTitle = $"활기로 반짝이는 {colorWord} 도시";
                result.shortSentence = "당신의 도시는 사람들의 발걸음을 따라 빠르게 반짝입니다.";
                result.cardBody = $"당신이 선택한 {colorWord} 빛은 출근길의 소란과 웃음 사이를 빠르게 스쳐 갑니다. 움직이는 사람들, 흐르는 차창의 빛. 도시는 지금 이 순간에도 힘차게 숨 쉬고 있습니다.";
                result.waveKeyword = "bright_wave";
                result.recommendedWaveSpeed = 1.25f;
                result.recommendedWaveIntensity = 0.85f;
                break;

            case TypeLonely:
                result.resultTitle = $"멀리서 깜빡이는 {colorWord} 도시";
                result.shortSentence = "당신의 도시는 빈 거리 끝에서 홀로 깜빡입니다.";
                result.cardBody = $"당신이 선택한 {colorWord} 빛은 인적이 드문 밤거리의 가로등처럼 드문드문 떠 있습니다. 거리감 속에서도 꺼지지 않는 작은 빛이, 당신의 하루를 조용히 지켜봅니다.";
                result.waveKeyword = "distant_flicker";
                result.recommendedWaveSpeed = 0.45f;
                result.recommendedWaveIntensity = 0.35f;
                break;

            case TypeDreamy:
                result.resultTitle = $"꿈결처럼 부유하는 {colorWord} 도시";
                result.shortSentence = "당신의 도시는 저녁 공기 속을 부유하듯 흐릅니다.";
                result.cardBody = $"당신이 선택한 {colorWord} 빛은 네온과 노을이 섞인 하늘 아래를 천천히 떠다닙니다. 경계가 흐려진 저녁의 도시에서, 기억은 빛과 함께 부드럽게 회전합니다.";
                result.waveKeyword = "dreamy_orbit";
                result.recommendedWaveSpeed = 0.9f;
                result.recommendedWaveIntensity = 0.65f;
                break;

            default: // Calm
                result.resultTitle = $"고요히 스며드는 {colorWord} 도시";
                result.shortSentence = "당신의 도시는 조용한 숨결처럼 천천히 빛납니다.";
                result.cardBody = $"당신이 선택한 {colorWord} 빛은 소음이 가라앉은 거리 위로 잔잔하게 번집니다. 느린 리듬으로 깜빡이는 창문들 사이에서, 도시는 오늘 하루를 낮은 목소리로 기록합니다.";
                result.waveKeyword = "slow_pulse";
                result.recommendedWaveSpeed = 0.7f;
                result.recommendedWaveIntensity = 0.4f;
                break;
        }
        return result;
    }
}
