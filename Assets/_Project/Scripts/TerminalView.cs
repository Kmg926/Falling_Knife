using System.Collections;
using TMPro;
using UnityEngine;

// GE코인 주식 모니터(stock-screen 40, 전에는 단말기). GameManager 상태를 읽기만 한다(판정은 바꾸지 않음).
// stock-screen 154: 칸 하나에 뜻 하나 — 시간이 오른쪽에서 왼쪽으로 흐른다.
//   가운데 "다음" = 이제 나올 캔들. 모르면 ?, 차트 분석으로 알면 비쳐 보임. 공개도 이 자리에서.
//   왼쪽 "직전"  = 마지막으로 공개된 캔들(어둡게).
//   찌라시로 버린 캔들은 가운데에서 X가 찍히고 떨어져 사라진다("직전"이 되지 않음).
// (전: 가운데에 지난 캔들과 버린 캔들이 같은 모양으로 남고, 오른쪽 작은 창에 다음 캔들)
public class TerminalView : MonoBehaviour
{
    [SerializeField] TMP_Text resultText;         // 결과 글자(광대 왼쪽 벽)
    [SerializeField] TMP_Text titleText;          // 모니터 위 줄: 평소 "GE코인", 광대 공개 중 "광대 매수"/"광대 매도" (monitor-trade 43)

    [Header("가운데 \"다음\" 칸 (stock-screen 154)")]
    [SerializeField] SpriteRenderer emptyCandle;  // 다음 캔들 자리(기준점 가운데). Scene에 놓인 곳 = 화면 한가운데
    [SerializeField] Sprite unknownSprite;        // 모름: 회색 빈 캔들 + ?
    [SerializeField] Sprite knownUp;              // 차트 분석으로 앎: 비쳐 보이는 초록·빨강
    [SerializeField] Sprite knownDown;
    [SerializeField] SpriteRenderer shownCandle;  // 공개되어 꽉 찬 캔들. 빈 캔들 위에 덮여 채워짐
    [SerializeField] Sprite shownUpSprite;        // 기준점이 아래 → 세로 크기를 키우면 위로 자람
    [SerializeField] Sprite shownDownSprite;      // 기준점이 위 → 아래로 자람

    [Header("왼쪽 \"직전\" 칸 (stock-screen 154)")]
    [SerializeField] SpriteRenderer lastCandle;   // Scene에 놓인 가로 자리 = "직전" 자리
    [SerializeField] TMP_Text lastLabel;          // "직전" 글자(직전 캔들이 있을 때만)
    [SerializeField] Color lastColor = new Color(0.5f, 0.5f, 0.5f, 1f);   // 지나간 것이라 어둡게
    [SerializeField] float holdSeconds = 0.45f;   // 공개 결과를 가운데에서 보여 주는 시간
    [SerializeField] float slideSeconds = 0.25f;  // 가운데 → 직전 자리, 새 빈 캔들 들어오기

    [Header("찌라시로 버리기 (stock-screen 154)")]
    [SerializeField] SpriteRenderer discardMark;  // X
    [SerializeField] float stampDelay = 0.3f;     // 무엇이었는지 보인 뒤 X가 찍히기까지
    [SerializeField] float stampHold = 0.7f;      // X가 찍힌 채 보이는 시간

    [Header("빈 캔들이 깜빡이다 채워지는 공개 (stock-screen 153)")]
    [SerializeField] Sprite emptyUp;              // 초록 테두리
    [SerializeField] Sprite emptyDown;            // 빨강 테두리
    [SerializeField] float blinkShare = 0.85f;    // 공개 시간 중 깜빡이는 몫(나머지 = 채워지기)
    [SerializeField] int blinkCount = 9;          // 깜빡이는 동안 보이는 색의 수

    [Header("결과 순간 번쩍 (stock-screen 47)")]
    [SerializeField] SpriteRenderer flashOutline; // 공개 캔들의 자식: 하얀 테두리
    [SerializeField] Sprite flashUp;              // 테두리(기준점 아래 = 상승 캔들과 같음)
    [SerializeField] Sprite flashDown;            // 테두리(기준점 위 = 하락 캔들과 같음)
    [SerializeField] SpriteRenderer baselineFlash;// 기준선을 잠깐 밝게
    [SerializeField] float flashSeconds = 0.1f;

    GameManager game;
    Coroutine stage;        // 지금 도는 장면(공개·밀려나기·버리기 중 하나)
    Coroutine flashRoutine;
    Vector2 center;         // "다음" 자리
    float lastX;            // "직전" 가로 자리
    Candle? last;           // "직전" 캔들
    public Candle? Last => last;   // stock-screen 155: 확대 화면도 같은 "직전"을 보여 줌
    Candle? shownKnown;     // 지난 Refresh 때 알고 있던 다음 캔들
    bool wasRevealing;
    int lastRumorCount;     // qa 151

    void Awake()
    {
        center = emptyCandle.transform.localPosition;
        lastX = lastCandle.transform.localPosition.x;
    }

