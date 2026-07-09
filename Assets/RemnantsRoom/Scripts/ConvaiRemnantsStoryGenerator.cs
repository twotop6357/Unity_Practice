using System;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Convai.Domain.DomainEvents.Runtime;
using Convai.Domain.DomainEvents.Transcript;
using Convai.Runtime;
using Convai.Runtime.Components;
using UnityEngine;

/// <summary>
/// Convai 캐릭터(사물 기록관)를 이용해 기억 이야기를 생성한다.
///
/// 흐름:
/// 1) RemnantsStoryPromptBuilder로 선택 데이터를 프롬프트 문자열로 만든다.
/// 2) 씬의 ConvaiCharacter로 대화를 연결하고 ConvaiPlayer.SendTextMessage로 전송한다.
/// 3) ConvaiManager.Events의 전사(Transcript) 이벤트로 응답 텍스트를 수집한다.
/// 4) RemnantsStoryResponseParser로 JSON을 RemnantsResult로 파싱한다.
///
/// 설정 오류/연결 실패/timeout 시 예외를 던지며,
/// RemnantsRoomFlowController가 이를 받아 MockRemnantsStoryGenerator로 대체한다.
/// (JSON 파싱 실패는 예외가 아니라 Convai 원문을 본문으로 담은 결과를 돌려준다)
/// </summary>
public class ConvaiRemnantsStoryGenerator : MonoBehaviour, IRemnantsStoryGenerator
{
    [Header("Convai 캐릭터 설정")]
    [Tooltip("「남겨진 것들의 방」 사물 기록관 캐릭터 ID. 비워두면 씬의 ConvaiCharacter에 설정된 값을 그대로 사용한다.")]
    [SerializeField] private string convaiCharacterId = "b474f062-7b5b-11f1-9a3f-42010a7be02f";

    [Header("씬의 Convai 컴포넌트 (비워두면 런타임에 자동 탐색)")]
    [SerializeField] private ConvaiManager convaiManager;
    [SerializeField] private ConvaiCharacter convaiCharacter;
    [SerializeField] private ConvaiPlayer convaiPlayer;

    [Header("대기 시간(초)")]
    [SerializeField, Min(5f)] private float connectTimeoutSeconds = 30f;
    [SerializeField, Min(5f)] private float responseTimeoutSeconds = 45f;

    [Tooltip("전사 수신이 이 시간(초) 이상 조용하고 완전한 JSON이 모였으면 턴 완료 신호 없이도 응답을 확정한다.")]
    [SerializeField, Min(0.5f)] private float quietPeriodSeconds = 2f;

    public async Task<RemnantsResult> GenerateAsync(RemnantsExperimentData data)
    {
        // 점수는 Convai 프롬프트와 결과 화면 모두에서 쓰이므로 먼저 확정한다.
        data.scores = RemnantsScoreCalculator.Calculate(data);

        ResolveReferences();
        string configurationError = GetConfigurationError();
        if (configurationError != null)
            throw new InvalidOperationException(configurationError);

        ApplyCharacterIdIfNeeded();

        await EnsureConversationAsync();

        ResolveReferences(); // Player는 연결 이후에 생길 수 있다.
        if (convaiPlayer == null)
            throw new InvalidOperationException("연결 후에도 ConvaiPlayer를 찾을 수 없습니다.");

        string rawResponse = await SendPromptAndCollectResponseAsync(RemnantsStoryPromptBuilder.BuildPrompt(data));

        if (string.IsNullOrWhiteSpace(rawResponse))
            throw new InvalidOperationException("Convai 응답이 비어 있습니다.");

        return ParseResponse(rawResponse);
    }

    // ---- 연결 ----

    private async Task EnsureConversationAsync()
    {
        if (convaiCharacter.IsInConversation) return;

        Task connectTask = convaiCharacter.StartConversationAsync().AsTask();
        Task finished = await Task.WhenAny(connectTask, Task.Delay(TimeSpan.FromSeconds(connectTimeoutSeconds)));
        if (finished != connectTask)
            throw new TimeoutException($"Convai 연결이 {connectTimeoutSeconds:0.#}초 안에 완료되지 않았습니다.");

        await connectTask; // 연결 실패 예외를 그대로 전파

        if (!convaiCharacter.IsInConversation)
            throw new InvalidOperationException("Convai 연결은 끝났지만 캐릭터가 대화 준비 상태가 아닙니다.");
    }

