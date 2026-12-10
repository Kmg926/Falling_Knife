using UnityEngine;
using UnityEngine.SceneManagement;

// 배경음악 재생기 (sound-feel 88, 사용자 "타이틀에서 노래가 흘러나오게, 시작을 해도 노래가 안 끊기게").
// 씬이 바뀌어도 사라지지 않는 오브젝트(DontDestroyOnLoad) 하나가 타이틀 → 게임 → 타이틀 내내 같은 곡을 이어 튼다.
// 처음 켜진 하나만 남고, 나중에 열린 씬에 놓인 MusicPlayer는 스스로 없어진다(곡이 두 번 겹치거나 처음부터 다시 나오지 않게).
// 곡은 "인트로 한 번 + 끝없는 루프" 두 조각(79): 인트로가 끝나는 샘플에 맞춰 루프를 예약한다.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }   // 지금 살아 있는 하나

    [SerializeField] AudioClip introClip;        // 0 ~ 62.93초, 한 번
    [SerializeField] AudioClip loopClip;         // 62.93 ~ 151.54초, 반복
    // 79·82: 곡 자체가 커서 설정 100%일 때 이 비율로(0.5 × 0.7 = 0.35)
    [SerializeField, Range(0f, 1f)] float musicBase = 0.35f;

    [Header("polish-fx 129: 패배 때 음악(사용자 \"패배시 bgm에 리버브 같은 효과\")")]
    [SerializeField] AudioReverbPreset defeatReverb = AudioReverbPreset.Cave;   // 넓은 동굴 같은 울림
    [SerializeField] float defeatLowpass = 1200f;     // 고음을 이 Hz 위로 깎음 → 멀리서 들리듯 먹먹하게
    [SerializeField] float defeatFadeSeconds = 1f;    // 효과가 걸리는(풀리는) 시간

    AudioSource introSource;
    AudioSource loopSource;
    AudioReverbFilter reverb;                    // 같은 오브젝트의 소리(인트로·루프 둘 다)에 걸리는 울림
    AudioLowPassFilter lowpass;                  // 같은 오브젝트의 소리에 걸리는 고음 깎기
    float reverbRoom;                            // 프리셋의 울림 크기(room, mB) — 0%일 때 −10000(안 들림)에서 이 값까지
    float defeatAmount;                          // 지금 효과 세기 0~1
    float defeatTarget;                          // 가려는 세기 0 또는 1
    float duck = 1f;                             // AudioManager가 공개 중 줄일 때 쓰는 비율(지금은 1 = 안 줄임, #75)

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);                 // 이미 타이틀에서 켜진 것이 이어 트는 중 → 이 씬의 것은 필요 없음
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);           // 씬이 바뀌어도 남음(맨 위 오브젝트여야 함)

        introSource = gameObject.AddComponent<AudioSource>();
        loopSource = gameObject.AddComponent<AudioSource>();
        foreach (AudioSource s in new[] { introSource, loopSource })
        {
            s.playOnAwake = false;
            s.spatialBlend = 0f;                 // 2D 소리(카메라 위치와 상관없이 같은 크기)
        }
        ApplyVolume();
        // polish-fx 129: 필터는 소리(AudioSource)보다 뒤에 붙여야 그 소리에 걸림 → 소리를 만든 다음에 붙임. 처음엔 꺼 둠
        reverb = gameObject.AddComponent<AudioReverbFilter>();
        reverb.reverbPreset = defeatReverb;
        reverbRoom = reverb.room;
        reverb.enabled = false;
        lowpass = gameObject.AddComponent<AudioLowPassFilter>();
        lowpass.cutoffFrequency = 22000f;
        lowpass.enabled = false;
        Play();
    }

    // game-settings 91: 설정이 바뀌면(타이틀·게임 중 어디서든) 크기 다시 계산
    // polish-fx 129: Scene이 바뀌면(다시하기·타이틀) 패배 효과를 바로 끔
    void OnEnable() { GameSettings.Changed += ApplyVolume; SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { GameSettings.Changed -= ApplyVolume; SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        defeatTarget = 0f;
        defeatAmount = 0f;
        ApplyDefeat();
        SetDuck(1f);   // qa 151: 승리 연출이 줄인 음악(35%)이 타이틀·다음 판까지 남지 않게
    }

    // polish-fx 129: 패배 화면이 켜지면 true, 꺼지면 false. 실제 세기는 Update에서 defeatFadeSeconds에 걸쳐 바뀜
    public void SetDefeat(bool on) => defeatTarget = on ? 1f : 0f;

    void Update()
    {
        if (reverb == null || Mathf.Approximately(defeatAmount, defeatTarget)) return;
        float step = defeatFadeSeconds > 0f ? Time.unscaledDeltaTime / defeatFadeSeconds : 1f;
        defeatAmount = Mathf.MoveTowards(defeatAmount, defeatTarget, step);
        ApplyDefeat();
    }

    // 세기 0 = 원래 소리(필터 꺼짐), 1 = 울림 최대·고음 defeatLowpass까지 깎음
    void ApplyDefeat()
    {
        if (reverb == null) return;
        bool on = defeatAmount > 0f;
        reverb.enabled = on;
        lowpass.enabled = on;
        if (!on) return;
        reverb.room = Mathf.Lerp(-10000f, reverbRoom, defeatAmount);
        // 주파수는 귀에 고르게 들리도록 로그로 섞음(22000 → defeatLowpass)
        lowpass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(22000f), Mathf.Log(defeatLowpass), defeatAmount));
    }

    // 테스트·확인용
    public float DefeatAmount => defeatAmount;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 79: 인트로를 0.1초 뒤에 예약하고, 루프는 "인트로 시작 + 인트로 길이"에 예약 → 두 조각 사이 빈틈·겹침 없음
    void Play()
    {
        if (introClip == null || loopClip == null) return;
        introSource.clip = introClip;
        introSource.loop = false;
        loopSource.clip = loopClip;
        loopSource.loop = true;

        double start = AudioSettings.dspTime + 0.1;
        double introLength = (double)introClip.samples / introClip.frequency;   // 초 = 샘플 수 ÷ 1초 샘플 수
        introSource.PlayScheduled(start);
        loopSource.PlayScheduled(start + introLength);
    }

    // 음악 크기 = 전체 × 음악(타이틀 설정, 저장값) × 기준 비율 × 줄임 비율. 설정을 바꾸면 타이틀이 불러서 바로 반영
    public void ApplyVolume()
    {
        float volume = GameSettings.MasterVolume * GameSettings.MusicVolume * musicBase * duck;
        if (introSource != null) introSource.volume = volume;
        if (loopSource != null) loopSource.volume = volume;
    }

    public void SetDuck(float ratio)
    {
        duck = ratio;
        ApplyVolume();
    }

    // 테스트·확인용
    public float Volume => introSource != null ? introSource.volume : 0f;
    public bool IsPlaying => introSource != null && (introSource.isPlaying || loopSource.isPlaying);
}
