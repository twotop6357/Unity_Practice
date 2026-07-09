/// <summary>
/// 선택지 점수를 축별로 합산하고, 최고 점수 축에 따라 결과 타입을 판정하는 정적 유틸리티.
/// </summary>
public static class RemnantsScoreCalculator
{
    /// <summary>동점일 때 우선순위. (앞에 있을수록 우선)</summary>
    private static readonly string[] TieBreakOrder =
    {
        "SecretArchive",
        "UnsentMessage",
        "EmotionalEcho",
        "TravelingMemory",
        "StoredMemory",
        "DailyTrace",
    };

    /// <summary>다섯 답변의 점수를 축별로 합산한다.</summary>
    public static RemnantsScores Calculate(RemnantsExperimentData data)
    {
        var scores = new RemnantsScores();
        foreach (FeatureAnswer answer in data.GetAllAnswers())
        {
            if (answer == null) continue;

            scores.usage += answer.usageScore;
            scores.preservation += answer.preservationScore;
            scores.travel += answer.travelScore;
            scores.emotional += answer.emotionalScore;
            scores.message += answer.messageScore;
            scores.secret += answer.secretScore;
        }
        return scores;
    }

    /// <summary>최고 점수 축의 결과 타입을 돌려준다. 동점이면 TieBreakOrder 우선순위를 따른다.</summary>
    public static string DetermineStoryType(RemnantsScores scores)
    {
        string bestType = TieBreakOrder[0];
        int bestValue = int.MinValue;

        foreach (string type in TieBreakOrder)
        {
            int value = GetScoreFor(scores, type);
            if (value > bestValue) // 같으면 앞선(우선순위 높은) 타입 유지
            {
                bestValue = value;
                bestType = type;
            }
        }
        return bestType;
    }

    /// <summary>결과 타입의 한국어 표기.</summary>
    public static string ToKoreanName(string storyType)
    {
        switch (storyType)
        {
            case "DailyTrace": return "일상 잔향형";
            case "StoredMemory": return "보관된 기억형";
            case "TravelingMemory": return "이동의 기억형";
            case "UnsentMessage": return "전하지 못한 마음형";
            case "SecretArchive": return "비밀 보관형";
            case "EmotionalEcho": return "감정 잔향형";
            default: return storyType;
        }
    }

    private static int GetScoreFor(RemnantsScores scores, string storyType)
    {
        switch (storyType)
        {
            case "DailyTrace": return scores.usage;
            case "StoredMemory": return scores.preservation;
            case "TravelingMemory": return scores.travel;
            case "UnsentMessage": return scores.message;
            case "SecretArchive": return scores.secret;
            case "EmotionalEcho": return scores.emotional;
            default: return 0;
        }
    }
}
