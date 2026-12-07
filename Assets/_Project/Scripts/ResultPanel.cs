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

    [Header("그림 (파산 / 생존)")]
    [SerializeField] Image background;
    [SerializeField] Image box;
    [SerializeField] Image clown;
    [SerializeField] Sprite backgroundBankrupt;
    [SerializeField] Sprite backgroundSurvive;
    [SerializeField] Sprite boxBankrupt;
    [SerializeField] Sprite boxSurvive;
    [SerializeField] Sprite clownIdle;
    [SerializeField] Sprite clownDark;            // 생존: 조명이 꺼져 어둡게 남은 광대

    [Header("글자")]
    [SerializeField] TMP_Text titleText;          // 파산 / 생존
    [SerializeField] TMP_Text reasonText;         // 잔고가 0이 되었다
    [SerializeField] TMP_Text causeLabel;         // 원인 / 결정타
    [SerializeField] TMP_Text causeText;          // R2, 광대 매도, 하락, 피해 3 (레버리지 2)
    [SerializeField] TMP_Text statsText;          // 도달 라운드·최대 레버리지·아이템 사용·시간
    [SerializeField] Color bankruptColor = new Color32(0xA3, 0x28, 0x2B, 255);   // 팔레트 red2
    [SerializeField] Color surviveColor = new Color32(0xCD, 0xC4, 0xB6, 255);    // 팔레트 cream
    [SerializeField] Color causeBankruptColor = new Color32(0xC4, 0x3A, 0x3A, 255); // 팔레트 red3

    [Header("버튼")]
    [SerializeField] Button retryButton;
    [SerializeField] Button titleButton;          // TitleScene으로 (Ticket 29)

    [Header("gameover 120: 패배 화면(간소화) — 검은 화면 + GAME OVER + 플레이 타임 + 글자 버튼 2개. 승리는 위 화면 그대로")]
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
    [SerializeField] float darkenSeconds = 0.4f;     // 화면이 검게
    [SerializeField] float brightenSeconds = 0.3f;   // 생존 화면이 밝아짐
    [SerializeField] float lineSeconds = 0.3f;       // 줄 사이 간격(생존 → 이유 → 결정타 → 기록 → 버튼)

    [Header("result-fx 138: 패배 연출 — 광대 말풍선을 읽을 시간 → 화면이 멈춤 → 뚝 GAME OVER")]
    [SerializeField] float defeatHold = 2f;          // 피해 순간 뒤 광대 말풍선("하하." 등)이 떠 있는 시간
    [SerializeField] float freezeSeconds = 0.3f;     // 화면 전체가 멈춘 듯(timeScale 0) 있는 시간

    float[] lampAlpha;       // 처음 투명도(되돌릴 값)
    float lampIntensity;     // 처음 조명 세기
    bool revealed;           // 결과 화면을 보여도 되나(승리는 연출 뒤에 true)
    bool wasShowing;         // 지난 Refresh 때 결과 화면이 보였나
    Image endCover;          // 화면을 검게 덮는 판
    Coroutine musicFade;
    GameObject[] lineObjects;   // 차례로 나타날 것들
    int[] lineOf;               // 각 물체가 몇 번째 줄에 나오나
    const int LineCount = 5;

    Camera uiCamera;
    Button[] buttons;      // 지금 화면의 버튼(0 = 다시하기, 1 = 타이틀) — 승리 화면 것 또는 패배 화면 것
    TMP_Text[] labels;
    string[] labelTexts;
    int highlighted = -1;
    bool wasOver;          // 지난 Refresh 때 결과 화면이 켜져 있었나
    bool wasSurvived;      // 120: 켜질 때 어느 화면(버튼 묶음)이었나
    float shownAt;         // 125 B: 결과 화면이 켜진 시각
    [SerializeField] float keyDelay = 0.4f;   // 125 B: 마지막 행동의 Space를 연타하다 바로 다시하기가 눌리지 않게

    void Awake()
    {
        retryButton.onClick.AddListener(Retry);   // polish-fx 130: 어두워짐 → 다시 시작 → 밝아짐
        titleButton.onClick.AddListener(() => game.GoToTitle());
        if (gameOverRetry != null) gameOverRetry.onClick.AddListener(Retry);   // 120 / polish-fx 130
        if (gameOverTitle != null) gameOverTitle.onClick.AddListener(() => game.GoToTitle());
        Canvas canvas = GetComponentInParent<Canvas>();
        uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        UseButtons(retryButton, titleButton);

        // 137: 되돌릴 전등 값을 처음에 기억(평소 깜빡임 도중에 재면 틀린 값이 되므로 시작 때)
        lampAlpha = new float[lampLights.Length];
        for (int i = 0; i < lampLights.Length; i++) lampAlpha[i] = lampLights[i] != null ? lampLights[i].color.a : 1f;
        lampIntensity = lampLight != null ? lampLight.intensity : 1f;
        // 137: 0 생존 / 1 이유 / 2 결정타(이름표+내용) / 3 기록 / 4 버튼
        lineObjects = new[] { titleText.gameObject, reasonText.gameObject, causeLabel.gameObject, causeText.gameObject,
                              statsText.gameObject, retryButton.gameObject, titleButton.gameObject };
        lineOf = new[] { 0, 1, 2, 2, 3, 4, 4 };
    }

    // ── polish-fx 130(사용자 "다시하기 했을 때도 화면전환 자연스럽게"): 게임 시작과 같은 흐름 ──
    // 0.5초 어두워짐(타이틀 → 게임과 같음) → 어두운 동안 처음부터 다시 → 1초 밝아짐(시작 스토리·튜토리얼과 같음) → 그때 덱 공개 연출
    [Header("polish-fx 130: 다시하기 화면 전환")]
    [SerializeField] float retryFadeOut = 0.5f;
    [SerializeField] float retryFadeIn = 1f;
    Image retryCover;
    bool retrying;   // 전환 중 = 다시 눌러도 한 번만

    void Retry()
    {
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
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDefeat(over && !survived && revealed);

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
        wasShowing = showing;
        wasSurvived = survived;
        if (!showing) return;

        if (simple)
        {
            playTimeText.text = $"플레이 타임 {Clock(game.PlaySeconds)}";
            return;
        }

        background.sprite = survived ? backgroundSurvive : backgroundBankrupt;
        box.sprite = survived ? boxSurvive : boxBankrupt;
        clown.sprite = survived ? clownDark : clownIdle;

        titleText.text = survived ? "생존" : "파산";
        titleText.color = survived ? surviveColor : bankruptColor;
        reasonText.text = survived ? "광대의 잔고가 0이 되었다" : "내 잔고가 0이 되었다";
        causeLabel.text = survived ? "결정타" : "원인";
        causeText.text = game.LastDamage;
        causeText.color = survived ? surviveColor : causeBankruptColor;

        // 생존 = 모든 라운드 클리어, 파산 = 쓰러진 라운드
        string reach = survived
            ? $"클리어 {game.RoundCount}/{game.RoundCount}"
            : $"도달 라운드 {game.RoundNumber}/{game.RoundCount}";
        statsText.text = $"{reach}   최대 레버리지 {game.MaxLeverage}\n" +
                         $"아이템 사용 {game.ItemUses}회   시간 {Clock(game.PlaySeconds)}";
    }

    // ── 137: 승리 연출. 각 단계는 건너뛰기(SkipRequested)를 보면 바로 끝나고, 마지막에 최종 모습으로 맞춘다 ──
    IEnumerator VictoryRoutine()
    {
        game.BeginEnding();
        if (roomFlicker != null)
        {
            roomFlicker.StopAllCoroutines();   // 평소 깜빡임이 도중에 전등을 다시 켜지 않게
            roomFlicker.enabled = false;
        }

        // ① 전등이 깜빡이다 꺼짐 + 광대 어두워짐 + 음악 줄어듦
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

        // ② 화면이 검게
        if (endCover == null) endCover = ScreenFade.CreateCover(GetComponentInParent<Canvas>(), "EndFade");
        yield return FadeCover(0f, 1f, darkenSeconds);

        // ③ 생존 화면을 켜고(글·버튼은 숨김) 밝게
        revealed = true;
        Refresh(game);
        SetLines(0);
        yield return FadeCover(1f, 0f, brightenSeconds);

        // ④ 한 줄씩
        for (int n = 1; n <= LineCount && !game.SkipRequested; n++)
        {
            SetLines(n);
            yield return Wait(lineSeconds);
        }

        // 끝(건너뛰기 포함): 최종 모습으로
        LightsOut();
        HideCover();
        SetLines(LineCount);
        game.EndEnding();
    }

    // ── 138: 패배 연출. 피해 순간의 흔들림·붉은 깜빡임·광대 말풍선은 판정에서 이미 나옴 → 읽을 시간 → 멈춤 → 뚝 ──
    IEnumerator DefeatRoutine()
    {
        game.BeginEnding();
        yield return Wait(defeatHold);

        // 화면 전체를 멈춘 듯: 시간 0 → 광대 숨쉬기·시세 선·말풍선이 그대로 굳음(소리는 계속)
        if (!game.SkipRequested)
        {
            Time.timeScale = 0f;
            yield return Wait(freezeSeconds);
            Time.timeScale = 1f;
        }

        // 페이드 없이 바로 GAME OVER (건너뛰기 포함)
        Time.timeScale = 1f;
        revealed = true;
        game.EndEnding();   // 안에서 화면 갱신 → GAME OVER 켜짐·패배 음악 먹먹함 시작
    }

    // seconds만큼 기다림. 건너뛰기를 누르면 바로 끝. 138: 멈춤(timeScale 0) 중에도 흐르게 unscaled 시간
    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !game.SkipRequested; t += Time.unscaledDeltaTime) yield return null;
    }

    // 검은 판 투명도 from → to. 건너뛰기면 바로 to
    IEnumerator FadeCover(float from, float to, float seconds)
    {
        endCover.gameObject.SetActive(true);
        endCover.transform.SetAsLastSibling();
        for (float t = 0f; t < seconds && !game.SkipRequested; t += Time.deltaTime)
        {
            endCover.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        endCover.color = new Color(0f, 0f, 0f, to);
    }

    void HideCover()
    {
        if (endCover == null) return;
        endCover.color = Color.clear;
        endCover.gameObject.SetActive(false);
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
    void SetLines(int n)
    {
        for (int i = 0; i < lineObjects.Length; i++) lineObjects[i].SetActive(lineOf[i] < n);
    }

    // 다시하기: 전등·광대·음악·평소 깜빡임을 원래대로
    void RestoreRoom()
    {
        if (musicFade != null) { StopCoroutine(musicFade); musicFade = null; }
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.SetDuck(1f);
        SetLamp(1f);
        if (clownView != null) clownView.SetLightsOut(false);
        if (roomFlicker != null) roomFlicker.enabled = true;
        HideCover();
        revealed = false;
    }

    // 초 → "3:12"  (:00 = 두 자리로 채움)
    static string Clock(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60}:{total % 60:00}";
    }
}