    public void Refresh(GameManager game)
    {
        this.game = game;
        // monitor-trade 42 (#59): 남은 개수·덱 구성은 숫자로 보여 주지 않는다(덱을 채울 때 캔들 색으로만).

        // monitor-trade 43 (Spec 제안 8): 광대는 모니터를 열지 않으므로, 광대가 고른 행동을 공개 동안 내 모니터 위 줄에 보여 준다.
        // 광대가 무엇을 골랐는지는 결과 글자에도 나오므로 공개 전에 보여도 규칙 문제 없음(결과는 캔들이 정함).
        bool clownTrading = game.IsRevealing && game.Current == game.Clown;
        titleText.text = clownTrading ? (game.Selected == PlayerAction.Buy ? "광대 매수" : "광대 매도") : "GE코인";

        // 무엇이 "막" 일어났나: 지난번 Refresh와 견줘서 안다. 새 장면이 시작되면 앞 장면은 끝난 모양으로 건너뛴다.
        bool rumor = game.RumorCount != lastRumorCount;
        bool newlyKnown = game.PlayerKnownNext.HasValue && game.PlayerKnownNext != shownKnown;
        if (!game.ShownCandle.HasValue)           // 새 라운드: 아직 나온 캔들이 없음
        {
            last = null;
            StopStage();
        }
        if (game.IsRevealing && !wasRevealing) Play(Reveal(game.ShownCandle.Value, game.RevealSeconds));
        else if (!game.IsRevealing && wasRevealing && game.ShownCandle.HasValue) Play(Settle(game.ShownCandle.Value));
        else if (rumor && game.ShownCandle.HasValue) Play(Discard(game.ShownCandle.Value));
        else if (stage == null)
        {
            ShowIdle();
            if (newlyKnown) StartFlash(game.PlayerKnownNext.Value);   // 차트 분석: 그 자리에서 번쩍하며 비쳐 보임
        }
        wasRevealing = game.IsRevealing;
        lastRumorCount = game.RumorCount;
        shownKnown = game.PlayerKnownNext;

        // clown-tell 81: 결과 글자(9시 방향)는 쓰지 않는다 — 결과는 피해 깜빡임·잔고·불꽃·캔들 색과 광대 말풍선으로 보인다(Grilling Q3).
        // 글자 오브젝트는 Scene에서 꺼 두고, 혹시 켜져 있어도 비워 둔다.
        if (resultText != null) resultText.text = "";
    }

    void Play(IEnumerator routine)
    {
        StopStage();
        stage = StartCoroutine(routine);
    }

    // 도는 장면을 멈추고 끝난 모양으로(빨리 행동해도 반쯤 밀린 캔들이 남지 않게)
    void StopStage()
    {
        if (stage != null) StopCoroutine(stage);
        stage = null;
        ShowIdle();
    }

    // 평소 모양: 왼쪽 직전 + 가운데 다음
    void ShowIdle()
    {
        shownCandle.enabled = false;
        shownCandle.color = Color.white;
        discardMark.enabled = false;
        lastCandle.enabled = last.HasValue;
        lastLabel.enabled = last.HasValue;
        if (last.HasValue) PutBig(lastCandle, last.Value, lastX, 0f);
        lastCandle.color = lastColor;
        Candle? known = game.PlayerKnownNext;
        emptyCandle.enabled = true;
        emptyCandle.sprite = !known.HasValue ? unknownSprite : known.Value == Candle.Up ? knownUp : knownDown;
        emptyCandle.color = Color.white;
        emptyCandle.transform.localPosition = center;
    }

    // stock-screen 153: 가운데의 빈 캔들이 빨강 ↔ 초록으로 깜빡이다가 결과로 채워진다.
    // 앞 85%: 빠르게 바뀌다 점점 느려짐. 처음 색이 무작위라 마지막에 멈춘 색도 무작위 → 보고 있어도 결과를 알 수 없음.
    // 뒤 15%: 테두리가 결과 색이 되고 속이 채워짐(상승은 아래에서 위로, 하락은 위에서 아래로 — 그림의 기준점이 정함).
    IEnumerator Reveal(Candle candle, float seconds)
    {
        int rows = Mathf.RoundToInt(shownUpSprite.rect.height);   // 그림 높이(새 도트 줄 수)
        float blinkEnd = seconds * blinkShare;
        int first = Random.Range(0, 2);
        PutBig(shownCandle, candle, center.x, 0f);
        float start = Time.time;   // 시작 시각과의 차이로 잼: 시작 프레임이 느려도 결과가 일찍 보이지 않게
        float t = 0f;
        while (t < blinkEnd)
        {
            float left = 1f - t / blinkEnd;                                  // 1 → 0
            int step = Mathf.FloorToInt(blinkCount * (1f - left * left));    // 처음엔 빨리, 끝엔 천천히 늘어남
            emptyCandle.sprite = (first + step) % 2 == 0 ? emptyUp : emptyDown;
            yield return null;
            t = Time.time - start;
        }
        emptyCandle.sprite = candle == Candle.Up ? emptyUp : emptyDown;
        shownCandle.enabled = true;
        while (true)   // 끝은 GameManager가 정함(공개가 끝나면 Refresh가 Settle로 바꿈)
        {
            // 줄 수로 끊어(새 도트 1줄 단위) 흐려지지 않게
            float fill = Mathf.Clamp01((t - blinkEnd) / Mathf.Max(0.01f, seconds - blinkEnd));
            shownCandle.transform.localScale = new Vector3(1f, Mathf.Ceil(fill * rows) / rows, 1f);
            yield return null;
            t = Time.time - start;
        }
    }

