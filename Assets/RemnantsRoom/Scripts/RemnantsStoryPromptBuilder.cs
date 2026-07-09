using System.Text;

/// <summary>
/// Convai 캐릭터(사물 기록관)에게 전달할 텍스트 프롬프트를 만든다.
/// 사용자의 선택 데이터 + 점수 + 원하는 JSON 스키마를 하나의 문자열로 구성한다.
/// </summary>
public static class RemnantsStoryPromptBuilder
{
    public static string BuildPrompt(RemnantsExperimentData data)
    {
        RemnantsScores scores = data.scores ?? RemnantsScoreCalculator.Calculate(data);

        var sb = new StringBuilder(2048);

        sb.AppendLine("당신은 전시형 키오스크 프로그램 「남겨진 것들의 방」의 사물 기록관입니다.");
        sb.AppendLine();
        sb.AppendLine("이 프로그램은 실제 심리 진단이나 사실 판정이 아닙니다.");
        sb.AppendLine("사용자가 선택한 물건과 부여한 특징을 바탕으로, 물건에 깃든 가상의 기억 이야기를 갈무리하는 전시형 인터랙션입니다.");
        sb.AppendLine();
        sb.AppendLine("아래 선택 데이터를 바탕으로 상세하고 여운 있는 기록 보고서를 생성하세요.");
        sb.AppendLine();
        sb.AppendLine("[선택 데이터]");
        sb.AppendLine("물건: " + data.selectedObjectName);
        sb.AppendLine("표면 흔적: " + AnswerText(data.surfaceTrace));
        sb.AppendLine("사용 방식: " + AnswerText(data.usagePattern));
        sb.AppendLine("머문 장소: " + AnswerText(data.stayedPlace));
        sb.AppendLine("남은 감정: " + AnswerText(data.emotionalTone));
        sb.AppendLine("물건의 의미: " + AnswerText(data.objectMeaning));
        sb.AppendLine();
        sb.AppendLine("[점수]");
        sb.AppendLine("usage: " + scores.usage);
        sb.AppendLine("preservation: " + scores.preservation);
        sb.AppendLine("travel: " + scores.travel);
        sb.AppendLine("emotional: " + scores.emotional);
        sb.AppendLine("message: " + scores.message);
        sb.AppendLine("secret: " + scores.secret);
        sb.AppendLine();
        sb.AppendLine("[작성 규칙]");
        sb.AppendLine("- 한국어로 작성하세요.");
        sb.AppendLine("- 사용자의 심리를 분석하지 마세요.");
        sb.AppendLine("- 물건의 실제 과거를 단정하지 마세요.");
        sb.AppendLine("- \"이번 기록에서는\", \"선택된 단서들은\", \"마치\" 같은 표현으로 해석의 여지를 남기세요.");
        sb.AppendLine("- 차분하고 문학적이며 전시 해설문 같은 말투를 사용하세요.");
        sb.AppendLine("- 너무 공포스럽거나 과장된 게임 NPC 말투는 피하세요.");
        sb.AppendLine("- 결과는 상세하지만 키오스크에서 읽을 수 있는 분량으로 작성하세요.");
        sb.AppendLine("- reportBody는 3~5문단 정도로 작성하세요.");
        sb.AppendLine("- emotionalLevel, archiveLevel, interpretationLevel은 0~100 사이 정수로 작성하세요.");
        sb.AppendLine("- storyType은 [점수]에서 가장 높은 축과 어울리는 유형을 고르세요.");
        sb.AppendLine();
        sb.AppendLine("[출력 형식]");
        sb.AppendLine("반드시 아래 JSON 형식만 출력하세요.");
        sb.AppendLine("마크다운 코드블록은 사용하지 마세요.");
        sb.AppendLine("JSON 앞뒤에 설명 문장을 붙이지 마세요.");
        sb.AppendLine();
        sb.AppendLine("{");
        sb.AppendLine("  \"source\": \"convai_remnants_story_generator\",");
        sb.AppendLine("  \"storyType\": \"DailyTrace | StoredMemory | TravelingMemory | UnsentMessage | SecretArchive | EmotionalEcho\",");
        sb.AppendLine("  \"storyTypeKo\": \"일상 잔향형 | 보관된 기억형 | 이동의 기억형 | 전하지 못한 마음형 | 비밀 보관형 | 감정 잔향형\",");
        sb.AppendLine("  \"emotionalLevel\": 0,");
        sb.AppendLine("  \"archiveLevel\": 0,");
        sb.AppendLine("  \"interpretationLevel\": 0,");
        sb.AppendLine("  \"reportTitle\": \"\",");
        sb.AppendLine("  \"shortSentence\": \"\",");
        sb.AppendLine("  \"reportBody\": \"\",");
        sb.AppendLine("  \"finalSentence\": \"\",");
        sb.AppendLine("  \"visualKeyword\": \"\"");
        sb.AppendLine("}");

        return sb.ToString();
    }

    private static string AnswerText(FeatureAnswer answer)
    {
        return answer != null && !string.IsNullOrEmpty(answer.answerText) ? answer.answerText : "(선택 없음)";
    }
}
