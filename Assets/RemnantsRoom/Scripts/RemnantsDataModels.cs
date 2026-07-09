using System;
using UnityEngine;

/// <summary>
/// 「남겨진 것들의 방」 프로토타입에서 사용하는 데이터 클래스 모음.
/// 씬 로직과 분리된 순수 데이터 정의만 담는다.
/// </summary>
[Serializable]
public class RemnantObjectData
{
    public string objectId;
    public string objectName;
    public Sprite objectIcon;
}

/// <summary>질문 하나에 대한 사용자의 답변(선택지)과 그 선택지가 가진 점수/키워드.</summary>
[Serializable]
public class FeatureAnswer
{
    public string questionId;
    public string answerText;
    public string keyword;

    public int usageScore;
    public int preservationScore;
    public int travelScore;
    public int emotionalScore;
    public int messageScore;
    public int secretScore;
}

/// <summary>다섯 답변의 점수를 축별로 합산한 값.</summary>
[Serializable]
public class RemnantsScores
{
    public int usage;
    public int preservation;
    public int travel;
    public int emotional;
    public int message;
    public int secret;
}

/// <summary>
/// Mock 또는 Convai가 생성하는 최종 결과.
/// JsonUtility로 직렬화해 ResultReportPanel의 JSON 미리보기에 그대로 사용한다.
/// </summary>
[Serializable]
public class RemnantsResult
{
    public string source;
    public string storyType;
    public string storyTypeKo;
    public int emotionalLevel;
    public int archiveLevel;
    public int interpretationLevel;
    public string reportTitle;
    public string shortSentence;
    public string reportBody;
    public string finalSentence;
    public string visualKeyword;
}

/// <summary>한 번의 체험 세션 동안 쌓이는 모든 선택/결과 데이터.</summary>
[Serializable]
public class RemnantsExperimentData
{
    public string selectedObjectId;
    public string selectedObjectName;

    public FeatureAnswer surfaceTrace;
    public FeatureAnswer usagePattern;
    public FeatureAnswer stayedPlace;
    public FeatureAnswer emotionalTone;
    public FeatureAnswer objectMeaning;

    public RemnantsScores scores;
    public RemnantsResult result;

    /// <summary>질문 순서(0~4)에 맞춰 답변을 저장한다.</summary>
    public void SetAnswer(int questionIndex, FeatureAnswer answer)
    {
        switch (questionIndex)
        {
            case 0: surfaceTrace = answer; break;
            case 1: usagePattern = answer; break;
            case 2: stayedPlace = answer; break;
            case 3: emotionalTone = answer; break;
            case 4: objectMeaning = answer; break;
        }
    }

    /// <summary>질문 순서대로 정렬된 답변 배열. (아직 답하지 않은 항목은 null)</summary>
    public FeatureAnswer[] GetAllAnswers()
    {
        return new[] { surfaceTrace, usagePattern, stayedPlace, emotionalTone, objectMeaning };
    }
}
