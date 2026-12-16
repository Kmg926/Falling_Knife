using UnityEngine;

// 소리를 트는 곳(방송실). 판정은 하지 않는다. GameManager가 사건이 일어난 자리에서 부른다.
public class AudioManager : MonoBehaviour
{
    [Header("효과음")]
    [SerializeField] AudioClip impactClip;
    [SerializeField] AudioClip tickClip;
    [SerializeField] AudioClip clickClip;
    [SerializeField] AudioClip shuffleClip;
    [SerializeField] AudioClip buzzClip;          // item-phone 65: 아이템을 받아 폰이 울릴 때(진동음 B, 볼륨 절반)
    [SerializeField] AudioClip clownVoiceClip;    // clown-voice 136: 광대 목소리 전용(낮고 거친 "웅", 후보 F). 비어 있으면 클릭음
    [SerializeField] AudioClip[] slamClips;       // result-fx 146: 글자가 박힐 때 "쾅", 글자마다 다른 소리(마지막 칸 = 마지막 글자, 더 찰지게)
    [SerializeField] AudioClip coinsClip;         // result-fx 150: 승리 금화가 쏟아지는 짤랑
    [SerializeField] AudioClip crashClip;         // result-fx 150: 패배 시세 선 폭락 "우웅"

    [Header("재생기")]
    [SerializeField] AudioSource sfxSource;
    // intro-story 92: 광대 목소리(글자 소리) 전용. 높낮이(pitch)를 바꿔도 다른 효과음엔 영향이 없게 따로 둔 재생기
    [SerializeField] AudioSource voiceSource;

    // 88: 배경음악은 MusicPlayer(씬이 바뀌어도 남는 재생기)가 맡는다 — 타이틀에서 시작해 게임까지 끊기지 않게.
    //     여기(GameScene)는 효과음만 튼다. 음악 크기 기준(0.35)·인트로/루프 예약도 MusicPlayer로 옮김.

    [Header("크기 (0~1)")]
    [SerializeField, Range(0f, 1f)] float masterVolume = 1f;
    // 캔들 공개 중 음악 크기 비율 (GDD "공개 직전 잠깐 무음"을 음악이 있는 상태로)
    // 2026-11-22 사용자 "모든 상황에서 음악 사운드 일정하게, 특정 행동 때 줄이니 정신없어" → 0.2에서 1(줄이지 않음). 기능은 남겨 둠(값만 1)
    [SerializeField, Range(0f, 1f)] float revealDuck = 1f;

    // title-menu 54: 타이틀 설정 창에서 저장한 소리 크기를 시작할 때 읽음(Inspector 값 대신)
    void Awake()
    {
        masterVolume = GameSettings.EffectsVolume;   // 96: 전체 × 효과음
    }

    // game-settings 91: 게임 중 설정에서 전체 소리를 바꾸면 효과음에도 바로
    void OnEnable() { GameSettings.Changed += ReadSettings; }
    void OnDisable() { GameSettings.Changed -= ReadSettings; }
    void ReadSettings() { masterVolume = GameSettings.EffectsVolume; }   // 96: 전체 × 효과음

    // 공개가 시작되면 true, 끝나면 false. 음악만 줄인다(효과음은 그대로). 88: 실제로는 MusicPlayer에 비율을 넘김
    public void SetRevealDuck(bool on)
    {
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDuck(on ? revealDuck : 1f);
    }

    public void PlayImpact() { Play(impactClip); }
    public void PlayTick() { Play(tickClip); }
    public void PlayClick() { Play(clickClip); }
    // intro-story 77: 대사 글자 소리 = 같은 클릭음을 작게(scale 0~1, 전체 소리에 곱함)
    public void PlayClick(float scale) { Play(clickClip, scale); }
    public void PlayShuffle() { Play(shuffleClip); }
    public void PlayCoins() { Play(coinsClip); }   // result-fx 150
    public void PlayCrash() { Play(crashClip); }   // result-fx 150
    // index번째 글자 소리. 칸이 모자라면 마지막 칸 소리(140 칭호 도장도 마지막 칸을 작게)
    public void PlaySlam(int index, float scale = 1f)
    {
        if (slamClips == null || slamClips.Length == 0) return;
        Play(slamClips[Mathf.Clamp(index, 0, slamClips.Length - 1)], scale);
    }

    // intro-story 92: 광대 목소리 = 클릭음을 낮은 높낮이로(pitch 1 = 원래, 0.75 = 더 낮고 느림).
    // 전용 재생기가 없으면 전과 같은 클릭음으로 대신
    public void PlayVoice(float scale, float pitch)
    {
        if (voiceSource == null) { PlayClick(scale); return; }
        if (clickClip == null || masterVolume <= 0f) return;
        voiceSource.pitch = pitch;
        voiceSource.PlayOneShot(clickClip, masterVolume * scale);
    }

    // clown-voice 136: 광대가 말할 때(인트로·튜토리얼 글자, 게임 중 말풍선). 전용 목소리 클립을 목소리 재생기로.
    // 복권 결과음은 그대로 PlayVoice(클릭음 높낮이)를 쓴다 — 광대 목소리가 아니므로
    public void PlayClownVoice(float scale, float pitch)
    {
        if (clownVoiceClip == null || voiceSource == null) { PlayVoice(scale, pitch); return; }
        if (masterVolume <= 0f) return;
        voiceSource.pitch = pitch * ClownVoicePitchScale;
        voiceSource.PlayOneShot(clownVoiceClip, masterVolume * scale * ClownVoiceGain);
    }

    // sound-feel 181: 배경음악(70%로 낮춤)에 광대 목소리가 묻혀서 2배로
    const float ClownVoiceGain = 2.4f;   // 2배 → 거기서 1.2배 더
    // sound-feel 181: 목소리를 더 낮게(시험값 0.8 — 낮출수록 느려짐). 곳곳의 voicePitch에 공통으로 곱함
    const float ClownVoicePitchScale = 0.8f;

    // item-phone 65: 두 폰이 같은 순간에 울려도 진동음은 한 번만(0.1초 안의 두 번째 요청은 무시)
    float lastBuzzTime = -1f;
    public void PlayBuzz()
    {
        if (Time.unscaledTime - lastBuzzTime < 0.1f) return;
        lastBuzzTime = Time.unscaledTime;
        Play(buzzClip);
    }

    // 클립이나 재생기가 비어 있거나 크기가 0이면 아무것도 하지 않는다.
    void Play(AudioClip clip, float scale = 1f)   // intro-story 77: scale = 이번 소리만 작게(기본 1 = 전과 같음)
    {
        if (clip == null || sfxSource == null) return;
        if (masterVolume <= 0f) return;
        sfxSource.PlayOneShot(clip, masterVolume * scale);
    }
}
