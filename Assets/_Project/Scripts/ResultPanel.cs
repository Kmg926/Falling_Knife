using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;   // result-fx 137: Light2D(전등 스포트 조명)
using UnityEngine.UI;

// 결과 화면 (스케치 화면 4 파산 / 5 생존). 한 판이 끝나면 켜지고, 원인·결정타와 한 판 기록을 보여 준다.
// 판정은 하지 않는다: 다시하기 버튼은 GameManager.Restart()를 부를 뿐.
public class ResultPanel : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] GameObject root;             // 결과 화면 전체 (켜고 끄는 단위)

    // result-fx 143: 이 화면(root)은 이제 승리 전용(패배는 아래 gameOverRoot). 결정타·통계·광대 그림·상자는 뺐다(3판 Q23~)
    [Header("승리 최종 화면: 빈 자리 위에 어두운 막 + 생존 + 플레이 타임 + 버튼")]
    [SerializeField] Image background;            // 반투명 검은 막(투명도는 Scene 값이 목표값)
    // 146(사용자 "두 글자니까 한 글자씩 박히면"): "생"·"존"을 따로 둔 글자 칸 — 하나씩 박힘
    [SerializeField] TMP_Text[] titleLetters;
    [SerializeField] TMP_Text statsText;          // 플레이 타임 3:12

    [Header("버튼")]
    [SerializeField] Button retryButton;
    [SerializeField] Button titleButton;          // TitleScene으로 (Ticket 29)

    [Header("gameover 120 → result-fx 144: 패배 화면 — 검은 화면 + \"패\"\"배\"(아래 144 칸) + 플레이 타임 + 글자 버튼 2개")]
    [SerializeField] GameObject gameOverRoot;     // 패배 때만 켬(위 root 대신)
    [SerializeField] TMP_Text playTimeText;       // "플레이 타임 3:12"
    [SerializeField] Button gameOverRetry;
    [SerializeField] Button gameOverTitle;

    [Header("마우스 올림 강조 (title-menu 94, 일시정지 메뉴 60과 같음)")]
    [SerializeField] Color highlightText = new Color32(0xD9, 0xB4, 0x5A, 255);   // gold2
    [SerializeField] Color normalText = new Color32(0xA3, 0x9A, 0x8C, 255);      // cream0
    [SerializeField] Color dimButton = new Color(0.6f, 0.6f, 0.6f, 1f);          // 강조 안 된 버튼 그림(곱하는 색)

    [Header("result-fx 137: 승리 연출 — 전등이 깜빡이다 꺼지고, 화면이 어두워진 뒤 기록이 한 줄씩")]
    [SerializeField] SpriteRenderer[] lampLights;   // LampBeam·LampPool (투명도로 끔)
    [SerializeField] Light2D lampLight;              // Lamp/LampLight 스포트 조명 (세기로 끔)
    [SerializeField] RoomFlicker roomFlicker;        // 연출 동안 평소 전등 깜빡임을 쉼
    [SerializeField] ClownView clownView;            // 광대도 어둡게
    [SerializeField] int blinkCount = 3;             // 꺼지기 전 깜빡임 횟수
    [SerializeField] float blinkOff = 0.08f;         // 깜빡임 한 번: 꺼진 시간
    [SerializeField] float blinkOn = 0.12f;          //               켜진 시간
    [SerializeField] float afterLightsOut = 0.4f;    // 꺼진 뒤 어둠 속에서 기다림
    [SerializeField] float musicDuck = 0.35f;        // 음악을 이 비율까지 줄임
    [SerializeField] float musicFadeSeconds = 1f;
    [SerializeField] float darkenSeconds = 1.5f;     // 146: "생존"이 박힌 뒤 방이 단색(bg0)으로 덮이는 시간(143은 0.4초 반투명 막)
    [SerializeField] float lineSeconds = 0.3f;       // 줄 사이 간격(생존 → 플레이 타임 → 버튼)

    [Header("result-fx 143: 승리 에필로그 — 어둠 속 대사 → 불 켜짐·빈 자리 → 대사 → 최종 화면")]
    [SerializeField] EpilogueDialog epilogue;
    [SerializeField] AudioManager audioManager;      // 불 켜질 때 딸깍
    [SerializeField] Sprite shadowFace;              // 142: 얼굴에 검은 그늘이 드리운 광대(불 꺼지기 직전부터)
    [SerializeField] GameObject emptyChair;          // 142: 광대가 떠난 빈 의자(평소 꺼짐)
    [SerializeField] GameObject clownNose;           // 142: 테이블 위 빨간 코(평소 꺼짐)
    [SerializeField] RectTransform[] hideWhenGone;   // 광대가 떠나면 숨길 것: 광대 폰·말풍선
    [SerializeField, TextArea(1, 2)] string[] darkLines = { "……칼을 넘길 줄 아는군.", "이 자리는 이제 네 거다." };
    [SerializeField, TextArea(1, 2)] string[] lightLines = { "다음 손님이 오면… 네가 말해 줘." };
    [SerializeField] float seatPause = 0.8f;         // 불 켜진 뒤 빈 자리를 보는 시간
    [SerializeField] float afterLastLine = 0.6f;     // 마지막 대사 뒤 최종 화면까지

    [Header("result-fx 146: \"생존\"이 쾅 박힘 (Grilling 라운드 9)")]
    [SerializeField] UIManager ui;                   // 화면 흔들림
    [SerializeField] float slamSeconds = 0.12f;      // 2배 크기 → 원래 크기로 떨어지는 시간
    [SerializeField] float slamFromScale = 2f;
    [SerializeField] float slamShake = 2f;           // 피해 흔들림의 몇 배
    [SerializeField] float slamShakeSeconds = 0.25f;
    [SerializeField] Color slamFlashColor = new Color32(0xD9, 0xB4, 0x5A, 255);   // gold2 — 박히는 순간 한 프레임
    [SerializeField] float slamGap = 0.3f;           // 앞 글자가 박히고 다음 글자가 떨어지기 시작할 때까지
    Color titleColor;                                // 원래 글자색(Scene 값, 크림)

    [Header("result-fx 138: 패배 연출 — 광대 말풍선을 읽을 시간 → 화면이 멈춤 → 뚝 GAME OVER")]
    [SerializeField] float defeatHold = 2f;          // 피해 순간 뒤 광대 말풍선("하하." 등)이 떠 있는 시간
    [SerializeField] float freezeSeconds = 0.3f;     // 화면 전체가 멈춘 듯(timeScale 0) 있는 시간

    [Header("result-fx 144: 패배 에필로그 — 웃는 광대 → 뚝 검은 화면 대사 → \"패\"\"배\" 쾅 (라운드 10)")]
    [SerializeField] Sprite laughFace;               // 142: 몸을 숙여 입 벌려 웃는 광대(말풍선 2초 동안)
    [SerializeField, TextArea(1, 2)] string[] defeatLines = { "칼을 잡았군.", "……다음." };
    [SerializeField] float blackPause = 0.6f;        // 뚝 검은 화면이 된 뒤 첫 대사까지
    [SerializeField] TMP_Text[] defeatLetters;       // "패"·"배" 글자 칸 — 하나씩 박힘(146과 같은 방식)
    [SerializeField] Color defeatFlashColor = new Color32(0xE4, 0x6A, 0x58, 255);   // red4 — 박히는 순간 한 프레임
    Color defeatColor;                               // 원래 글자색(Scene 값, red3)
    bool defeatDark;                                 // 뚝 검은 화면이 된 뒤 = 패배 음악 먹먹함 시작

    // ── 149(Grilling Q49~Q56): 결과 화면 뒤에 방이 어둡게 남는다 ──
    [Header("149: 결과 화면 뒤 방")]
    [SerializeField] float roomDim = 0.35f;          // 방을 덮는 막의 투명도(승리·패배 같음, Q50). 163: 방이 어두워져 0.6 → 0.35
    [SerializeField] GameObject[] hideOnResult;      // 결과 화면에서 숨길 것: 잔고 전광판·폰·라운드 글자·단말기 등(Q56)
    [SerializeField] Color defeatGlowDark = new Color32(0x1E, 0x06, 0x06, 255);   // bg1 — 붉은 빛이 가장 약할 때
    [SerializeField] Color defeatGlowBright = new Color32(0x4E, 0x1A, 0x19, 255); // red0 — 가장 밝을 때
    [SerializeField] float defeatGlowSeconds = 4f;   // 붉은 빛이 한 번 밝아졌다 어두워지는 시간(숨 쉬듯)
    [SerializeField] float defeatLaughEvery = 0.4f;  // 150 뒤: 패배 화면 웃음 들썩임 간격. ClownView bobSeconds(0.4)와 같게 = 쉬지 않고 계속 위아래(사용자 "계속 위아래로")
    float nextDefeatLaugh;

    // ── 150(Grilling Q57~Q62): 더 화려하게 — 박힘 번쩍, 금화·캔들 비, 시세 선 폭락 ──
    [Header("150: 번쩍·쏟아짐·폭락")]
    [SerializeField] ResultFx victoryFx;             // 승리 화면: 금화 비 + "생존" 빛 지나감
    [SerializeField] ResultFx defeatFx;              // 패배 화면: 캔들 비 + "패배" 글리치
    [SerializeField] ChartLinesView chart;           // 뒤 벽 시세 선
    [SerializeField] float crashDots = -120f;        // 폭락 깊이(바닥까지 — 선은 영역 안에서 멈춤)
    [SerializeField] float crashSeconds = 1.2f;
    Image defeatBackground;    // 패배 화면 바탕 막(GameOverScreen 자체 Image)
    Color defeatBackgroundColor;   // 처음 색(되돌릴 값)
    float defeatReveal = -1f;  // -1 = 꺼짐, 0 = 검정 그대로, 1 = 붉은 빛 속 방이 다 드러남
    CanvasGroup[] hideGroups;  // hideOnResult 중 UI(투명도로 숨김)
    bool[] hideWasActive;      // hideOnResult 중 월드 그림(끄기 전 켜져 있었나)
    bool hudHidden;

    float[] lampAlpha;       // 처음 투명도(되돌릴 값)
    float lampIntensity;     // 처음 조명 세기
    bool revealed;           // 결과 화면을 보여도 되나(승리는 연출 뒤에 true)
    bool wasShowing;         // 지난 Refresh 때 결과 화면이 보였나
    CanvasGroup[] goneGroups;   // 143: hideWhenGone을 투명하게 만드는 칸(실행 중에만 붙임)
    Coroutine musicFade;
    GameObject[] lineObjects;   // 차례로 나타날 것들
    int[] lineOf;               // 각 물체가 몇 번째 줄에 나오나
    GameObject[] defeatObjects; // 144: 패배 화면에서 차례로 나타날 것들(같은 줄 번호 규칙)
    int[] defeatLineOf;
    const int LineCount = 3;

    Camera uiCamera;
    Button[] buttons;      // 지금 화면의 버튼(0 = 다시하기, 1 = 타이틀) — 승리 화면 것 또는 패배 화면 것
    TMP_Text[] labels;
    string[] labelTexts;
    int highlighted = -1;
    bool wasOver;          // 지난 Refresh 때 결과 화면이 켜져 있었나
    bool wasSurvived;      // 120: 켜질 때 어느 화면(버튼 묶음)이었나
    bool wasEnding;        // qa 151: 지난 Refresh 때 연출 중이었나
    float shownAt;         // 125 B: 결과 화면이 켜진 시각
    [SerializeField] float keyDelay = 0.4f;   // 125 B: 마지막 행동의 Space를 연타하다 바로 다시하기가 눌리지 않게

    void Awake()
    {
        retryButton.onClick.AddListener(Retry);   // polish-fx 130: 어두워짐 → 다시 시작 → 밝아짐
        titleButton.onClick.AddListener(ToTitle);
        if (gameOverRetry != null) gameOverRetry.onClick.AddListener(Retry);   // 120 / polish-fx 130
        if (gameOverTitle != null) gameOverTitle.onClick.AddListener(ToTitle);
        Canvas canvas = GetComponentInParent<Canvas>();
        uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        UseButtons(retryButton, titleButton);

        // 137: 되돌릴 전등 값을 처음에 기억(평소 깜빡임 도중에 재면 틀린 값이 되므로 시작 때)
        lampAlpha = new float[lampLights.Length];
        for (int i = 0; i < lampLights.Length; i++) lampAlpha[i] = lampLights[i] != null ? lampLights[i].color.a : 1f;
        lampIntensity = lampLight != null ? lampLight.intensity : 1f;
        // 143: 0 생존 / 1 플레이 타임 / 2 버튼
        // 146: 글자 칸들(0줄) + 플레이 타임 + 버튼. 144: 패배 화면도 같은 규칙
        BuildLines(titleLetters, statsText, retryButton, titleButton, out lineObjects, out lineOf);
        BuildLines(defeatLetters, playTimeText, gameOverRetry, gameOverTitle, out defeatObjects, out defeatLineOf);
        if (gameOverRoot != null)
        {
            defeatBackground = gameOverRoot.GetComponent<Image>();
            if (defeatBackground != null) defeatBackgroundColor = defeatBackground.color;
        }
        // 149: UI는 CanvasGroup 투명도로(다른 스크립트가 켜고 꺼도 안 보이게), 월드 그림은 물체를 끔
        hideGroups = new CanvasGroup[hideOnResult.Length];
        hideWasActive = new bool[hideOnResult.Length];
        for (int i = 0; i < hideOnResult.Length; i++)
        {
            if (hideOnResult[i] == null || !(hideOnResult[i].transform is RectTransform)) continue;
            hideGroups[i] = hideOnResult[i].GetComponent<CanvasGroup>();
            if (hideGroups[i] == null) hideGroups[i] = hideOnResult[i].AddComponent<CanvasGroup>();
        }
        titleColor = titleLetters[0].color;
        defeatColor = defeatLetters.Length > 0 ? defeatLetters[0].color : Color.white;
        goneGroups = new CanvasGroup[hideWhenGone.Length];
        for (int i = 0; i < hideWhenGone.Length; i++)
        {
            goneGroups[i] = hideWhenGone[i].GetComponent<CanvasGroup>();
            if (goneGroups[i] == null) goneGroups[i] = hideWhenGone[i].gameObject.AddComponent<CanvasGroup>();
        }
    }

    // ── polish-fx 130(사용자 "다시하기 했을 때도 화면전환 자연스럽게"): 게임 시작과 같은 흐름 ──
    // 0.5초 어두워짐(타이틀 → 게임과 같음) → 어두운 동안 처음부터 다시 → 1초 밝아짐(시작 스토리·튜토리얼과 같음) → 그때 덱 공개 연출
    [Header("polish-fx 130: 다시하기 화면 전환")]
    [SerializeField] float retryFadeOut = 0.5f;
    [SerializeField] float retryFadeIn = 1f;
    Image retryCover;
    bool retrying;   // 전환 중 = 다시 눌러도 한 번만

    // qa 151: 연출 중이거나 막 끝났으면(keyDelay) 버튼을 받지 않음 — 건너뛰려던 더블클릭·연타가 바로 다시하기가 되지 않게
    bool TooEarly => game == null || game.IsEnding || Time.unscaledTime - shownAt < keyDelay;

    void ToTitle()
    {
        if (!TooEarly) game.GoToTitle();
    }

    void Retry()
    {
        if (TooEarly) return;
        if (retrying || game == null || !game.IsGameOver) return;
        StartCoroutine(RetryRoutine());
    }

    IEnumerator RetryRoutine()
    {
        retrying = true;
        if (retryCover == null) retryCover = ScreenFade.CreateCover(GetComponentInParent<Canvas>(), "RetryFade");
        yield return ScreenFade.Fade(retryCover, 0f, 1f, retryFadeOut);
        game.BeginIntro();   // 밝아지는 동안 덱 공개 연출·입력을 미룸(시작 스토리 중과 같은 상태)
        game.Restart();
        yield return ScreenFade.Fade(retryCover, 1f, 0f, retryFadeIn);
        game.EndIntro();     // 다 밝아진 뒤 한 판 시간을 재기 시작하고 덱 공개 연출 시작
        retrying = false;
    }

    // 120: 강조할 버튼 묶음을 고름(승리 화면 / 패배 화면). 글자 원문은 처음 한 번 기억(▶를 붙였다 떼려고)
    void UseButtons(Button retry, Button title)
    {
        buttons = new[] { retry, title };
        labels = new TMP_Text[buttons.Length];
        labelTexts = new string[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            labels[i] = buttons[i].GetComponentInChildren<TMP_Text>(true);
            labelTexts[i] = labels[i] != null ? labels[i].text.Replace("▶ ", "") : "";
        }
    }

    // 94: 결과 화면이 켜져 있는 동안 마우스를 올린 버튼을 강조. 버튼 밖으로 나가면 마지막 강조를 그대로 둠(일시정지와 같음)
    // input-consistency 125 B: 키보드도 일시정지·타이틀 메뉴와 같게 — ↑↓·←→(W/S/A/D)로 고르고 Space·Enter로 결정
    void Update()
    {
        UpdateDefeatGlow();
        UpdateDefeatLaugh();
        if (game == null || !game.IsGameOver || game.IsTutorial || buttons == null || retrying) return;   // 130: 전환 중엔 키 무시
        if (!revealed || game.IsEnding) return;   // 137: 연출 중엔 Space가 건너뛰기(GameManager) — 여기서 다시하기로 받지 않음
        Keyboard kb = Keyboard.current;
        if (kb != null && highlighted >= 0 && Time.unscaledTime - shownAt >= keyDelay)
        {
            bool prev = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            bool next = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            if (prev) SetHighlight((highlighted - 1 + buttons.Length) % buttons.Length);
            else if (next) SetHighlight((highlighted + 1) % buttons.Length);
            else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                buttons[highlighted].onClick.Invoke();   // 클릭과 같은 일(다시하기 → Restart, 타이틀 → GoToTitle)
                return;
            }
        }
        if (Mouse.current == null) return;
        Vector2 pos = Mouse.current.position.ReadValue();
        for (int i = 0; i < buttons.Length; i++)
            if (i != highlighted && IsOver(buttons[i], pos)) SetHighlight(i);
    }

    // 고른 버튼은 금색 글 + "▶ " + 원래 밝기, 나머지는 흐린 글 + 어두운 그림
    void SetHighlight(int index)
    {
        highlighted = index;
        for (int i = 0; i < buttons.Length; i++)
        {
            bool on = i == index;
            if (labels[i] != null)
            {
                labels[i].text = (on ? "▶ " : "") + labelTexts[i];
                labels[i].color = on ? highlightText : normalText;
            }
            // 120: 그림 있는 버튼(승리 화면)만 밝기를 바꿈 — 패배 화면의 글자 버튼은 투명한 클릭 칸이라 색을 칠하면 흰 사각형이 됨
            if (buttons[i].targetGraphic is Image g && g.sprite != null) g.color = on ? Color.white : dimButton;
        }
    }

    bool IsOver(Button button, Vector2 screenPos) =>
        button != null && button.isActiveAndEnabled &&
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, screenPos, uiCamera);

    public void Refresh(GameManager game)
    {
        bool over = game.IsGameOver && !game.IsTutorial;   // tutorial 97: 튜토리얼 끝은 결과 화면 대신 광대 대사
        bool survived = over && game.IsFinalVictory;
        // gameover 120(사용자 "게임 오버 창… 최대한 간소화, 플레이 타임은 넣고" → 패배만): 패배는 간소화 화면, 승리는 원래 화면
        bool simple = over && !survived && gameOverRoot != null;
        // polish-fx 129: 패배(파산)면 배경음악에 울림·먹먹함, 아니면(승리·다시하기) 원래대로. 승리 화면은 그대로
        // 138: 패배 음악 먹먹함은 GAME OVER가 실제로 켜질 때부터(연출 중엔 아직 아님)
        // 144: 이제는 뚝 검은 화면이 된 순간부터(defeatDark)
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDefeat(over && !survived && (revealed || defeatDark));

        // 137: 끝난 순간 / 다시 시작한 순간을 먼저 기억해 둔다(아래 연출 시작이 Refresh를 다시 불러도 두 번 시작하지 않게)
        bool justOver = over && !wasOver;
        bool justReset = !over && wasOver;
        wasOver = over;
        if (justReset) RestoreRoom();
        if (justOver)
        {
            revealed = false;   // 137·138: 승리·패배 모두 연출이 끝나야 결과 화면을 보여 줌
            StartCoroutine(survived ? VictoryRoutine() : DefeatRoutine());
        }

        bool showing = over && revealed;
        root.SetActive(showing && !simple);
        if (gameOverRoot != null) gameOverRoot.SetActive(showing && simple);
        if (showing && (!wasShowing || survived != wasSurvived))
        {
            if (simple) UseButtons(gameOverRetry, gameOverTitle);
            else UseButtons(retryButton, titleButton);
            SetHighlight(0);   // 94: 막 켜졌을 때는 "다시하기" 강조
            shownAt = Time.unscaledTime;   // 125 B: 켜진 직후 키 입력은 잠깐 무시
        }
        if (wasEnding && !game.IsEnding) shownAt = Time.unscaledTime;   // qa 151: 연출이 끝난 순간부터 다시 셈
        wasEnding = game.IsEnding;
        wasShowing = showing;
        wasSurvived = survived;
        if (!showing) return;

        if (simple)
        {
            playTimeText.text = $"플레이 타임 {Clock(game.PlaySeconds)}";
            return;
        }

        // 143: 승리 최종 화면은 "생존"(Scene 글자 그대로) + 플레이 타임만
        statsText.text = $"플레이 타임 {Clock(game.PlaySeconds)}";
    }

    // ── 137 + 143: 승리 연출과 에필로그. 각 단계는 건너뛰기(SkipRequested)를 보면 바로 끝나고, 마지막에 최종 모습으로 맞춘다 ──
    IEnumerator VictoryRoutine()
    {
        game.BeginEnding();
        if (roomFlicker != null)
        {
            roomFlicker.StopAllCoroutines();   // 평소 깜빡임이 도중에 전등을 다시 켜지 않게
            roomFlicker.enabled = false;
        }
        if (clownView != null) clownView.SetFace(shadowFace);   // 143: 불이 꺼지기 직전부터 얼굴에 검은 그늘

        // ① 전등이 깜빡이다 꺼짐 + 음악 줄어듦 (137)
        for (int i = 0; i < blinkCount && !game.SkipRequested; i++)
        {
            SetLamp(0f);
            yield return Wait(blinkOff);
            SetLamp(1f);
            yield return Wait(blinkOn);
        }
        LightsOut();
        musicFade = StartCoroutine(FadeMusic());
        yield return Wait(afterLightsOut);

        // ② 어둠 속 대사 2줄
        yield return epilogue.Say(darkLines, () => game.SkipRequested);

        // ③ 딸깍 — 불이 켜지면 광대는 떠나고 빈 의자와 빨간 코만
        if (!game.SkipRequested) audioManager.PlayClick();
        ClownGone();
        yield return Wait(seatPause);

        // ④ 빈 자리에서 대사 1줄(목소리만 남음)
        yield return epilogue.Say(lightLines, () => game.SkipRequested);
        yield return Wait(afterLastLine);

        // ⑤ 146: "생존"이 빈 자리 위에 쾅 박힘 → 방이 서서히 단색 → 플레이 타임 → 버튼
        revealed = true;
        Refresh(game);
        SetLines(0);
        SetBackgroundAlpha(0f);
        if (!game.SkipRequested) yield return Slam(titleLetters, slamFlashColor, titleColor, victoryFx);
        // 150: 금화가 쏟아짐(짤랑)
        if (!game.SkipRequested)
        {
            if (victoryFx != null) victoryFx.Begin(true);
            audioManager.PlayCoins();
        }
        // 149: 단색이 아니라 roomDim까지만 — 불 켜진 방·빈 의자·코가 뒤에 남음(Q37 뒤집음)
        for (float t = 0f; t < darkenSeconds && !game.SkipRequested; t += Time.deltaTime)
        {
            SetBackgroundAlpha(roomDim * t / darkenSeconds);
            yield return null;
        }
        for (int n = 2; n <= LineCount && !game.SkipRequested; n++)
        {
            SetLines(n);
            yield return Wait(lineSeconds);
        }

        // 끝(건너뛰기 포함): 최종 모습으로 — 건너뛰었으면 소리·흔들림 없이(Q40)
        epilogue.Hide();
        ClownGone();
        ResetTitle();
        SetBackgroundAlpha(roomDim);
        if (victoryFx != null) victoryFx.Begin(false);   // 150: 건너뛰었으면 여기서 잔잔한 것만
        SetLines(LineCount);
        game.EndEnding();
    }

    // 146: 글자마다 2배 크기에서 원래 크기로 점점 빠르게 떨어져(튕김 없음) 멈추는 순간 쾅 + 흔들림 + 한 프레임 밝은 색.
    // 사용자 "두 글자니까 한 글자씩" → "생" 쾅, slamGap 뒤 "존" 쾅. 144: 패배 "패"·"배"도 같은 함수(색만 다름)
    IEnumerator Slam(TMP_Text[] letters, Color flash, Color baseColor, ResultFx fx)
    {
        foreach (TMP_Text letter in letters) letter.gameObject.SetActive(false);
        for (int i = 0; i < letters.Length && !game.SkipRequested; i++)
        {
            if (i > 0) yield return Wait(slamGap);
            yield return SlamLetter(letters[i], i, flash, baseColor, fx);
        }
    }

    IEnumerator SlamLetter(TMP_Text letter, int index, Color flash, Color baseColor, ResultFx fx)
    {
        RectTransform rt = letter.rectTransform;
        letter.gameObject.SetActive(true);
        for (float t = 0f; t < slamSeconds && !game.SkipRequested; t += Time.unscaledDeltaTime)
        {
            float k = t / slamSeconds;
            rt.localScale = Vector3.one * Mathf.Lerp(slamFromScale, 1f, k * k);   // k²: 처음엔 천천히, 끝에 빠르게 = 떨어지는 느낌
            yield return null;
        }
        rt.localScale = Vector3.one;
        if (game.SkipRequested) yield break;
        audioManager.PlaySlam(index);       // 글자마다 다른 소리
        if (ui != null) ui.ShakeScreen(slamShake, slamShakeSeconds);
        if (fx != null) fx.Flash();         // 150: 화면 전체 0.1초 번쩍
        letter.color = flash;
        yield return null;                 // 한 프레임
        letter.color = baseColor;
    }

    // 건너뛰기·다시하기 뒤 글자 크기·색을 원래대로(승리·패배 모두)
    void ResetTitle()
    {
        ResetLetters(titleLetters, titleColor);
        ResetLetters(defeatLetters, defeatColor);
    }

    static void ResetLetters(TMP_Text[] letters, Color color)
    {
        foreach (TMP_Text letter in letters)
        {
            letter.rectTransform.localScale = Vector3.one;
            letter.color = color;
        }
    }

    // 143: 전등 원래대로, 광대(그림·폰·말풍선) 숨김, 빈 의자·코 보임
    void ClownGone()
    {
        SetLamp(1f);
        if (clownView != null) clownView.SetHidden(true);
        foreach (CanvasGroup g in goneGroups) { g.alpha = 0f; g.blocksRaycasts = false; }
        emptyChair.SetActive(true);
        clownNose.SetActive(true);
        HideHud(true);   // 149: 방·의자·테이블만 남김
    }

    // 149(Q56): 결과 화면에서는 잔고 전광판·폰·라운드 글자·단말기를 숨김. false = 원래대로(월드 그림은 끄기 전 상태로)
    void HideHud(bool hide)
    {
        if (hide == hudHidden) return;
        hudHidden = hide;
        for (int i = 0; i < hideOnResult.Length; i++)
        {
            if (hideOnResult[i] == null) continue;
            if (hideGroups[i] != null)
            {
                hideGroups[i].alpha = hide ? 0f : 1f;
                hideGroups[i].blocksRaycasts = !hide;
            }
            else if (hide)
            {
                hideWasActive[i] = hideOnResult[i].activeSelf;
                hideOnResult[i].SetActive(false);
            }
            else hideOnResult[i].SetActive(hideWasActive[i]);
        }
    }

    // 150 뒤(사용자 "패배했을 때 광대가 계속 웃게"): 붉은 빛 속 방이 드러나기 시작한 뒤부터 defeatLaughEvery마다 웃음 동작.
    // Laugh()는 웃는 얼굴 + 위아래 두 번 들썩임이고, 판이 끝난 뒤엔 얼굴을 평소로 돌리지 않으므로 계속 웃는 얼굴로 남음
    void UpdateDefeatLaugh()
    {
        if (defeatReveal <= 0f || clownView == null) return;
        if (Time.time < nextDefeatLaugh) return;
        clownView.Laugh();
        nextDefeatLaugh = Time.time + defeatLaughEvery;
    }

    // 149(Q52~Q54): 패배 최종 화면 — 검은 막이 붉은 빛으로 바뀌며 roomDim까지 걷힘, 그 뒤 붉은 빛이 숨 쉬듯 밝아졌다 어두워짐
    void UpdateDefeatGlow()
    {
        if (defeatBackground == null || defeatReveal < 0f) return;
        float pulse = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Time.time / defeatGlowSeconds);   // 0 → 1 → 0
        Color glow = Color.Lerp(defeatGlowDark, defeatGlowBright, pulse);
        glow.a = roomDim;
        defeatBackground.color = Color.Lerp(Color.black, glow, defeatReveal);
    }

    void SetBackgroundAlpha(float a)
    {
        Color c = background.color;
        c.a = a;
        background.color = c;
    }

    // ── 138: 패배 연출. 피해 순간의 흔들림·붉은 깜빡임·광대 말풍선은 판정에서 이미 나옴 → 읽을 시간 → 멈춤 → 뚝 ──
    // 144(라운드 10): 뚝 → 검은 화면 대사 2줄 → "패"·"배" 쾅 → 플레이 타임 → 버튼. 배경은 끝까지 검정(Q46)
    // 149(Q52): 이제 "패배"가 박힌 뒤 검정이 붉은 빛 속 방으로 걷힘(Q46 뒤집음)
    IEnumerator DefeatRoutine()
    {
        game.BeginEnding();
        if (clownView != null && laughFace != null) clownView.SetFace(laughFace);   // 142: 몸을 숙여 웃는 광대
        yield return Wait(defeatHold);

        // 화면 전체를 멈춘 듯: 시간 0 → 광대 숨쉬기·시세 선·말풍선이 그대로 굳음(소리는 계속)
        if (!game.SkipRequested)
        {
            Time.timeScale = 0f;
            yield return Wait(freezeSeconds);
            Time.timeScale = 1f;
        }
        Time.timeScale = 1f;

        // ① 뚝 — 페이드 없이 검은 화면, 이때부터 패배 음악 먹먹함
        epilogue.SetBlack(true);
        defeatDark = true;
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDefeat(true);
        // 149: 검은 화면 뒤에서 방을 미리 바꿔 둠 — 전등 꺼짐, 광대는 평소 얼굴(숨쉬기·깜빡임), 판 위 물건 숨김(Q53·Q56)
        if (roomFlicker != null)
        {
            roomFlicker.StopAllCoroutines();
            roomFlicker.enabled = false;
        }
        LightsOut();
        // 150 뒤(사용자 "패배했을 때 광대가 계속 웃게"): 평소 얼굴로 돌리지 않고 웃는 얼굴 그대로(Q55 뒤집음). 들썩임은 Update
        if (clownView != null && laughFace != null) clownView.SetFace(laughFace);
        HideHud(true);
        defeatReveal = 0f;
        yield return Wait(blackPause);

        // ② 검은 화면 대사 2줄(143과 같은 글 상자·목소리·자동 넘김)
        yield return epilogue.Say(defeatLines, () => game.SkipRequested);
        yield return Wait(afterLastLine);

        // ③ 패배 화면(검은 배경)을 켜고 "패"·"배"가 쾅 → 플레이 타임 → 버튼
        revealed = true;
        Refresh(game);
        SetDefeatLines(0);
        epilogue.Hide();   // 대사 상자·검은 막을 치움 — 뒤의 패배 화면도 검정이라 이어 보임
        if (!game.SkipRequested) yield return Slam(defeatLetters, defeatFlashColor, defeatColor, defeatFx);
        // 150: 시세 선이 곤두박질("우웅") + 빨간 캔들 비
        if (!game.SkipRequested)
        {
            if (chart != null) chart.Crash(crashDots, crashSeconds);
            if (defeatFx != null) defeatFx.Begin(true);
            audioManager.PlayCrash();
        }
        // 149(Q52): "패배"가 박힌 뒤 darkenSeconds 동안 붉은 빛 속 방이 천천히 드러남
        for (float t = 0f; t < darkenSeconds && !game.SkipRequested; t += Time.deltaTime)
        {
            defeatReveal = t / darkenSeconds;
            yield return null;
        }
        for (int n = 2; n <= LineCount && !game.SkipRequested; n++)
        {
            yield return Wait(lineSeconds);
            SetDefeatLines(n);   // 2 = 글자 + 플레이 타임, 3 = 버튼까지
        }

        // 끝(건너뛰기 포함): 최종 모습으로 — 건너뛰었으면 소리·흔들림 없이
        epilogue.Hide();
        ResetTitle();
        defeatReveal = 1f;   // 149
        if (chart != null) chart.Crash(crashDots, crashSeconds);   // 150: 건너뛰었어도 최종 모습은 폭락한 선(소리 없이)
        if (defeatFx != null) defeatFx.Begin(false);
        SetDefeatLines(LineCount);
        game.EndEnding();   // 안에서 화면 갱신
    }

    // 143·146·144: 글자 칸들(0줄) + 플레이 타임(1줄) + 버튼 2개(2줄)
    static void BuildLines(TMP_Text[] letters, TMP_Text stats, Button retry, Button title, out GameObject[] objs, out int[] lines)
    {
        var o = new System.Collections.Generic.List<GameObject>();
        var l = new System.Collections.Generic.List<int>();
        foreach (TMP_Text letter in letters) { o.Add(letter.gameObject); l.Add(0); }
        if (stats != null) { o.Add(stats.gameObject); l.Add(1); }
        if (retry != null) { o.Add(retry.gameObject); l.Add(2); }
        if (title != null) { o.Add(title.gameObject); l.Add(2); }
        objs = o.ToArray();
        lines = l.ToArray();
    }

    // seconds만큼 기다림. 건너뛰기를 누르면 바로 끝. 138: 멈춤(timeScale 0) 중에도 흐르게 unscaled 시간
    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !game.SkipRequested; t += Time.unscaledDeltaTime) yield return null;
    }

    // 음악을 1 → musicDuck로 서서히(건너뛰어도 이건 끝까지 — 짧고 소리라 어색하지 않음)
    IEnumerator FadeMusic()
    {
        for (float t = 0f; t < musicFadeSeconds; t += Time.deltaTime)
        {
            if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDuck(Mathf.Lerp(1f, musicDuck, t / musicFadeSeconds));
            yield return null;
        }
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDuck(musicDuck);
        musicFade = null;
    }

    // 전등 밝기: 1 = 처음 그대로, 0 = 꺼짐
    void SetLamp(float mul)
    {
        for (int i = 0; i < lampLights.Length; i++)
        {
            if (lampLights[i] == null) continue;
            Color c = lampLights[i].color;
            c.a = lampAlpha[i] * mul;
            lampLights[i].color = c;
        }
        if (lampLight != null) lampLight.intensity = lampIntensity * mul;
    }

    void LightsOut()
    {
        SetLamp(0f);
        if (clownView != null) clownView.SetLightsOut(true);
    }

    // n번째 줄까지 보이게(0이면 모두 숨김)
    void SetLines(int n) => ShowLines(lineObjects, lineOf, n);
    void SetDefeatLines(int n) => ShowLines(defeatObjects, defeatLineOf, n);   // 144

    static void ShowLines(GameObject[] objs, int[] lines, int n)
    {
        for (int i = 0; i < objs.Length; i++) objs[i].SetActive(lines[i] < n);
    }

    // 다시하기: 전등·광대·음악·평소 깜빡임을 원래대로 (143: 광대 얼굴·폰·말풍선 다시 보임, 의자·코·대사 숨김)
    void RestoreRoom()
    {
        if (musicFade != null) { StopCoroutine(musicFade); musicFade = null; }
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDuck(1f);
        SetLamp(1f);
        if (clownView != null)
        {
            clownView.SetLightsOut(false);
            clownView.SetFace(null);      // 143: 평소 얼굴
            clownView.SetHidden(false);   // 143: 광대가 돌아옴
        }
        foreach (CanvasGroup g in goneGroups) { g.alpha = 1f; g.blocksRaycasts = true; }
        emptyChair.SetActive(false);
        clownNose.SetActive(false);
        epilogue.Hide();
        ResetTitle();   // 146
        if (roomFlicker != null) roomFlicker.enabled = true;
        revealed = false;
        defeatDark = false;   // 144
        HideHud(false);       // 149
        if (victoryFx != null) victoryFx.Stop();   // 150
        if (defeatFx != null) defeatFx.Stop();
        if (chart != null) chart.Release();
        defeatReveal = -1f;
        if (defeatBackground != null) defeatBackground.color = defeatBackgroundColor;
    }

    // 초 → "3:12"  (:00 = 두 자리로 채움)
    static string Clock(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60}:{total % 60:00}";
    }
}
