using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 로컬 규칙 기반 Mock 결과 생성기.
/// 사용자가 선택한 물건/흔적/감정/의미를 조합해 전시용 "기억 기록 카드" 문구를 만든다.
///
/// ConvaiRemnantsStoryGenerator가 실패(설정 누락/네트워크/timeout)했을 때의
/// fallback으로도 사용되므로 항상 즉시, 예외 없이 결과를 돌려줘야 한다.
/// </summary>
public class MockRemnantsStoryGenerator : MonoBehaviour, IRemnantsStoryGenerator
{
    /// <summary>비동기 인터페이스 구현. 내부는 동기 생성이라 즉시 완료된 Task를 돌려준다.</summary>
    public Task<RemnantsResult> GenerateAsync(RemnantsExperimentData data)
    {
        return Task.FromResult(Generate(data));
    }

    /// <summary>동기 생성. FlowController의 최종 안전망(fallback)에서도 직접 호출한다.</summary>
    public RemnantsResult Generate(RemnantsExperimentData data)
    {
        // 1) 점수 합산 + 결과 타입 판정
        RemnantsScores scores = RemnantsScoreCalculator.Calculate(data);
        data.scores = scores;

        string storyType = RemnantsScoreCalculator.DetermineStoryType(scores);

        // 2) 점수 기반 수치 산출 (선택이 달라지면 수치도 달라진다)
        int top, second;
        GetTopTwo(scores, out top, out second);

        var result = new RemnantsResult
        {
            source = "mock_remnants_story_generator",
            storyType = storyType,
            storyTypeKo = RemnantsScoreCalculator.ToKoreanName(storyType),
            emotionalLevel = Mathf.Clamp(28 + scores.emotional * 5 + scores.message * 2, 5, 97),
            archiveLevel = Mathf.Clamp(24 + scores.preservation * 5 + scores.secret * 3, 5, 97),
            interpretationLevel = Mathf.Clamp(35 + top * 4 + (top - second) * 3, 5, 97),
            reportTitle = BuildTitle(storyType),
            shortSentence = BuildShortSentence(storyType, data),
            reportBody = BuildBody(storyType, data),
            finalSentence = "이 결과는 선택된 단서를 바탕으로 구성된 가상의 기록입니다.",
            visualKeyword = BuildVisualKeyword(storyType),
        };

        data.result = result;
        return result;
    }

    // ---- 문구 생성 ----
    // 전시용 표현 원칙: 사용자를 진단/분석하지 않고,
    // "선택된 단서로 구성된 가상의 기록"이라는 톤을 유지한다.

    private static string BuildTitle(string storyType)
    {
        switch (storyType)
        {
            case "DailyTrace": return "이 물건은 반복된 하루의 잔향으로 갈무리되었습니다.";
            case "StoredMemory": return "이 물건은 오래 보관된 기억의 층으로 갈무리되었습니다.";
            case "TravelingMemory": return "이 물건은 이동하는 시간의 동행자로 갈무리되었습니다.";
            case "UnsentMessage": return "이 물건은 전하지 못한 마음의 조각으로 갈무리되었습니다.";
            case "SecretArchive": return "이 물건은 아무도 모르게 간직된 비밀의 보관함으로 갈무리되었습니다.";
            case "EmotionalEcho": return "이 물건은 오래 남은 감정의 잔향으로 갈무리되었습니다.";
            default: return "이 물건은 하나의 기억 이야기로 갈무리되었습니다.";
        }
    }

