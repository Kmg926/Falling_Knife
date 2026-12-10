using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 튜토리얼 (tutorial 97). 타이틀의 `튜토리얼`로 GameScene에 왔을 때만 켜진다.
// 광대가 대화창으로 한두 줄 설명 → 그 행동만 할 수 있게 열어 줌 → 해내면 다음 단계(해 보면서 배우기, Grilling Q2).
// 판정은 하지 않는다: GameManager 상태를 읽고, "지금 말하는 중(입력 막기)"과 "허용할 행동"만 바꾼다.
// 덱 순서·아이템·광대 행동은 GameManager의 튜토리얼 값(각본, Q3)이라 매번 같은 결과가 나온다.
public class TutorialGuide : MonoBehaviour
{
    // 타이틀의 `튜토리얼`(또는 처음 권유)이 켠다 → 다음에 열리는 GameScene이 튜토리얼로 시작하고 끈다.
    public static bool PlayNext;

    [SerializeField] GameManager game;
    [SerializeField] AudioManager audioManager;

    [Header("대화창 (시작 스토리 것을 같이 씀)")]
    [SerializeField] GameObject introRoot;        // Intro/Root (검정·대화창·건너뛰기 안내)
    [SerializeField] GameObject black;            // 시작 스토리 검정 화면 — 튜토리얼에선 끔
    [SerializeField] GameObject dialogBox;
    [SerializeField] TMP_Text lineText;
    [SerializeField] GameObject nextMark;         // ▼
    [SerializeField] GameObject choicesRoot;      // 끝 선택(시작 / 타이틀)
    [SerializeField] TMP_Text[] choiceTexts;      // 시작 스토리의 예/아니오 자리 2개
    [SerializeField] TMP_Text moreChoice;         // tutorial 157: 선택지가 3개일 때만 켜는 맨 왼쪽 자리
    [SerializeField] CanvasGroup skipHint;
    [SerializeField] Image skipFill;

    [Header("할 일 (Q7)")]
    [SerializeField] GameObject taskRoot;         // 할 일·설명 글 상자(tutorial 161: 가리키는 것 바로 옆에 붙음)
    [SerializeField] TMP_Text taskText;
    [SerializeField] RectTransform highlight;     // 금색 테두리 틀(시작할 때 선 4개를 코드로 붙임)
    [SerializeField] float highlightPadding = 3f;
    [SerializeField] Color highlightColor = new Color32(0xD9, 0xB4, 0x5A, 255);   // gold2
    // tutorial 111(사용자 "튜토리얼에서 표시해주는 테두리를 더 세밀하게"): 굵은 선 4개 깜빡임 →
    // 얇은 선 + 바깥 그늘 선 + 모서리 꺾쇠 8조각, 깜빡임 대신 꺾쇠가 부드럽게 벌어졌다 돌아옴. 새 이름이라 Scene 값과 안 겹침
    [Header("tutorial 111: 세밀한 강조 틀")]
    [SerializeField] float frameLine = 0.5f;          // 얇은 테두리 선(HUD 0.5칸 = 1280×720에서 2px)
    [SerializeField] float cornerLine = 1f;           // 모서리 꺾쇠 굵기
    [SerializeField] float cornerLength = 6f;         // 꺾쇠 한 변 길이
    [SerializeField] float breathe = 1.5f;            // 꺾쇠가 바깥으로 벌어지는 최대 거리
    [SerializeField] float breatheSeconds = 1f;       // 한 번 벌어졌다 돌아오는 시간
    [SerializeField] Color shadowColor = new Color32(0x07, 0x08, 0x0B, 200);   // bg00, 배경과 선을 떼어 놓는 그늘
    Image[] frame;                                // 얇은 선 4개(위·아래·왼쪽·오른쪽)
    Image[] corners;                              // 꺾쇠 8조각(모서리마다 가로·세로)
    Vector2[] cornerDir;                          // 조각마다 바깥 방향(벌어질 때 움직일 쪽)
    [SerializeField] RectTransform monitorButton;
    [SerializeField] RectTransform buyButton;
    [SerializeField] RectTransform sellButton;
    [SerializeField] RectTransform phoneButton;
    [SerializeField] RectTransform firstSlot;     // 폰 목록 첫 칸(각본상 쓸 아이템이 늘 여기 있음)
    // tutorial 156·157: 모니터의 "다음"·"직전", 테이블 위 광대 폰
    [SerializeField] RectTransform nextArea;
    [SerializeField] RectTransform lastArea;
    [SerializeField] RectTransform clownPhone;
    [SerializeField] float resultSeconds = 1.6f;  // 아이템을 쓴 뒤 결과 판(1.5초)을 다 보고 대사
    [SerializeField] RectTransform useButton;     // 폰 상세의 사용 버튼
    // "여기를 봐"(Look): 대화창이 화면 아래를 가려서, 잠깐 숨기고 이 자리를 가리킨다
    [SerializeField] RectTransform leverageArea;
    [SerializeField] RectTransform myBalanceArea;
    [SerializeField] RectTransform clownBalanceArea;