    // ---- 전송 + 응답 수집 ----

private async Task<string> SendPromptAndCollectResponseAsync(string prompt)
    {
        var llmBuilder = new StringBuilder(1024);
        var subtitleBuilder = new StringBuilder(1024);
        bool turnCompletedReceived = false;
        float lastTranscriptTime = -1f;

        Action<CharacterTranscriptReceived> handleTranscript = transcript =>
        {
            if (!string.Equals(transcript.CharacterId, convaiCharacter.CharacterId, StringComparison.Ordinal))
                return;
            if (string.IsNullOrEmpty(transcript.Text)) return;

            AppendTranscriptChunk(transcript.IsInterim ? llmBuilder : subtitleBuilder, transcript.Text);
            lastTranscriptTime = Time.realtimeSinceStartup;
        };

        Action<CharacterTurnCompleted> handleTurnCompleted = turn =>
        {
            if (string.Equals(turn.CharacterId, convaiCharacter.CharacterId, StringComparison.Ordinal))
                turnCompletedReceived = true;
        };

        try
        {
            convaiManager.Events.OnCharacterTranscriptReceived += handleTranscript;
            convaiManager.Events.OnCharacterTurnCompleted += handleTurnCompleted;
            convaiPlayer.SendTextMessage(prompt);

            float startTime = Time.realtimeSinceStartup;
            while (true)
            {
                if (Time.realtimeSinceStartup - startTime >= responseTimeoutSeconds)
                {
                    throw new TimeoutException(
                        $"Convai 응답이 {responseTimeoutSeconds:0.#}초 안에 완전한 JSON으로 수신되지 않았습니다. " +
                        $"turnCompleted={turnCompletedReceived}, LLM={llmBuilder.Length}자, subtitle={subtitleBuilder.Length}자");
                }

                // CharacterTurnCompleted can precede the last queued transcript event.
                // Completion therefore requires a fully parseable result followed by a quiet period.
                if (lastTranscriptTime >= 0f &&
                    Time.realtimeSinceStartup - lastTranscriptTime >= quietPeriodSeconds &&
                    TrySelectCompleteResponse(llmBuilder, subtitleBuilder, out string completeResponse))
                {
                    return completeResponse;
                }

                await Task.Yield();
            }
        }
        finally
        {
            if (convaiManager != null && convaiManager.IsInitialized)
            {
                convaiManager.Events.OnCharacterTranscriptReceived -= handleTranscript;
                convaiManager.Events.OnCharacterTurnCompleted -= handleTurnCompleted;
            }
        }
    }

    // ---- 파싱 ----

    private static RemnantsResult ParseResponse(string rawResponse)
    {
        if (RemnantsStoryResponseParser.TryParse(rawResponse, out RemnantsResult result))
        {
            result.source = "convai_remnants_story_generator";
            return result;
        }

        Debug.LogWarning(
            "[ConvaiRemnantsStoryGenerator] JSON 파싱에 실패해 Convai 원문을 본문으로 표시합니다. " +
            $"응답 길이={rawResponse.Length}");
        return RemnantsStoryResponseParser.CreateFallback(rawResponse);
    }

    // ---- 참조/설정 ----

    private void ResolveReferences()
    {
        if (convaiManager == null)
            convaiManager = ConvaiManager.ActiveManager;
        if (convaiManager == null)
            return;

        if (convaiCharacter == null)
        {
            convaiCharacter = convaiManager.ActiveConversationCharacter;
            if (convaiCharacter == null && convaiManager.Characters.Count > 0)
                convaiCharacter = convaiManager.Characters[0];
        }

        if (convaiPlayer == null)
            convaiPlayer = convaiManager.Player;
    }