    private static string BuildShortSentence(string storyType, RemnantsExperimentData data)
    {
        switch (storyType)
        {
            case "DailyTrace":
                return "선택된 단서들은 이 물건이 반복되는 하루하루를 조용히 지탱해 왔음을 보여줍니다.";
            case "StoredMemory":
                return "선택된 단서들은 이 물건이 오랫동안 한 자리에서 시간을 눌러 담아 왔음을 보여줍니다.";
            case "TravelingMemory":
                return "선택된 단서들은 이 물건이 여러 장소의 공기를 함께 통과해 왔음을 보여줍니다.";
            case "UnsentMessage":
                return "선택된 단서들은 이 물건이 누군가에게 닿지 못한 문장처럼 남아 있었음을 보여줍니다.";
            case "SecretArchive":
                return "선택된 단서들은 이 물건이 아무도 모르는 자리에서 조용히 지켜져 왔음을 보여줍니다.";
            case "EmotionalEcho":
                string keyword = data.emotionalTone != null ? data.emotionalTone.keyword : "감정";
                return "선택된 단서들은 이 물건에 '" + keyword + "'의 잔향이 오래 머물러 있음을 보여줍니다.";
            default:
                return "선택된 단서들은 이 물건을 하나의 이야기로 이어 줍니다.";
        }
    }

    private static string BuildBody(string storyType, RemnantsExperimentData data)
    {
        string surface = data.surfaceTrace != null ? data.surfaceTrace.answerText : "-";
        string usage = data.usagePattern != null ? data.usagePattern.answerText : "-";
        string place = data.stayedPlace != null ? data.stayedPlace.answerText : "-";
        string emotion = data.emotionalTone != null ? data.emotionalTone.answerText : "-";
        string meaning = data.objectMeaning != null ? data.objectMeaning.answerText : "-";

        return "이번 기록에서 사용자가 선택한 단서들은 물건의 실제 과거를 단정하지 않습니다. " +
               "관찰자는 '" + data.selectedObjectName + "' 위에 몇 가지 흔적을 남겼습니다. " +
               "표면의 흔적은 '" + surface + "', 사용의 방식은 '" + usage + "', " +
               "가장 오래 머문 자리는 '" + place + "'. " +
               "남은 감정은 '" + emotion + "', 물건의 의미는 '" + meaning + "' 쪽으로 기울어 있었습니다. " +
               BuildConclusion(storyType);
    }

    private static string BuildConclusion(string storyType)
    {
        switch (storyType)
        {
            case "DailyTrace":
                return "이 단서들이 겹쳐지며, 물건은 평범한 일상을 지탱하던 잔향의 기록으로 구성되었습니다.";
            case "StoredMemory":
                return "이 단서들이 겹쳐지며, 물건은 보관과 기다림이 겹겹이 쌓인 기억의 층으로 구성되었습니다.";
            case "TravelingMemory":
                return "이 단서들이 겹쳐지며, 물건은 이동과 동행의 시간이 새겨진 하나의 여정으로 구성되었습니다.";
            case "UnsentMessage":
                return "이 단서들이 겹쳐지며, 물건은 끝내 건네지지 못한 마음을 품은 하나의 이야기로 구성되었습니다.";
            case "SecretArchive":
                return "이 단서들이 겹쳐지며, 물건은 아무도 모르게 간직된 비밀의 보관함으로 구성되었습니다.";
            case "EmotionalEcho":
                return "이 단서들이 겹쳐지며, 물건은 오래 남은 감정의 울림을 담은 그릇으로 구성되었습니다.";
            default:
                return "이 단서들이 겹쳐지며, 물건은 하나의 기억 이야기로 구성되었습니다.";
        }
    }

    private static string BuildVisualKeyword(string storyType)
    {
        switch (storyType)
        {
            case "DailyTrace": return "daily_trace_archive";
            case "StoredMemory": return "stored_memory_archive";
            case "TravelingMemory": return "traveling_memory_archive";
            case "UnsentMessage": return "unsent_message_archive";
            case "SecretArchive": return "secret_archive";
            case "EmotionalEcho": return "emotional_echo_archive";
            default: return "remnants_archive";
        }
    }

    /// <summary>여섯 축 중 최고점(top)과 차점(second)을 구한다. 수치 산출용.</summary>
    private static void GetTopTwo(RemnantsScores s, out int top, out int second)
    {
        int[] values = { s.usage, s.preservation, s.travel, s.emotional, s.message, s.secret };
        top = int.MinValue;
        second = int.MinValue;
        foreach (int v in values)
        {
            if (v > top)
            {
                second = top;
                top = v;
            }
            else if (v > second)
            {
                second = v;
            }
        }
    }
}
