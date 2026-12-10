using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// monitor-trade 43: 내 모니터 확대 화면(매수·매도를 고르는 곳)과, 테이블 위 모니터의 "열 수 있음" 표시.
// 판정은 하지 않는다 — 열기·닫기를 GameManager에 알리고, 상태를 읽어 보여 줄 뿐.
// stock-screen 155: 테이블 모니터와 같은 CRT 틀, 같은 배치(왼쪽 "직전", 가운데 "다음"), 열 때 화면이 켜지는 연출.
public class MonitorZoomPanel : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] GameObject root;              // 어둡게 + 확대 화면(버튼·글자 포함)
    [SerializeField] GameObject mainGroup;         // monitor-trade 44: 첫 화면. 아이템 상세가 열리면 숨김
    [SerializeField] Button backdrop;              // 어두운 바깥 클릭 = 닫기
    [SerializeField] Button monitorButton;         // 테이블 위 내 모니터 자리의 투명 버튼 = 열기
    [SerializeField] SpriteRenderer outline;       // 열 수 있을 때 금색 테두리

    [Header("가운데 \"다음\" (stock-screen 154·155: 테이블 모니터와 같은 뜻의 큰 그림)")]
    [SerializeField] Image nextCandle;
    [SerializeField] Sprite unknownSprite;         // 모름 = 회색 빈 캔들 ?
    [SerializeField] Sprite upSprite;              // 차트 분석으로 앎 = 비쳐 보이는 캔들
    [SerializeField] Sprite downSprite;

    [Header("왼쪽 \"직전\" (stock-screen 155)")]
    [SerializeField] TerminalView terminal;        // 직전 캔들이 무엇인지 아는 쪽(테이블 모니터)
    [SerializeField] GameObject lastGroup;         // 캔들 + "직전" 글자. 아직 없으면 통째로 숨김
    [SerializeField] Image lastCandle;
    [SerializeField] Sprite lastUpSprite;
    [SerializeField] Sprite lastDownSprite;

    [Header("화면 켜지기 (stock-screen 155)")]
    [SerializeField] RectTransform shutterTop;     // 화면 위 절반을 덮는 검은 판(위로 줄어듦)
    [SerializeField] RectTransform shutterBottom;  // 아래 절반(아래로 줄어듦)
    [SerializeField] Image glowLine;               // 가운데 밝은 가로줄
    [SerializeField] float lineSeconds = 0.06f;    // 줄만 보이는 시간
    [SerializeField] float openSeconds = 0.14f;    // 위아래로 펼쳐지는 시간

    bool wasOpen;
    float shutterHeight;
    Coroutine powerOn;

    void Awake()
    {
        shutterHeight = shutterTop.sizeDelta.y;
        SetShutter(0f);
        backdrop.onClick.AddListener(() => game.CloseMonitor());
        monitorButton.onClick.AddListener(() => game.OpenMonitor());
    }

    public void Refresh(GameManager game)
    {
        root.SetActive(game.IsMonitorOpen);
        // monitor-trade 44: 아이템을 고르면 첫 화면은 숨김
        mainGroup.SetActive(!game.IsConfirming);

        // 열 수 있을 때만 금색 테두리·클릭 가능(깜빡임 없음, Spec 제안 5). item-phone 66: "Space" 안내 글은 없앰(게임 안 조작 안내 줄이기)
        bool can = game.CanOpenMonitor;
        outline.enabled = can;
        monitorButton.interactable = can;

        // 가운데: 차트 분석으로 알면 그 캔들, 모르면 "?"
        Candle? known = game.PlayerKnownNext;
        nextCandle.sprite = !known.HasValue ? unknownSprite : known.Value == Candle.Up ? upSprite : downSprite;

        // 왼쪽: 테이블 모니터와 같은 직전 캔들
        Candle? last = terminal.Last;
        lastGroup.SetActive(last.HasValue);
        if (last.HasValue) lastCandle.sprite = last.Value == Candle.Up ? lastUpSprite : lastDownSprite;

        // 막 열렸을 때 한 번만 켜지는 연출. 보기만 하는 판이라 버튼·키는 바로 눌린다
        if (game.IsMonitorOpen && !wasOpen)
        {
            if (powerOn != null) StopCoroutine(powerOn);
            powerOn = StartCoroutine(PowerOn());
        }
        wasOpen = game.IsMonitorOpen;
    }

    // 브라운관이 켜지듯: 검은 화면에 밝은 가로줄 → 위아래로 펼쳐짐
    IEnumerator PowerOn()
    {
        SetShutter(1f);
        yield return new WaitForSeconds(lineSeconds);
        for (float t = 0f; t < openSeconds; t += Time.deltaTime)
        {
            SetShutter(1f - Tween.EaseOutCubic(t / openSeconds));
            yield return null;
        }
        SetShutter(0f);
        powerOn = null;
    }

    // closed: 1 = 다 덮음, 0 = 다 열림. 0.5칸(새 도트) 단위로 끊음
    void SetShutter(float closed)
    {
        float h = Mathf.Round(shutterHeight * closed * 2f) / 2f;
        shutterTop.sizeDelta = new Vector2(shutterTop.sizeDelta.x, h);
        shutterBottom.sizeDelta = new Vector2(shutterBottom.sizeDelta.x, h);
        glowLine.enabled = closed > 0.5f;
    }
}
