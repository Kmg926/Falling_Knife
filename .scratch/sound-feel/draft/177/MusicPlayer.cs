using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 배경음악 재생기 (sound-feel 88, 사용자 "타이틀에서 노래가 흘러나오게, 시작을 해도 노래가 안 끊기게").
// 씬이 바뀌어도 사라지지 않는 오브젝트(DontDestroyOnLoad) 하나가 타이틀 → 게임 → 타이틀 내내 같은 곡을 이어 튼다.
// 처음 켜진 하나만 남고, 나중에 열린 씬에 놓인 MusicPlayer는 스스로 없어진다(곡이 두 번 겹치거나 처음부터 다시 나오지 않게).
// 곡은 "인트로 한 번 + 끝없는 루프" 두 조각(79): 인트로가 끝나는 샘플에 맞춰 루프를 예약한다.
// 173: 이제 끝없는 루프 대신 곡을 번갈아 튼다(사용자 "이 노래도 플레이 bgm으로", "번갈아 이어 틀기").
//      xjj9 인트로 → xjj9 루프 한 번 → moreClips 차례로 한 번씩 → 다시 xjj9 인트로 …
//      소리 두 개를 번갈아: 하나가 트는 동안 다른 하나에 다음 곡을 "앞 곡이 끝나는 샘플"에 예약 → 곡 사이 빈틈·겹침 없음
// 173: 타이틀에서는 타이틀 곡(titleClip)만 끝없이. 타이틀 ↔ 게임으로 씬이 바뀔 때만 잠깐 줄였다가 곡을 바꿈.
//      게임 → 게임(다시하기)은 그대로 이어서.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }   // 지금 살아 있는 하나

    [SerializeField] AudioClip introClip;        // 0 ~ 62.93초, 한 번
    [SerializeField] AudioClip loopClip;         // 62.93 ~ 151.54초. 173: 한 번(반복 안 함)
    [Header("173: 이어서 틀 곡(xjj9가 한 번 끝나면 차례로 한 번씩)")]
    [SerializeField] AudioClip[] moreClips;      // Gi-i Dark Ambient Techno(SouljahdeShiva, CC-BY 3.0)
    [Header("173: 타이틀 곡(사용자 \"이걸 타이틀 곡으로\")")]
    [SerializeField] AudioClip titleClip;            // gloomy musicTechnoAmbient(SouljahdeShiva, CC-BY 3.0). 비어 있으면 타이틀도 게임 곡
    [SerializeField] string titleScene = "TitleScene";
    [SerializeField] float switchFadeSeconds = 0.8f; // 곡을 바꿀 때 줄이는(키우는) 시간
    // 79·82: 곡 자체가 커서 설정 100%일 때 이 비율로(0.5 × 0.7 = 0.35)
    [SerializeField, Range(0f, 1f)] float musicBase = 0.35f;

    [Header("polish-fx 129: 패배 때 음악(사용자 \"패배시 bgm에 리버브 같은 효과\")")]
    [SerializeField] AudioReverbPreset defeatReverb = AudioReverbPreset.Cave;   // 넓은 동굴 같은 울림
    [SerializeField] float defeatLowpass = 1200f;     // 고음을 이 Hz 위로 깎음 → 멀리서 들리듯 먹먹하게
    [SerializeField] float defeatFadeSeconds = 1f;    // 효과가 걸리는(풀리는) 시간

    AudioSource[] sources;                       // 173: 두 개를 번갈아 씀
    readonly List<AudioClip> order = new List<AudioClip>();   // 173: 트는 순서(인트로, 루프, moreClips…)
    int nextIndex;                               // 다음에 예약할 곡 번호(order 안)
    int nextSource;                              // 다음 곡을 맡을 소리(0 또는 1)
    double nextStart;                            // 다음 곡이 시작할 오디오 시각(초) = 앞 곡이 끝나는 시각
    const double ScheduleAhead = 1.0;            // 앞 곡이 끝나기 이만큼(초) 전에 다음 곡을 예약
    // 177(사용자 "bgm간의 전환이 부자연스러워" → "한 곡이 끝나면 페이드 인, 아웃. 중간에 바뀌게 하지 말고"):
    // 다른 곡으로 넘어갈 때(xjj9 → Gi-i, Gi-i → xjj9) 앞 곡을 끝까지 틀며 마지막 몇 초를 줄이고(아웃),
    // 잠깐 쉰 뒤 새 곡을 0에서 키움(인). 두 곡이 겹치지 않음.
    // 같은 곡의 인트로 → 루프, 타이틀 곡 반복은 지금처럼 빈틈 없이 바로 이어 붙임.
    [SerializeField] float fadeOutSeconds = 3f;      // 앞 곡 끝에서 줄이는 시간
    [SerializeField] float songGapSeconds = 0.5f;    // 두 곡 사이 쉬는 시간
    [SerializeField] float fadeInSeconds = 2f;       // 새 곡 처음에 키우는 시간
    readonly List<bool> songStart = new List<bool>();   // 177: order와 같은 순서, true = 새 곡의 첫 조각(앞 곡과 겹쳐 시작)
    readonly float[] gain = { 1f, 1f };          // 177: 소리마다 겹치는 동안의 크기 비율
    bool started;                                // 177: 이번 목록에서 이미 한 곡을 예약했나(첫 곡은 줄일 앞 곡이 없음)
    bool crossing;                               // 177: 지금 곡을 바꾸는 중(아웃 → 쉼 → 인)
    int crossIn;                                 // 177: 새 곡 소리 번호(다른 하나가 앞 곡)
    double outFrom, outTo, inFrom, inTo;         // 177: 줄이는 구간, 키우는 구간(오디오 시각, 초)
    AudioReverbFilter reverb;                    // 같은 오브젝트의 소리(인트로·루프 둘 다)에 걸리는 울림
    AudioLowPassFilter lowpass;                  // 같은 오브젝트의 소리에 걸리는 고음 깎기
    float reverbRoom;                            // 프리셋의 울림 크기(room, mB) — 0%일 때 −10000(안 들림)에서 이 값까지
    float defeatAmount;                          // 지금 효과 세기 0~1
    float defeatTarget;                          // 가려는 세기 0 또는 1
    float duck = 1f;                             // AudioManager가 공개 중 줄일 때 쓰는 비율(지금은 1 = 안 줄임, #75)
    float fade = 1f;                             // 173: 곡을 바꾸는 중 크기 비율(0~1)
    bool titleNow;                               // 173: 지금 타이틀 곡을 트는 중인가
    Coroutine switching;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);                 // 이미 타이틀에서 켜진 것이 이어 트는 중 → 이 씬의 것은 필요 없음
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);           // 씬이 바뀌어도 남음(맨 위 오브젝트여야 함)

        sources = new[] { gameObject.AddComponent<AudioSource>(), gameObject.AddComponent<AudioSource>() };
        foreach (AudioSource s in sources)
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
        titleNow = WantsTitle(SceneManager.GetActiveScene());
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
        // 173: 타이틀 ↔ 게임이 바뀌었을 때만 곡을 바꿈(다시하기는 이어서)
        bool want = WantsTitle(scene);
        if (want != titleNow)
        {
            if (switching != null) StopCoroutine(switching);
            switching = StartCoroutine(Switch(want));
        }
    }

    bool WantsTitle(Scene scene) => titleClip != null && scene.name == titleScene;

    // 173: 지금 곡을 줄여 멈추고 → 다른 곡 목록을 처음부터 틀며 키움. 일시정지(시간 0)에도 흐르게 unscaled 시간
    System.Collections.IEnumerator Switch(bool toTitle)
    {
        titleNow = toTitle;                      // 먼저 바꿔 둠 → 줄이는 중에 씬이 또 바뀌어도 판단이 맞음
        while (fade > 0f)
        {
            fade = switchFadeSeconds > 0f ? Mathf.Max(0f, fade - Time.unscaledDeltaTime / switchFadeSeconds) : 0f;
            ApplyVolume();
            yield return null;
        }
        foreach (AudioSource s in sources) s.Stop();
        Play();
        while (fade < 1f)
        {
            fade = switchFadeSeconds > 0f ? Mathf.Min(1f, fade + Time.unscaledDeltaTime / switchFadeSeconds) : 1f;
            ApplyVolume();
            yield return null;
        }
        switching = null;
    }

    // polish-fx 129: 패배 화면이 켜지면 true, 꺼지면 false. 실제 세기는 Update에서 defeatFadeSeconds에 걸쳐 바뀜
    public void SetDefeat(bool on) => defeatTarget = on ? 1f : 0f;

    void Update()
    {
        // 173: 앞 곡이 끝나기 1초 전이 되면 다음 곡을 예약(오디오 시각은 게임 시간·일시정지와 상관없이 흐름)
        // 177: 앞 곡 끝의 페이드 아웃이 시작되기 전에 예약해 둬야 해서 그만큼 더 일찍
        if (order.Count > 0 && AudioSettings.dspTime + ScheduleAhead + fadeOutSeconds >= nextStart) ScheduleNext();
        TickCrossfade();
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

    // 79: 인트로를 0.1초 뒤에 예약. 173: 그 뒤 곡들은 Update가 하나씩 예약(ScheduleNext)
    void Play()
    {
        order.Clear();
        songStart.Clear();
        if (titleNow) Add(titleClip, false);     // 173: 타이틀 곡 하나 → 끝나면 같은 곡을 다시 예약(끝없이). 177: 같은 곡이라 겹치지 않음
        else
        {
            Add(introClip, true);                // 177: xjj9 시작 = 새 곡(Gi-i 끝과 겹침)
            Add(loopClip, false);                // 같은 곡의 뒷부분 → 바로 이어 붙임
            if (moreClips != null) foreach (AudioClip c in moreClips) Add(c, true);
        }
        if (order.Count == 0) return;
        started = false;
        crossing = false;
        gain[0] = gain[1] = 1f;
        nextIndex = 0;
        nextSource = 0;
        nextStart = AudioSettings.dspTime + 0.1;
        ScheduleNext();
    }

    void Add(AudioClip clip, bool newSong)
    {
        if (clip == null) return;
        order.Add(clip);
        songStart.Add(newSong);
    }

    // 173: 다음 곡을 "앞 곡이 끝나는 시각"에 예약하고, 그다음 곡의 시작 시각 = 이 곡 시작 + 이 곡 길이
    // 177: 새 곡이면 앞 곡이 끝난 뒤 songGapSeconds 쉬고 시작. 앞 곡 마지막 fadeOutSeconds는 줄이고, 새 곡 처음 fadeInSeconds는 키움
    void ScheduleNext()
    {
        AudioClip clip = order[nextIndex];
        AudioSource s = sources[nextSource];
        bool cross = started && songStart[nextIndex];
        double start = cross ? nextStart + songGapSeconds : nextStart;
        if (cross)
        {
            crossing = true;
            crossIn = nextSource;
            outTo = nextStart;                   // 앞 곡이 끝나는 시각
            outFrom = nextStart - fadeOutSeconds;
            inFrom = start;
            inTo = start + fadeInSeconds;
            gain[nextSource] = 0f;               // 새 곡은 0에서 시작
            ApplyVolume();
        }
        s.clip = clip;
        s.loop = false;
        s.PlayScheduled(start);
        started = true;
        nextStart = start + (double)clip.samples / clip.frequency;   // 초 = 샘플 수 ÷ 1초 샘플 수
        nextIndex = (nextIndex + 1) % order.Count;            // 마지막 곡 다음은 처음(xjj9 인트로)
        nextSource = 1 - nextSource;                          // 다음 곡은 다른 소리가 맡음
    }

    // 177: 오디오 시각에 맞춰 앞 곡은 cos 곡선으로 줄이고, 쉰 뒤 새 곡은 sin 곡선으로 키움(끝·처음이 부드럽게)
    void TickCrossfade()
    {
        if (!crossing) return;
        double now = AudioSettings.dspTime;
        float kOut = Progress(now, outFrom, outTo);
        float kIn = Progress(now, inFrom, inTo);
        gain[1 - crossIn] = Mathf.Cos(kOut * Mathf.PI * 0.5f);
        gain[crossIn] = Mathf.Sin(kIn * Mathf.PI * 0.5f);
        if (kIn >= 1f)
        {
            gain[1 - crossIn] = 1f;              // 앞 곡은 이미 끝남 → 다음에 쓸 때를 위해 되돌림
            crossing = false;
        }
        ApplyVolume();
    }

    // 구간 [from, to]에서 지금 위치 0~1(길이 0이면 시작하자마자 1)
    static float Progress(double now, double from, double to)
        => to <= from ? (now >= from ? 1f : 0f) : Mathf.Clamp01((float)((now - from) / (to - from)));

    // 음악 크기 = 전체 × 음악(타이틀 설정, 저장값) × 기준 비율 × 줄임 비율. 설정을 바꾸면 타이틀이 불러서 바로 반영
    // 177: 소리마다 겹치는 동안의 비율(gain)을 한 번 더 곱함
    public void ApplyVolume()
    {
        float volume = GameSettings.MasterVolume * GameSettings.MusicVolume * musicBase * duck * fade;
        if (sources == null) return;
        for (int i = 0; i < sources.Length; i++) sources[i].volume = volume * gain[i];
    }

    public void SetDuck(float ratio)
    {
        duck = ratio;
        ApplyVolume();
    }

    // 테스트·확인용
    public float Volume => sources != null ? sources[0].volume : 0f;
    public bool IsPlaying => sources != null && (sources[0].isPlaying || sources[1].isPlaying);
    public bool IsTitleMusic => titleNow;
    // 173: 지금 들리는 곡(테스트·확인용)
    public AudioClip NowClip
    {
        get
        {
            if (sources == null) return null;
            foreach (AudioSource s in sources) if (s.isPlaying && s.timeSamples > 0) return s.clip;
            return null;
        }
    }
}