    [Header("글자 (시작 스토리와 같은 값)")]
    [SerializeField] float charSeconds = 0.03f;
    [SerializeField] float punctSeconds = 0.2f;
    [SerializeField] float ellipsisSeconds = 0.4f;
    [SerializeField] float dotSeconds = 0.12f;
    [SerializeField] int charsPerSound = 2;
    [SerializeField, Range(0f, 1f)] float typeVolume = 0.3f;
    [SerializeField] float voicePitch = 0.75f;
    [SerializeField] float voicePitchJitter = 0.05f;
    [SerializeField] Color selectedColor = new Color32(0xD9, 0xB4, 0x5A, 255);   // gold2
    [SerializeField] Color normalColor = new Color32(0xA3, 0x9A, 0x8C, 255);     // cream0

    [Header("Space 길게 = 건너뛰기 (Q8, 대사 중에만)")]
    [SerializeField] float holdSeconds = 1f;
    [SerializeField] float tapSeconds = 0.25f;
    [SerializeField, Range(0f, 1f)] float idleAlpha = 0.4f;

    public bool IsActive { get; private set; }
    public int Step { get; private set; }          // 지금 단계(테스트·기록용)
    public int Choice { get; private set; }        // 지금 고른 선택지 번호(왼쪽부터 0)
    public bool IsChoosing { get; private set; }

    // 할 일 종류: 없음 / 매수·매도(모니터에서) / 폰에서 아이템 하나 쓰기
    enum Task { None, Trade, Phone }
    Task task;
    PlayerAction taskAction;
    ItemType taskItem;

    bool talking;      // 대화창이 떠 있고 입력을 받는 중
    bool advance;      // 다음 줄(Enter·클릭 누름, Space 짧게 뗌)
    bool skip;
    float holdTime, progress;
    Camera uiCamera;
    // 테스트용: Unity 창에 포커스가 없으면 MCP 키 입력이 안 들어가서 — 켜면 "다음 줄"을 한 번 누른 것으로 침
    [NonSerialized] public bool simulateAdvance;
    // 테스트용: 켜 두면 대사를 매 프레임 넘김(끝까지 빨리 돌려 보기). 저장되지 않음
    [NonSerialized] public bool autoAdvance;

    void Awake()
    {
        if (!PlayNext)
        {
            enabled = false;
            if (taskRoot != null) taskRoot.SetActive(false);
            if (highlight != null) highlight.gameObject.SetActive(false);
            return;
        }
        PlayNext = false;
        IntroStory.PlayNext = false;   // 튜토리얼엔 시작 스토리 없음
        IsActive = true;
        // Awake는 모든 Start보다 먼저 → GameManager.Start(첫 라운드)가 튜토리얼 값으로 시작한다
        game.BeginTutorial();
    }

    void Start()
    {
        if (!IsActive) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (black != null) black.SetActive(false);
        // polish-fx 129: 대신 튜토리얼 검정 판을 처음부터 덮어 둠 → Run 처음에 시작 스토리처럼 1초 동안 밝아짐
        //               (사용자 "튜토리얼 진입이 일반 시작과 달라 너무 갑작스럽게 밝아져")
        Image cover = FadeImage();
        if (cover != null) { cover.color = Color.black; cover.gameObject.SetActive(true); cover.transform.SetAsLastSibling(); }
        if (choicesRoot != null) choicesRoot.SetActive(false);
        BuildEdges();
        ShowTask(false);
        StartCoroutine(Run());
    }

    [Header("polish-fx 129: 들어올 때 밝아짐 / 나갈 때 어두워짐")]
    [SerializeField] float fadeInSeconds = 1f;    // 시작 스토리(IntroStory.fadeInSeconds)와 같음
    [SerializeField] float fadeOutSeconds = 0.5f; // 타이틀 → 게임(TitleMenu.fadeOutSeconds)과 같음

    Image fadeImage;   // 화면 전체 검정(시작 스토리의 검정은 꺼진 Intro 묶음 안에 있어 튜토리얼에선 못 씀)

    // polish-fx 130: 검정 판 만들기·투명도 바꾸기는 다시하기와 같은 도구(ScreenFade)를 씀
    Image FadeImage()
    {
        if (fadeImage == null) fadeImage = ScreenFade.CreateCover(GetComponentInParent<Canvas>(), "TutorialFade");
        return fadeImage;
    }

    IEnumerator FadeBlack(float from, float to, float seconds) => ScreenFade.Fade(FadeImage(), from, to, seconds);