    private string GetConfigurationError()
    {
        if (ConvaiSettings.Instance == null || !ConvaiSettings.Instance.HasApiKey)
            return "Convai API Key가 설정되지 않았습니다. (Edit > Project Settings > Convai SDK)";
        if (convaiManager == null)
            return "씬에서 ConvaiManager를 찾을 수 없습니다.";
        if (!convaiManager.IsInitialized)
            return "ConvaiManager가 아직 초기화되지 않았습니다.";
        if (convaiCharacter == null)
            return "씬에서 ConvaiCharacter를 찾을 수 없습니다.";
        if (string.IsNullOrWhiteSpace(convaiCharacter.CharacterId) && string.IsNullOrWhiteSpace(convaiCharacterId))
            return "Convai Character ID가 설정되지 않았습니다.";
        return null;
    }

    /// <summary>
    /// Inspector의 convaiCharacterId가 씬 ConvaiCharacter의 ID와 다르면 덮어쓴다.
    /// SDK가 공개 setter를 제공하지 않아 직렬화 필드(_characterId)에 리플렉션으로 기록한다.
    /// (연결 전에만 적용되며, 필드명은 프로젝트에 설치된 Convai SDK에서 확인한 것)
    /// </summary>
    private void ApplyCharacterIdIfNeeded()
    {
        if (string.IsNullOrWhiteSpace(convaiCharacterId)) return;
        if (string.Equals(convaiCharacter.CharacterId, convaiCharacterId, StringComparison.Ordinal)) return;

        FieldInfo idField = typeof(ConvaiCharacter)
            .GetField("_characterId", BindingFlags.NonPublic | BindingFlags.Instance);
        if (idField == null)
        {
            Debug.LogWarning("[ConvaiRemnantsStoryGenerator] ConvaiCharacter._characterId 필드를 찾지 못해 " +
                             "씬에 설정된 Character ID를 그대로 사용합니다.");
            return;
        }

        Debug.Log("[ConvaiRemnantsStoryGenerator] ConvaiCharacter의 Character ID를 Inspector 설정값으로 교체합니다.");
        idField.SetValue(convaiCharacter, convaiCharacterId);
    }

    // ---- 전사 스트림 유틸 ----

    /// <summary>전사 청크가 겹쳐서 오는 경우(전체 재전송 등)를 대비해 겹치는 접두어를 제거하고 이어붙인다.</summary>
    private static void AppendTranscriptChunk(StringBuilder builder, string chunk)
    {
        if (builder.Length == 0)
        {
            builder.Append(chunk);
            return;
        }

        int maxOverlap = Mathf.Min(builder.Length, chunk.Length);
        int overlap = 0;
        for (int length = maxOverlap; length > 0; length--)
        {
            bool matches = true;
            int builderStart = builder.Length - length;
            for (int i = 0; i < length; i++)
            {
                if (builder[builderStart + i] == chunk[i]) continue;
                matches = false;
                break;
            }

            if (!matches) continue;
            overlap = length;
            break;
        }

        builder.Append(chunk, overlap, chunk.Length - overlap);
    }

    private static bool ContainsCompleteJsonObject(StringBuilder builder)
    {
        if (builder.Length < 2) return false;
        int firstBrace = -1;
        int lastBrace = -1;
        for (int i = 0; i < builder.Length; i++)
        {
            if (firstBrace < 0 && builder[i] == '{') firstBrace = i;
            if (builder[i] == '}') lastBrace = i;
        }

        return firstBrace >= 0 && lastBrace > firstBrace;
    }

private static bool TrySelectCompleteResponse(
        StringBuilder llmBuilder,
        StringBuilder subtitleBuilder,
        out string response)
    {
        string llmResponse = llmBuilder.ToString();
        if (ContainsCompleteJsonObject(llmBuilder) &&
            RemnantsStoryResponseParser.TryParse(llmResponse, out _))
        {
            response = llmResponse;
            return true;
        }

        string subtitleResponse = subtitleBuilder.ToString();
        if (ContainsCompleteJsonObject(subtitleBuilder) &&
            RemnantsStoryResponseParser.TryParse(subtitleResponse, out _))
        {
            response = subtitleResponse;
            return true;
        }

        response = null;
        return false;
    }

}
