/// <summary>
/// 결과 생성 방식 선택.
/// Mock: 항상 로컬 Mock Generator 사용.
/// ConvaiWithMockFallback: Convai 캐릭터 호출을 시도하고, 실패하면 Mock으로 대체.
/// </summary>
public enum RemnantsStoryGenerationMode
{
    Mock,
    ConvaiWithMockFallback,
}