    // 강조 틀 = 금색 선 4개. 창 테두리 그림은 안쪽이 어두운 판이라 대상을 가려서, 그림 없는 단색 선으로(Image에 그림이 없으면 단색 사각형)
    void BuildEdges()
    {
        Image own = highlight.GetComponent<Image>();
        if (own != null) own.enabled = false;
        // (anchorMin, anchorMax, pivot, 바깥 방향) — 위·아래는 가로로 꽉, 왼쪽·오른쪽은 세로로 꽉
        Vector2[,] a =
        {
            { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.up },
            { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.down },
            { new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.left },
            { new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.right },
        };
        // 그늘 선(바깥으로 frameLine만큼 밀어 틀 바로 바깥) → 얇은 금색 선(틀 안쪽 가장자리). 먼저 만든 것이 뒤에 그려짐
        frame = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Vector2 size = i < 2 ? new Vector2(0f, frameLine) : new Vector2(frameLine, 0f);
            MakePiece("Shadow" + i, a[i, 0], a[i, 1], a[i, 2], size, a[i, 3] * frameLine, shadowColor);
        }
        for (int i = 0; i < 4; i++)
        {
            Vector2 size = i < 2 ? new Vector2(0f, frameLine) : new Vector2(frameLine, 0f);
            frame[i] = MakePiece("Line" + i, a[i, 0], a[i, 1], a[i, 2], size, Vector2.zero, highlightColor);
        }
        // 모서리 꺾쇠: 모서리마다 가로 조각 + 세로 조각, 기준점 = 그 모서리(틀 안쪽으로 뻗음)
        Vector2[] cornerAt = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
        corners = new Image[8];
        cornerDir = new Vector2[8];
        for (int c = 0; c < 4; c++)
        {
            Vector2 at = cornerAt[c];
            Vector2 dir = new Vector2(at.x == 0 ? -1f : 1f, at.y == 0 ? -1f : 1f);
            corners[c * 2] = MakePiece("CornerH" + c, at, at, at, new Vector2(cornerLength, cornerLine), Vector2.zero, highlightColor);
            corners[c * 2 + 1] = MakePiece("CornerV" + c, at, at, at, new Vector2(cornerLine, cornerLength), Vector2.zero, highlightColor);
            cornerDir[c * 2] = dir;
            cornerDir[c * 2 + 1] = dir;
        }
        // tutorial 161: 글 상자까지 잇는 선(자리·길이는 PlaceCallout이 정함)
        link = MakePiece("Link", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one, Vector2.zero, highlightColor).rectTransform;
    }

    // 강조 틀 조각 하나(그림 없는 단색 Image = 단색 사각형)
    Image MakePiece(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 offset, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = highlight.gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(highlight, false);
        r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.pivot = pivot;
        r.anchoredPosition = offset;
        r.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // ───────────── 단계 (spec-2.md 2) ─────────────
    IEnumerator Run()
    {
        yield return null;   // GameManager.Start(튜토리얼 라운드 준비)가 먼저 돌게 한 프레임
        yield return FadeBlack(1f, 0f, fadeInSeconds);   // polish-fx 129: 검정 → 밝아짐(시작 스토리와 같은 1초), 다 밝아진 뒤 첫 대사

        yield return BasicPart();
        yield return Choose("계속", "시작", "타이틀");
        bool start = Choice == 1;
        if (Choice == 0)
        {
            // 어두워진 사이에 2부 라운드로 바꿈(잔고가 0 → 4로 튀는 것이 보이지 않게)
            yield return FadeBlack(0f, 1f, fadeOutSeconds);
            introRoot.SetActive(false);
            game.BeginTutorialItems();
            yield return FadeBlack(1f, 0f, fadeOutSeconds);
            yield return ItemPart();
            yield return Choose("시작", "타이틀");
            start = Choice == 0;
        }

        yield return FadeBlack(0f, 1f, fadeOutSeconds);   // polish-fx 129: 실전·타이틀로 넘어가기 전 타이틀처럼 0.5초 어두워짐
        if (start)
        {
            IntroStory.PlayNext = true;                  // 실전은 시작 스토리부터(Q9)
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else game.GoToTitle();
    }

    // 1부 기본(tutorial 156): 덱 U D U D D U U D, 잔고 5/5 → 3/0
    IEnumerator BasicPart()
    {
        Step = 0;
        yield return Talk("연습이다. 오늘은 잃을 게 없어.",
                          "이번 덱을 보여 주지. 잘 봐 둬.");
        yield return ShowDeck();

        Step = 1;
        yield return Talk($"{game.Deck.Remaining}장. 하락 {game.Deck.RemainingDown}장, 상승 {game.Deck.RemainingUp}장. 개수는 덱을 채울 때만 보여 준다.",
                          "순서는 아무도 몰라. 남은 건 직접 세.");
        yield return Look(nextArea, "다음: 아직 모르는 캔들", Side.Left);

        Step = 2;
        yield return Talk("먼저 <color=#D9B45A>매수</color>. 다음 캔들을 네가 들고 간다.");
        yield return Trade(PlayerAction.Buy);

        Step = 3;
        yield return Look(lastArea, "직전: 방금 나온 캔들", Side.Left);   // 첫 매수 뒤에야 직전 캔들이 생김
        yield return Look(leverageArea, $"레버리지 {game.Leverage.Value} · 잔고 −{1 + game.Leverage.Value}", Side.Below);
        yield return Talk("오르면 레버리지가 쌓이고, 네 차례가 계속된다.",
                          "떨어지면 저기 적힌 만큼 잃는다. 한 번 더 <color=#D9B45A>매수</color>.");
        int before = game.Player.Balance;
        yield return Trade(PlayerAction.Buy);

        Step = 4;
        yield return Look(myBalanceArea, $"내 잔고 {before} → {game.Player.Balance}", Side.Below);
        yield return Talk("레버리지만큼 더 잃었지. 이제 0으로 돌아가고, 내 차례다.");
        yield return Watch();                            // 광대: 매도 → 상승

        Step = 5;
        yield return Talk("나는 매도했는데 올랐다. 그러면 아무 일도 없다.",
                          "이번엔 네가 <color=#D9B45A>매도</color>해. 캔들을 나한테 넘기는 거다.");
        before = game.Clown.Balance;
        yield return Trade(PlayerAction.Sell);

        Step = 6;
        yield return Look(clownBalanceArea, $"광대 잔고 {before} → {game.Clown.Balance}", Side.Below);
        yield return Talk("떨어지면 받은 쪽이 잃는다. 매도하면 차례는 늘 넘어간다.");
        yield return Watch();                            // 광대: 매수 → 하락

        Step = 7;
        yield return Talk("이번엔 들고 있던 내가 잃었군.",
                          "오르는 동안은 계속 <color=#D9B45A>매수</color>할 수 있다. 두 번 해 봐.");
        yield return Trade(PlayerAction.Buy, 2);

        Step = 8;
        yield return Talk($"레버리지 {game.Leverage.Value}. 최대 {LeverageCounter.Max}까지 쌓인다.",
                          "상승 4장은 다 나왔다. 남은 한 장은 뭘까? 나한테 넘겨.");
        before = game.Clown.Balance;
        yield return Trade(PlayerAction.Sell);

        Step = 9;
        yield return Look(clownBalanceArea, $"광대 잔고 {before} → {game.Clown.Balance}", Side.Below);
        yield return Talk("내 잔고가 0이다. 상대를 0으로 만들면 이긴다.");
        yield return Type("기본은 끝이다. 아이템도 배울래?");
    }

    // 2부 아이템(tutorial 157): 덱 U U D U U D, 잔고 4/4 → 4/0, 내 아이템 차트 분석·작전·찌라시, 광대 거래 정지
    IEnumerator ItemPart()
    {
        Step = 10;
        yield return Talk("덱은 다 쓰면 새로 채우고, 아이템도 더 받는다.",
                          "레버리지는 이제 바뀔 때만 보인다. 직접 기억해.");
        yield return ShowDeck();

        Step = 11;
        yield return Talk("폰을 열어 <color=#D9B45A>차트 분석</color>을 써 봐. 다음 캔들은 너만 본다.");
        yield return Use(ItemType.ChartAnalysis);

        Step = 12;
        yield return Talk("상승이군. 그대로 넘기면 아무 일도 없지.",
                          "<color=#D9B45A>작전</color>을 써. 캔들이 뒤집힌다.");
        yield return Use(ItemType.Flip);

        Step = 13;
        yield return Talk("이제 하락이다. 나한테 <color=#D9B45A>매도</color>해.");
        yield return Trade(PlayerAction.Sell);

        Step = 14;
        yield return Talk("이번엔 내 차례. 나도 아이템이 있다.");
        yield return Look(clownPhone, "광대 폰: 네 차례에 눌러 볼 수 있다");
        yield return Watch();                            // 광대: 거래 정지 → 매도 → 상승, 내 차례 건너뜀

        Step = 15;
        yield return Talk("거래 정지다. 네 차례는 한 번 건너뛴다.");
        yield return Watch();                            // 광대: 매수 → 하락

        Step = 16;
        yield return Talk("내가 잃었군. 다시 네 차례다. <color=#D9B45A>매수</color>해.");
        yield return Trade(PlayerAction.Buy);

        Step = 17;
        yield return Talk("<color=#D9B45A>찌라시</color>를 써 봐. 다음 캔들을 모두에게 보여 주고 버린다.");
        yield return Use(ItemType.Rumor);

        Step = 18;
        yield return Talk("상승이 버려졌다. 남은 한 장은 하락이다. <color=#D9B45A>매도</color>해.");
        int before = game.Clown.Balance;
        yield return Trade(PlayerAction.Sell);

        Step = 19;
        yield return Look(clownBalanceArea, $"광대 잔고 {before} → {game.Clown.Balance}", Side.Below);
        yield return Talk("나머지 아이템은 폰에서 고르면 설명이 나온다.");
        yield return Type("이제 진짜다. 3라운드를 이겨라.");
    }

    // 말을 멈추면 미뤄 둔 덱 공개 연출이 시작됨 → 끝날 때까지
    IEnumerator ShowDeck()
    {
        Release();
        yield return null;
        while (game.IsPresenting) yield return null;
    }

    // ───────────── 대화창 ─────────────
    // 여러 줄을 차례로: 줄이 다 나오면 ▼ → 넘기면 다음 줄. 말하는 동안 게임 입력은 막힌다(GameManager.IsGuideTalking).
    IEnumerator Talk(params string[] lines)
    {
        foreach (string line in lines)
        {
            yield return Type(line);
            nextMark.SetActive(true);
            while (!advance) yield return null;
            advance = false;
            audioManager.PlayClick();
        }
    }

    // 한 줄을 한 글자씩(시작 스토리와 같은 속도·문장부호 멈춤·광대 목소리). 나오는 중에 누르면 줄 전체
    IEnumerator Type(string line)
    {
        Hold();
        introRoot.SetActive(true);    // Look 뒤에도 다시 보이게
        dialogBox.SetActive(true);
        nextMark.SetActive(false);
        lineText.text = line;
        lineText.ForceMeshUpdate();
        int count = lineText.textInfo.characterCount;   // 색 태그를 뺀 실제 글자 수
        lineText.maxVisibleCharacters = 0;
        advance = false;
        int sounded = 0;
        for (int shown = 1; shown <= count; shown++)
        {
            if (advance) break;
            lineText.maxVisibleCharacters = shown;
            char c = lineText.textInfo.characterInfo[shown - 1].character;
            if (!char.IsWhiteSpace(c) && ".,?!…".IndexOf(c) < 0 && sounded++ % charsPerSound == 0)
                audioManager.PlayClownVoice(typeVolume, voicePitch + UnityEngine.Random.Range(-voicePitchJitter, voicePitchJitter));   // 136: 전용 목소리
            float wait = IntroStory.PauseAfter(Plain(count), shown - 1, charSeconds, punctSeconds, ellipsisSeconds, dotSeconds);
            for (float t = 0f; t < wait && !advance; t += Time.deltaTime) yield return null;
        }
        lineText.maxVisibleCharacters = count;
        advance = false;
    }

    // 태그를 뺀 실제 글자들(문장부호 멈춤 계산용)
    string Plain(int count)
    {
        var chars = new char[count];
        for (int i = 0; i < count; i++) chars[i] = lineText.textInfo.characterInfo[i].character;
        return new string(chars);
    }

    // 말하기 시작: 대화창을 켜고 게임 입력을 막음
    void Hold()
    {
        if (talking) return;
        talking = true;
        ShowTask(false);
        introRoot.SetActive(true);
        dialogBox.SetActive(true);
        game.SetGuideTalking(true);
    }

    // 말 끝: 대화창을 끄고 게임을 움직이게
    void Release()
    {
        talking = false;
        holdTime = 0f;
        progress = 0f;
        introRoot.SetActive(false);
        game.SetGuideTalking(false);
    }

    // ───────────── 할 일 ─────────────
    // 매수 또는 매도만 열어 주고, 공개가 reveals번 끝날 때까지 기다린다.
    // 공개가 끝날 때마다 GameManager가 "말할 차례"로 바꿔 두므로(광대가 먼저 움직이지 않게), 더 해야 하면 다시 풀어 준다.
    IEnumerator Trade(PlayerAction action, int reveals = 1)
    {
        taskAction = action;
        BeginTask(Task.Trade);
        game.SetTutorialGate(true, null, action);
        for (int i = 0; i < reveals; i++)
        {
            int before = game.RevealCount;
            while (game.RevealCount == before) yield return null;
            if (i < reveals - 1) game.SetGuideTalking(false);   // 더 해야 함 → 다시 움직이게
        }
        EndTask();
    }

    // tutorial 157: 폰에서 그 아이템만 쓸 수 있게 열어 주고, 실제로 쓸 때까지(ItemUses가 늘 때까지) 기다린다.
    IEnumerator Use(ItemType item)
    {
        taskItem = item;
        BeginTask(Task.Phone);
        game.SetTutorialGate(false, item, null);
        int before = game.ItemUses;
        while (game.ItemUses == before) yield return null;
        EndTask();
        yield return new WaitForSeconds(resultSeconds);   // 결과 판·모니터 연출을 대화창이 가리지 않게
    }

    void BeginTask(Task kind)
    {
        task = kind;
        Release();
        UpdateTask();
    }

    void EndTask()
    {
        task = Task.None;
        game.SetTutorialGate(false, null, null);
        ShowTask(false);
    }

    // "여기를 봐": 대화창을 잠깐 숨기고 그 자리를 금색 틀로 가리키며 바로 옆에 한 줄 요약(161). 넘기면(Space·Enter·클릭) 대화창으로.
    // 게임은 계속 멈춰 있다(말하는 중 그대로).
    RectTransform lookTarget;
    Side lookSide;
    IEnumerator Look(RectTransform target, string summary, Side side = Side.Above)
    {
        Hold();
        introRoot.SetActive(false);
        lookTarget = target;
        lookSide = side;
        taskText.text = summary + (side == Side.Left ? "\n" : "   ") + "<color=#A39A8C>Space ▶</color>";   // 왼쪽 자리는 좁아서 두 줄
        UpdateTask();
        advance = false;
        while (!advance) yield return null;
        advance = false;
        audioManager.PlayClick();
        lookTarget = null;
        ShowTask(false);
    }

    // 광대 차례 구경: 풀어 두고 광대의 공개 한 번이 끝날 때까지
    IEnumerator Watch()
    {
        Release();
        int before = game.RevealCount;
        while (game.RevealCount == before) yield return null;
    }

    void ShowTask(bool on)
    {
        if (taskRoot != null) taskRoot.SetActive(on);
        if (highlight != null) highlight.gameObject.SetActive(on);
    }

    // ───────────── 글 상자 자리 (tutorial 161) ─────────────
    // 사용자 "위에서 설명하면 시선이 분산되고, 뭘 설명하는지 잘 안 보여" → 글 상자를 가리키는 것 바로 옆에 두고 선으로 잇는다.
    // 기본은 바로 위. 위에 봐야 할 것이 있으면 아래(확대한 모니터의 버튼·레버리지, 광대 말풍선과 겹치는 잔고 보드), 가운데가 좁으면 왼쪽(열린 폰·모니터 안 캔들).
    enum Side { Above, Below, Left }

    [Header("tutorial 161: 글 상자를 대상 옆에")]
    [SerializeField] float calloutGap = 5f;           // 강조 틀과 글 상자 사이 = 잇는 선 길이
    [SerializeField] float calloutPadding = 6f;       // 글 양옆 여백
    [SerializeField] float screenEdge = 4f;           // 화면 끝에서 떨어지는 거리
    [SerializeField] float rightColumnX = 256f;       // 오른쪽 세로 줄("TUTORIAL"·턴 글자·레버리지 칸)을 가리지 않게 여기까지만
    [SerializeField] float rightColumnBottom = 105f;  // 그 세로 줄이 끝나는 높이(이 아래는 화면 끝까지 씀)
    [SerializeField] Vector2 phoneTaskPos = new Vector2(3f, -40f);    // 왼쪽 자리. 폰을 열었는데 가리킬 것이 없을 때 자리
    [SerializeField] Vector2 phoneTaskSize = new Vector2(106f, 28f);  // 왼쪽 빈자리에 맞춘 크기(두 줄)
    RectTransform link;                               // 글 상자와 강조 틀을 잇는 금색 선
    float boxHeight = -1f;                            // 한 줄 글 상자 높이(Scene 값)

    // 강조 틀을 놓은 다음에 부른다: 틀 자리에서 글 상자 자리와 잇는 선을 계산
    void PlaceCallout(Side side)
    {
        var box = (RectTransform)taskRoot.transform;
        Rect screen = ((RectTransform)highlight.parent).rect;
        Vector2 at = highlight.anchoredPosition;                                  // 화면 가운데 기준, 위가 +
        Vector2 center = new Vector2(at.x + screen.width * 0.5f, screen.height * 0.5f - at.y);   // 왼쪽 위 기준, 아래가 +
        Vector2 half = highlight.sizeDelta * 0.5f;
        Vector2 size = BoxSize(side == Side.Left);
        float x, y;
        if (side == Side.Left)
        {
            x = phoneTaskPos.x;
            y = center.y - size.y * 0.5f;
        }
        else
        {
            y = side == Side.Above ? center.y - half.y - calloutGap - size.y : center.y + half.y + calloutGap;
            float right = y < rightColumnBottom ? rightColumnX : screen.width - screenEdge;
            x = Mathf.Clamp(center.x - size.x * 0.5f, screenEdge, right - size.x);
        }
        x = Mathf.Round(x);
        y = Mathf.Round(y);
        box.sizeDelta = size;
        box.anchoredPosition = new Vector2(x, -y);

        // 선은 강조 틀의 자식: 틀 가장자리 가운데에서 글 상자까지
        Vector2 edge = side == Side.Above ? new Vector2(0.5f, 1f) : side == Side.Below ? new Vector2(0.5f, 0f) : new Vector2(0f, 0.5f);
        float length = side == Side.Above ? center.y - half.y - (y + size.y)
                     : side == Side.Below ? y - (center.y + half.y)
                     : center.x - half.x - (x + size.x);
        link.gameObject.SetActive(length > 0f);
        link.anchorMin = link.anchorMax = edge;
        link.pivot = Vector2.one - edge;                                          // 틀 바깥쪽으로 뻗게
        link.anchoredPosition = Vector2.zero;
        link.sizeDelta = side == Side.Left ? new Vector2(length, 1f) : new Vector2(1f, length);
    }

    // 왼쪽 자리는 정해진 두 줄 크기, 그 밖에는 글 폭에 맞춘 한 줄
    Vector2 BoxSize(bool left)
    {
        if (boxHeight < 0f) boxHeight = ((RectTransform)taskRoot.transform).sizeDelta.y;
        taskText.textWrappingMode = left ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        if (left) return phoneTaskSize;
        float width = taskText.GetPreferredValues(taskText.text, float.PositiveInfinity, float.PositiveInfinity).x;
        return new Vector2(Mathf.Ceil(width) + calloutPadding * 2f, boxHeight);
    }

    // 할 일 글과 강조 틀: 지금 상태(모니터·폰이 열렸나)에 따라 다음 한 걸음을 가리킴
    void UpdateTask()
    {
        if (lookTarget != null) { Point(lookTarget, lookSide); return; }   // "여기를 봐" 중
        if (task == Task.None || taskText == null) return;
        RectTransform target = null;
        string text = "";
        bool myMove = game.CanPlayerAct || game.IsPhoneOpen;
        if (task == Task.Trade)
        {
            string act = taskAction == PlayerAction.Buy ? "매수" : "매도";
            if (!game.IsMonitorOpen) { target = monitorButton; text = $"모니터를 눌러 열기 (Space) → {act}"; }
            else { target = taskAction == PlayerAction.Buy ? buyButton : sellButton; text = $"{act} 버튼 누르기 (Space)"; }
        }
        else
        {
            if (!game.IsPhoneOpen) { target = phoneButton; text = "내 폰을 눌러 열기"; }
            else if (game.IsViewingClownPhone) text = "광대 폰 닫기 (Esc)";   // tutorial 157: 광대 폰을 먼저 연 경우
            else if (!game.IsConfirming) { target = firstSlot; text = $"{game.ItemName(taskItem)} 칸 고르기 (1)"; }
            else { target = useButton; text = "사용 (Space)"; }
        }
        if (!myMove && !game.IsPhoneOpen) target = null;   // 공개 중·광대 차례엔 가리키지 않음
        taskText.text = text;
        Point(target, game.IsPhoneOpen ? Side.Left : game.IsMonitorOpen ? Side.Below : Side.Above);
        if (target == null && game.IsViewingClownPhone && !game.IsPaused)
        {
            // "광대 폰 닫기"는 가리킬 것이 없음 → 폰 왼쪽 자리에 글만
            var box = (RectTransform)taskRoot.transform;
            box.sizeDelta = BoxSize(true);
            box.anchoredPosition = phoneTaskPos;
            taskRoot.SetActive(true);
        }
    }

    // 강조 틀을 대상 위에, 글 상자를 그 옆에(대상이 없거나 멈춤이면 둘 다 숨김)
    void Point(RectTransform target, Side side)
    {
        bool show = target != null && target.gameObject.activeInHierarchy && !game.IsPaused;
        ShowTask(show);
        if (!show) return;
        // 대상과 같은 자리·크기(+여백). 두 칸 모두 같은 Canvas라 월드 좌표로 맞춤
        highlight.position = target.TransformPoint(target.rect.center);
        Vector2 size = target.rect.size * (target.lossyScale.x / highlight.lossyScale.x);
        size += Vector2.one * highlightPadding * 2f;
        // tutorial 111: 자리는 0.5칸, 크기는 1칸 단위로 맞춤 → 선이 화면 픽셀 사이에 걸려 흐려지지 않게
        highlight.sizeDelta = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
        Vector2 ap = highlight.anchoredPosition;
        highlight.anchoredPosition = new Vector2(Mathf.Round(ap.x * 2f) / 2f, Mathf.Round(ap.y * 2f) / 2f);
        PlaceCallout(side);
        // 깜빡임 대신 숨쉬기: 0 → 1 → 0(breatheSeconds 주기). 꺾쇠는 바깥으로 0~breathe칸(0.5칸씩) 벌어지고, 얇은 선은 옅었다 짙어짐
        float phase = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(0.1f, breatheSeconds)) + 1f) * 0.5f;
        float spread = Mathf.Round(phase * breathe * 2f) / 2f;
        for (int k = 0; k < corners.Length; k++) corners[k].rectTransform.anchoredPosition = cornerDir[k] * spread;
        Color line = highlightColor;
        line.a = Mathf.Lerp(0.45f, 0.9f, phase);
        foreach (Image e in frame) e.color = line;
    }

    // ───────────── 입력 (대사 중에만) ─────────────
    void Update()
    {
        if (!IsActive) return;
        UpdateTask();
        // qa 152: 일시정지 메뉴를 고른 키·클릭을 뗄 때까지 받지 않음 — "계속"을 누른 Space가 대사까지 넘기지 않게
        if (game.IsPaused) { waitRelease = true; holdTime = 0f; return; }

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (waitRelease)
        {
            if ((kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed)) || (mouse != null && mouse.leftButton.isPressed)) return;
            waitRelease = false;
        }
        if (!talking) return;
        if (simulateAdvance || autoAdvance) { simulateAdvance = false; advance = true; }
        if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) || (mouse != null && mouse.leftButton.wasPressedThisFrame && !IsChoosing))
            advance = true;

        // Space: 짧게 = 다음 줄, 1초 꾹 = 건너뛰기(→ 타이틀). 시작 스토리와 같은 표시
        float dt = Time.unscaledDeltaTime;
        bool held = kb != null && kb.spaceKey.isPressed;
        if (held)
        {
            holdTime += dt;
            progress = Mathf.Max(progress, holdTime / holdSeconds);
            if (progress >= 1f) skip = true;
        }
        else
        {
            if (holdTime > 0f && holdTime < tapSeconds) { advance = true; spaceTap = true; }
            holdTime = 0f;
            progress = Mathf.Max(0f, progress - dt / 0.3f);
        }
        if (skipHint != null) skipHint.alpha = progress > 0f ? 1f : idleAlpha;
        if (skipFill != null) skipFill.fillAmount = progress;
        if (skip)
        {
            skip = false;
            IsActive = false;
            StopAllCoroutines();
            game.GoToTitle();
        }
    }

    bool waitRelease;   // qa 152: 일시정지에서 막 돌아옴
    bool spaceTap;   // 이번 프레임 Space 짧게 → 끝 선택 결정에 씀(코루틴이 같은 프레임에 읽음)
    void LateUpdate() { spaceTap = false; }

    // ───────────── 선택 (Q9) ─────────────
    string[] choiceLabels;
    TMP_Text[] shownChoices;   // 이번에 쓰는 자리, 왼쪽부터

    // 대화창 오른쪽 아래 선택지 2개 또는 3개. 고르면 Choice = 왼쪽부터 번호
    IEnumerator Choose(params string[] labels)
    {
        IsChoosing = true;
        Choice = 0;
        choiceLabels = labels;
        bool three = labels.Length > choiceTexts.Length;
        shownChoices = three ? new[] { moreChoice, choiceTexts[0], choiceTexts[1] } : choiceTexts;
        moreChoice.gameObject.SetActive(three);
        nextMark.SetActive(false);
        choicesRoot.SetActive(true);
        RefreshChoices();
        yield return null;
        confirmed = false;
        while (!confirmed)
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                for (int i = 0; i < shownChoices.Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(shownChoices[i].rectTransform, pos, uiCamera)) continue;
                    if (i != Choice && mouse.delta.ReadValue().sqrMagnitude > 0f) Pick(i);
                    if (mouse.leftButton.wasPressedThisFrame) { Pick(i); confirmed = true; }
                }
            }
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Pick(Choice - 1);
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Pick(Choice + 1);
                else if (spaceTap || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) confirmed = true;
            }
            yield return null;
        }
        IsChoosing = false;
        choicesRoot.SetActive(false);       // 2부 대사에 남지 않게
        moreChoice.gameObject.SetActive(false);
        audioManager.PlayClick();
    }

    bool confirmed;
    // 테스트·다른 코드에서 결정
    public void Confirm(int index)
    {
        if (!IsChoosing) return;
        Pick(index);
        confirmed = true;
    }

    void Pick(int index)
    {
        index = Mathf.Clamp(index, 0, choiceLabels.Length - 1);
        if (index != Choice) audioManager.PlayClick(typeVolume);
        Choice = index;
        RefreshChoices();
    }

    float arrowWidth = -1f;   // "▶ " 폭 — ▶를 글자 왼쪽 바깥에 걸침(시작 스토리 예/아니오와 같은 방법)

    void RefreshChoices()
    {
        if (arrowWidth < 0f)
            arrowWidth = choiceTexts[0].GetPreferredValues("▶ 가").x - choiceTexts[0].GetPreferredValues("가").x;
        for (int i = 0; i < shownChoices.Length; i++)
        {
            bool on = i == Choice;
            shownChoices[i].text = (on ? "▶ " : "") + choiceLabels[i];
            shownChoices[i].margin = new Vector4(on ? -arrowWidth : 0f, 0f, 0f, 0f);
            shownChoices[i].color = on ? selectedColor : normalColor;
        }
    }
}
