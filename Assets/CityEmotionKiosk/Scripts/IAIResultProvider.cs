using System;
using System.Collections;

public interface IAIResultProvider
{
    IEnumerator GenerateResult(
        SelectedColorData selectedColor,
        AnswersData answers,
        Action<CityMemoryResult> onSuccess,
        Action<string> onError);
}
