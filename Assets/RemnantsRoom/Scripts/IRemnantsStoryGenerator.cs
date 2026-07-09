using System.Threading.Tasks;

/// <summary>
/// 기억 이야기 생성기 교체용 인터페이스.
///
/// 구현체:
/// - MockRemnantsStoryGenerator: 로컬 규칙 기반, 즉시 완료되는 Task를 돌려준다.
/// - ConvaiRemnantsStoryGenerator: Convai 캐릭터(사물 기록관)에게 프롬프트를 보내고 응답을 파싱한다.
///
/// RemnantsRoomFlowController는 RemnantsStoryGenerationMode에 따라 구현체를 고르고,
/// Convai 실패 시 Mock으로 대체(fallback)한다.
/// </summary>
public interface IRemnantsStoryGenerator
{
    /// <summary>사용자의 선택 데이터를 바탕으로 기록 카드 결과를 생성한다.</summary>
    Task<RemnantsResult> GenerateAsync(RemnantsExperimentData data);
}