    // 공개가 끝남: 번쩍 → 잠깐 보여 줌 → 왼쪽 "직전" 자리로 밀려나고, 새 빈 캔들이 오른쪽에서 들어옴
    IEnumerator Settle(Candle candle)
    {
        Candle? old = last;
        last = candle;                            // 먼저 바꿔 둔다: 중간에 다음 행동이 시작돼도 StopStage가 맞는 모양을 그림
        lastCandle.enabled = lastLabel.enabled = old.HasValue;
        if (old.HasValue) PutBig(lastCandle, old.Value, lastX, 0f);
        emptyCandle.enabled = false;
        PutBig(shownCandle, candle, center.x, 0f);
        shownCandle.enabled = true;
        StartFlash(candle);
        yield return new WaitForSeconds(holdSeconds);

        for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
        {
            float k = Tween.EaseOutCubic(t / slideSeconds);
            PutBig(shownCandle, candle, Mathf.Lerp(center.x, lastX, k), 0f);
            shownCandle.color = Color.Lerp(Color.white, lastColor, k);
            if (old.HasValue) PutBig(lastCandle, old.Value, lastX - 10f * k, 0f);
            lastCandle.color = Fade(lastColor, 1f - k);
            yield return null;
        }
        yield return NextSlidesIn();
    }

    // 찌라시: 다음 캔들이 드러남 → X → 아래로 떨어지며 사라짐 → 새 빈 캔들
    IEnumerator Discard(Candle candle)
    {
        emptyCandle.enabled = false;
        PutBig(shownCandle, candle, center.x, 0f);
        shownCandle.enabled = true;
        StartFlash(candle);
        yield return new WaitForSeconds(stampDelay);

        discardMark.transform.localPosition = center;
        discardMark.color = Color.white;
        discardMark.enabled = true;
        yield return new WaitForSeconds(stampHold);

        for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
        {
            float k = t / slideSeconds;
            float drop = -10f * k * k;            // 점점 빨리 떨어짐
            PutBig(shownCandle, candle, center.x, drop);
            discardMark.transform.localPosition = new Vector3(center.x, Snap(center.y + drop), 0f);
            shownCandle.color = discardMark.color = Fade(Color.white, 1f - k);
            yield return null;
        }
        yield return NextSlidesIn();
    }

    // 새 "다음" 캔들이 오른쪽에서 들어와 가운데에 선다
    IEnumerator NextSlidesIn()
    {
        ShowIdle();
        for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
        {
            float k = Tween.EaseOutCubic(t / slideSeconds);
            emptyCandle.transform.localPosition = new Vector3(Snap(center.x + 14f * (1f - k)), center.y, 0f);
            emptyCandle.color = Fade(Color.white, k);
            yield return null;
        }
        stage = null;
        ShowIdle();
    }

    // 꽉 찬 캔들을 한가운데가 기준선에 오게 놓음. 상승 그림은 기준점이 아래 끝, 하락 그림은 위 끝 → 반 길이만큼 옮김
    void PutBig(SpriteRenderer target, Candle candle, float x, float offsetY)
    {
        bool up = candle == Candle.Up;
        float half = shownUpSprite.bounds.size.y / 2f;
        target.sprite = up ? shownUpSprite : shownDownSprite;
        target.transform.localPosition = new Vector3(Snap(x), Snap(center.y + offsetY) + (up ? -half : half), 0f);
        target.transform.localScale = Vector3.one;
    }

    // 새 도트(0.5칸) 자리에 맞춤
    static float Snap(float v) => Mathf.Round(v * 2f) / 2f;
    static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, c.a * alpha);

    // 가운데 캔들 하얀 테두리 + 기준선 밝게 0.1초. 장면과 따로 돌아 장면이 바뀌어도 안 끊김
    void StartFlash(Candle candle)
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        PutBig(shownCandle, candle, center.x, 0f);   // 테두리는 공개 캔들의 자식이라 자리를 먼저 맞춤
        flashRoutine = StartCoroutine(Flash(candle));
    }

    IEnumerator Flash(Candle candle)
    {
        if (flashOutline != null)
        {
            flashOutline.sprite = candle == Candle.Up ? flashUp : flashDown;
            flashOutline.enabled = true;
        }
        if (baselineFlash != null) baselineFlash.enabled = true;
        yield return new WaitForSeconds(flashSeconds);
        if (flashOutline != null) flashOutline.enabled = false;
        if (baselineFlash != null) baselineFlash.enabled = false;
        flashRoutine = null;
    }
}
