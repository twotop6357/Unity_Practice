using System;
using UnityEngine;

/// <summary>
/// 체험자가 만든 선택 색상 데이터 (selectedColor).
/// </summary>
[Serializable]
public class SelectedColorData
{
    [Range(0f, 1f)] public float r = 0.45f;
    [Range(0f, 1f)] public float g = 0.65f;
    [Range(0f, 1f)] public float b = 0.9f;
    public string hex = "#73A6E6";

    public Color ToColor()
    {
        return new Color(r, g, b, 1f);
    }

    public void SetColor(Color color)
    {
        r = color.r;
        g = color.g;
        b = color.b;
        hex = "#" + ColorUtility.ToHtmlStringRGB(color);
    }

    /// <summary>기본 색(연한 도시 블루)으로 초기화.</summary>
    public void Reset()
    {
        SetColor(new Color(0.45f, 0.65f, 0.9f));
    }
}

/// <summary>
/// 감정 테스트 4문항의 답변 데이터 (answers).
/// 문자열은 표시용, 인덱스(0~3)는 점수 계산용.
/// </summary>
[Serializable]
public class AnswersData
{
    public string time;
    public string emotion;
    public string sound;
    public string light;

    public int timeIndex = -1;
    public int emotionIndex = -1;
    public int soundIndex = -1;
    public int lightIndex = -1;

    /// <summary>질문 인덱스(0~3)에 해당하는 답변을 저장한다.</summary>
    public void SetAnswer(int questionIndex, int choiceIndex, string choiceText)
    {
        switch (questionIndex)
        {
            case 0: time = choiceText; timeIndex = choiceIndex; break;
            case 1: emotion = choiceText; emotionIndex = choiceIndex; break;
            case 2: sound = choiceText; soundIndex = choiceIndex; break;
            case 3: light = choiceText; lightIndex = choiceIndex; break;
        }
    }

    public void Reset()
    {
        time = emotion = sound = light = string.Empty;
        timeIndex = emotionIndex = soundIndex = lightIndex = -1;
    }
}

/// <summary>
/// AI(Mock) 분석 결과 데이터 (result).
/// 필드 순서는 JSON 미리보기 출력 순서와 동일하다.
/// </summary>
[Serializable]
[Obsolete("Use CityMemoryResult.")]
public class EmotionResultData : CityMemoryResult
{
}
