using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 163(2026-12-11, 사용자 "어두울 때 안 보일 수 있으니 전자 표시라는 연출"): 화이트보드 → 스스로 빛나는 전자 화면.
//   라운드가 시작되면 칸이 아래부터 차오르며 켜진다.
// 벽 실적 보드 한 장(balance-board 158, 2026-12-11). 왼쪽 벽 = 나, 오른쪽 벽 = 광대 — Scene에 둘 두고 isPlayer로 구분. 읽기만 한다.
// 보드마다: 큰 숫자(그림 바꿔 끼움) + 세로 막대(잔고 1 = 1칸, 칸 수 = 라운드 시작 잔고, 아래부터 쌓임, 잃은 칸은 꺼진 칸)
//         + "▼n"/"▲n" 변화 글자 + "정지"(거래 정지 당함).
// - 잔고가 줄면: 잃은 칸이 빨강으로 깜빡이다 꺼지고, "▼n"이 잠깐. 늘면(회복): 새 칸이 밝게 깜빡이다 켜지고 "▲n".
// - 내 잔고 3 이하: 숫자가 빨강으로 천천히 깜빡임(긴장 색 — 전처럼 플레이어 쪽만, 12주차 Ticket 22).
// (전: 112 테이블 위 LED 전광판 한 대에 두 줄. 그 전: 매트 위 동전 탑 + "7/10" 글자, 줄면 동전이 떨어짐)
public class BalanceView : MonoBehaviour
{
    [SerializeField] bool isPlayer;

    [Header("보드 한 장")]
    [SerializeField] Image tensDigit;          // 십의 자리(10 이상일 때만)
    [SerializeField] Image onesDigit;          // 일의 자리
    [SerializeField] Image[] cells;            // 칸 10개(아래부터)
    [SerializeField] TMP_Text deltaText;       // "▼2" / "▲1"
    [SerializeField] TMP_Text haltText;        // "정지" — 117: 이름 자리에서 이름과 번갈아(숫자와 겹치지 않게)
    [SerializeField] TMP_Text nameText;        // "광대" / "나"
    [SerializeField] float haltPeriod = 1.2f;  // 117: "정지" 0.7초 → 이름 0.5초 반복

    [Header("158: 자리(HUD 단위)")]
    [SerializeField] float barHeight = 24f;    // 막대 전체 높이. 칸 높이 = 이것 ÷ 시작 잔고(반 칸 = 그림 1도트 단위로 내림)
    [SerializeField] float tensShift = 2.5f;   // 두 자리(10)일 때 일의 자리를 오른쪽으로 — "10"이 보드 가운데에 오게

    [Header("그림")]
    [SerializeField] Sprite[] digits;          // 0~9 평소 색
    [SerializeField] Sprite[] dangerDigits;    // 0~9 빨강
    [SerializeField] Sprite cellOn;
    [SerializeField] Sprite cellOff;
    [SerializeField] Sprite cellHit;           // 잃는 칸 깜빡임
    [SerializeField] Sprite cellHeal;          // 회복 칸 깜빡임

    [Header("연출")]
    [SerializeField] int dangerBalance = 3;
    [SerializeField] float flashSeconds = 0.6f;     // 칸 깜빡임 시간
    [SerializeField] float flashStep = 0.1f;        // 켜짐·꺼짐 한 번
    [SerializeField] float deltaSeconds = 1.2f;     // "▼n" 보이는 시간
    [SerializeField] float dangerPeriod = 1.2f;     // 위험 깜빡임 한 주기(빨강 0.75 · 평소 0.25)
    [SerializeField] Color downColor = new Color32(0xA3, 0x28, 0x2B, 255);   // red2(밝은 보드 위라 어둡게)
    [SerializeField] Color upColor = new Color32(0x28, 0x5E, 0x3A, 255);     // green0

    [Header("163: 전자 화면")]
    [SerializeField] float bootStep = 0.07f;        // 라운드 시작: 칸 하나가 켜지는 간격

    GameManager game;          // 163: 시작 스토리 중인지 읽기만
    float bootAt;              // 163: 화면이 켜지기 시작한 때

    Participant who;
    Participant lastWho;       // 라운드가 바뀌면 다른 사람(새 Participant) → 깜빡임 없이 새 값
    int lastBalance;
    int flashLo, flashHi;      // 깜빡이는 칸 [lo, hi)
    bool flashDown;            // true = 잃은 칸(빨강), false = 회복 칸
    float flashUntil = -1f, deltaUntil = -1f;
    int laidOut = -1;          // 158: 지금 칸 높이를 맞춘 시작 잔고
    Vector2 onesHome;          // 158: 한 자리일 때 일의 자리 자리
    Vector2 barBottom;         // 158: 막대 왼쪽 아래(Scene의 첫 칸 아래)

