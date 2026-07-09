using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 색상 선택 패널 제어.
/// 씬에 배치된 슬라이더 / 텍스트 / 미리보기 카드 / 버튼을 SerializeField로 연결해 제어만 한다.
/// </summary>
public class ColorSelectController : MonoBehaviour
{
    [SerializeField] private KioskFlowManager flowManager;

    [Header("RGB 슬라이더 (씬 배치)")]
    [SerializeField] private Slider rSlider;
    [SerializeField] private Slider gSlider;
    [SerializeField] private Slider bSlider;

    [Header("값 표시 / 미리보기")]
    [SerializeField] private TextMeshProUGUI rgbValueText;
    [SerializeField] private TextMeshProUGUI hexValueText;
    [SerializeField] private Image colorPreviewCard;

    [Header("감성 팔레트 버튼")]
    [SerializeField] private Button paletteDawnButton;
    [SerializeField] private Button paletteDayButton;
    [SerializeField] private Button paletteNightButton;
    [SerializeField] private Button paletteRainyButton;

    [Header("하단 버튼")]
    [SerializeField] private Button randomColorButton;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    // 감성 팔레트: [0] 새벽형, [1] 낮형, [2] 밤형, [3] 비 오는 도시형
    private Color[][] palettes;

    private void Awake()
    {
        palettes = new Color[][]
        {
            new[] { Hex("#A9C6E8"), Hex("#8FA6BC"), Hex("#C4B7E6") }, // 새벽: 연파랑, 회청색, 옅은 보라
            new[] { Hex("#7FC9F2"), Hex("#F5E9A9"), Hex("#F4F8FC") }, // 낮: 하늘색, 연노랑, 밝은 흰색
            new[] { Hex("#233069"), Hex("#7A4FBF"), Hex("#2E9BFF") }, // 밤: 남색, 보라, 네온 블루
            new[] { Hex("#3E8C8C"), Hex("#9AA5AD"), Hex("#2C4A6E") }, // 비: 청록, 회색, 어두운 파랑
        };

        rSlider.onValueChanged.AddListener(_ => OnSliderChanged());
        gSlider.onValueChanged.AddListener(_ => OnSliderChanged());
        bSlider.onValueChanged.AddListener(_ => OnSliderChanged());

        paletteDawnButton.onClick.AddListener(() => ApplyPalette(0));
        paletteDayButton.onClick.AddListener(() => ApplyPalette(1));
        paletteNightButton.onClick.AddListener(() => ApplyPalette(2));
        paletteRainyButton.onClick.AddListener(() => ApplyPalette(3));

        randomColorButton.onClick.AddListener(ApplyRandomColor);
        prevButton.onClick.AddListener(flowManager.GoToIdle);
        nextButton.onClick.AddListener(flowManager.GoToEmotionTest);
    }

    /// <summary>패널이 표시될 때 현재 세션 색상으로 UI를 동기화한다.</summary>
    public void OnPanelShown()
    {
        ApplyColor(flowManager.SelectedColor.ToColor());
    }

    // ---- 색상 갱신 ----

    private void OnSliderChanged()
    {
        ApplyColorFromValues(rSlider.value, gSlider.value, bSlider.value);
    }

    /// <summary>팔레트에서 무작위 색 하나를 뽑아 적용한다.</summary>
    private void ApplyPalette(int paletteIndex)
    {
        Color[] group = palettes[paletteIndex];
        ApplyColor(group[Random.Range(0, group.Length)]);
    }

    /// <summary>랜덤 색상: 감성 팔레트 중 하나를 랜덤 선택.</summary>
    private void ApplyRandomColor()
    {
        ApplyPalette(Random.Range(0, palettes.Length));
    }

    /// <summary>슬라이더 값까지 포함해 색상을 일괄 적용한다.</summary>
    private void ApplyColor(Color color)
    {
        rSlider.SetValueWithoutNotify(color.r);
        gSlider.SetValueWithoutNotify(color.g);
        bSlider.SetValueWithoutNotify(color.b);
        ApplyColorFromValues(color.r, color.g, color.b);
    }

    /// <summary>selectedColor 갱신 + 미리보기 카드 / RGB / HEX 표시 갱신.</summary>
    private void ApplyColorFromValues(float r, float g, float b)
    {
        Color color = new Color(r, g, b, 1f);
        flowManager.SetSelectedColor(color);

        colorPreviewCard.color = color;
        rgbValueText.text = $"R {Mathf.RoundToInt(r * 255f)}   G {Mathf.RoundToInt(g * 255f)}   B {Mathf.RoundToInt(b * 255f)}";
        hexValueText.text = flowManager.SelectedColor.hex;
    }

    private static Color Hex(string hex)
    {
        Color color;
        ColorUtility.TryParseHtmlString(hex, out color);
        return color;
    }
}
