using System;

[Serializable]
public class CityMemoryResult
{
    public string source;
    public string emotionType;
    public string emotionTypeKo;
    public string resultTitle;
    public string shortSentence;
    public string cardBody;
    public string waveKeyword;
    public float recommendedWaveSpeed;
    public float recommendedWaveIntensity;

    [NonSerialized] public string rawJson;
}