    // 158: 시작 잔고가 라운드(튜토리얼 5·4)마다 달라서, 같은 막대 높이를 그 수로 나눠 칸을 아래부터 쌓음
    void LayOutCells(int cap)
    {
        if (cap == laidOut || cap <= 0) return;
        if (laidOut < 0)   // 처음 한 번: Scene에 놓은 자리를 기억(다른 스크립트의 Awake가 Refresh를 먼저 불러도 되게 Awake 대신 여기서)
        {
            onesHome = onesDigit.rectTransform.anchoredPosition;
            barBottom = cells[0].rectTransform.anchoredPosition;   // 칸 기준점 = 왼쪽 아래
        }
        laidOut = cap;
        float step = Mathf.Floor(barHeight * 2f / cap) / 2f;
        for (int i = 0; i < cells.Length; i++)
        {
            RectTransform r = cells[i].rectTransform;
            r.anchoredPosition = barBottom + new Vector2(0f, step * i);
            r.sizeDelta = new Vector2(r.sizeDelta.x, step);
        }
    }

    public void Refresh(GameManager game)
    {
        this.game = game;
        who = isPlayer ? game.Player : game.Clown;
        if (who == null) return;
        if (who == lastWho && who.Balance != lastBalance)
        {
            int diff = who.Balance - lastBalance;
            flashDown = diff < 0;
            flashLo = Mathf.Min(who.Balance, lastBalance);
            flashHi = Mathf.Max(who.Balance, lastBalance);
            flashUntil = Time.time + flashSeconds;
            deltaUntil = Time.time + deltaSeconds;
            if (deltaText != null)
            {
                deltaText.text = (flashDown ? "▼" : "▲") + Mathf.Abs(diff);
                deltaText.color = flashDown ? downColor : upColor;
            }
        }
        // qa 152: 새 라운드(새 Participant)면 지난 라운드의 깜빡임·"▼n"을 바로 끔
        if (who != lastWho)
        {
            flashUntil = deltaUntil = -1f;
            bootAt = Time.time;   // 163: 새 라운드 = 화면이 다시 켜짐
        }
        lastWho = who;
        lastBalance = who.Balance;
        Draw();
    }

    void Update()
    {
        if (who != null) Draw();   // 깜빡임은 시간에 따라 바뀌므로 매 프레임(그림 몇 장만 바꿈)
    }

    void Draw()
    {
        int b = Mathf.Max(0, who.Balance);
        int cap = Mathf.Min(who.StartingBalance, cells.Length);
        float now = Time.time;
        LayOutCells(cap);

        // 숫자: 위험이면 빨강으로 천천히 깜빡임
        bool danger = isPlayer && b <= dangerBalance;
        bool red = danger && (now % dangerPeriod) < dangerPeriod * 0.75f;
        Sprite[] set = red ? dangerDigits : digits;
        tensDigit.enabled = b >= 10;
        if (b >= 10) tensDigit.sprite = set[(b / 10) % 10];
        onesDigit.sprite = set[b % 10];
        onesDigit.rectTransform.anchoredPosition = onesHome + new Vector2(b >= 10 ? tensShift : 0f, 0f);

        // 칸: 시작 잔고만큼 보이고, 남은 만큼 켜짐. 방금 바뀐 칸은 깜빡임
        bool flashing = now < flashUntil;
        bool blinkOn = (now % (flashStep * 2f)) < flashStep;
        if (game.IsIntro) bootAt = now;   // 163: 시작 스토리 동안은 숨어 있으므로, 끝나고 보일 때부터 켜지게 미룸
        int booted = bootStep > 0f ? (int)((now - bootAt) / bootStep) : cells.Length;   // 163: 지금까지 켜진 칸 수
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].enabled = i < cap;
            if (i >= cap) continue;
            if (flashing && i >= flashLo && i < flashHi)
                cells[i].sprite = blinkOn ? (flashDown ? cellHit : cellHeal) : cellOff;
            else
                cells[i].sprite = i < b && i < booted ? cellOn : cellOff;
        }

        if (deltaText != null) deltaText.enabled = now < deltaUntil;
        // 117(사용자 "정지일 때 HP 인터페이스가 겹쳐보여"): 전엔 "정지"가 숫자 오른쪽 좁은 자리에 들어가 숫자를 덮었음 →
        // 이름 자리에서 이름과 번갈아 보임(왼쪽 = 나, 오른쪽 = 광대라 누구 보드인지는 그대로 알 수 있음)
        bool showHalt = who.IsHalted && (now % haltPeriod) < haltPeriod * 0.6f;
        if (haltText != null) haltText.enabled = showHalt;
        if (nameText != null) nameText.enabled = !showHalt;
    }
}
