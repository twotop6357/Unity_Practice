using System;
using System.Text;
using UnityEngine;

[Serializable]
public sealed class CityMemoryConvaiRequest
{
    public SelectedColorData selectedColor;
    public AnswersData answers;

    public CityMemoryConvaiRequest(SelectedColorData selectedColor, AnswersData answers)
    {
        this.selectedColor = selectedColor;
        this.answers = answers;
    }

    public string BuildPrompt()
    {
        var builder = new StringBuilder(1600);
        builder.AppendLine("아래 사용자 데이터를 바탕으로 도시 기억 결과 JSON을 생성해라.");
        builder.AppendLine("\n프로그램:\n도시 감정 기록소");
        builder.AppendLine("\n전시 콘셉트:\n빛의 기억: 도시의 하루를 기록하다");
        builder.AppendLine("\n선택 색상:");
        builder.AppendLine($"R: {Mathf.RoundToInt(selectedColor.r * 255f)}");
        builder.AppendLine($"G: {Mathf.RoundToInt(selectedColor.g * 255f)}");
        builder.AppendLine($"B: {Mathf.RoundToInt(selectedColor.b * 255f)}");
        builder.AppendLine($"HEX: {selectedColor.hex}");
        builder.AppendLine("\n감정 테스트 답변:");
        builder.AppendLine($"Q1. 가장 오래 바라보고 싶은 도시의 시간대: {answers.time}");
        builder.AppendLine($"Q2. 도시를 떠올릴 때 드는 감정: {answers.emotion}");
        builder.AppendLine($"Q3. 기억하는 도시의 소리: {answers.sound}");
        builder.AppendLine($"Q4. 도시의 빛에 대한 느낌: {answers.light}");
        builder.AppendLine("\n반드시 아래 JSON 형식으로만 응답해라.");
        builder.AppendLine("마크다운 코드블록을 쓰지 마라.");
        builder.AppendLine("설명문을 붙이지 마라.");
        builder.AppendLine("JSON 외의 텍스트를 절대 포함하지 마라.\n");
        builder.AppendLine("{");
        builder.AppendLine("\"emotionType\": \"Calm | Vital | Lonely | Dreamy\",");
        builder.AppendLine("\"emotionTypeKo\": \"고요한 도시 | 활기찬 도시 | 외로운 도시 | 몽환적인 도시\",");
        builder.AppendLine("\"resultTitle\": \"한국어 결과 제목\",");
        builder.AppendLine("\"shortSentence\": \"한국어 한 줄 요약\",");
        builder.AppendLine("\"cardBody\": \"한국어 본문 2~3문장\",");
        builder.AppendLine("\"waveKeyword\": \"slow_pulse | bright_wave | distant_flicker | dreamy_orbit\",");
        builder.AppendLine("\"recommendedWaveSpeed\": 0.3,");
        builder.AppendLine("\"recommendedWaveIntensity\": 0.4");
        builder.Append("}");
        return builder.ToString();
    }
}
