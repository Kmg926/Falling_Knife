using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] TMP_Text statusText;

    [Header("플레이 화면 조각 (Ticket 25)")]                                             // ← 25 추가
    [SerializeField] TerminalView terminalView;                                        // ← 25 추가
    [SerializeField] LeverageView leverageView;                                        // ← 25 추가
    [SerializeField] ClownView clownView;                                              // ← 25 추가

    [Header("정식 UI 조각 (Ticket 26)")]
    [SerializeField] BalanceView playerBalance;
    [SerializeField] BalanceView clownBalance;
    [SerializeField] RoundTurnView roundTurnView;
    [SerializeField] ActionButtonsView actionButtons;
    [SerializeField] ItemSlotsView itemSlots;
    [SerializeField] ItemCloseupPanel closeupPanel;   // Ticket 27
    [SerializeField] ResultPanel resultPanel;          // Ticket 28
    [SerializeField] PausePanel pausePanel;            // Ticket 29
    [SerializeField] DeckRevealView deckReveal;        // ui-revamp 31
    [SerializeField] MonitorZoomPanel monitorZoom;     // monitor-trade 43
    [SerializeField] PhoneView phoneView;              // item-phone 63: 테이블 위 접힌 폰 + 확대된 폰(옛 TableItemsView 자리)
    [SerializeField] ClownPhoneView clownPhone;        // item-phone 64: 광대 폰(광대 아이템 2×2, 사용 반짝임)
    [SerializeField] ClownSpeechView clownSpeech;      // clown-tell 80: 광대 말풍선
    [SerializeField] TurnSpotView turnSpots;       // room-dress 165: 차례인 쪽 벽 조명
    // 피해 때 화면 전체를 덮는 반투명 빨강
    [SerializeField] Image damageFlash;

    [Header("개발용 글자 (F1로 켜고 끔, 최종 빌드 전 제거 #41)")]
    [SerializeField] bool showDevText = false;

    [Header("피해 흔들림 (ui-revamp 33, 제안 7)")]
    [SerializeField] bool screenShake = true;          // 끄면 흔들림 없음(멀미 대비)
    [SerializeField] Transform[] shakeTargets;         // 내가 맞을 때: 화면 전체(PlayArt·Clown·HUD 흔들림 묶음 ShakeRoot). 카메라는 건드리지 않는다
    [SerializeField] Transform[] clownShakeTargets;    // 광대가 맞을 때: 광대 그림만 (monitor-trade 44)
    Transform[] shaking;                               // 지금 흔들고 있는 대상(새로 흔들 때 먼저 제자리로)
    [SerializeField] float shakeSeconds = 0.15f;
    [SerializeField] int shakeDots = 2;
    Vector3[] shakeHomes;
    Coroutine shakeRoutine;

    [Header("광대 맞음: 광대만 빨갛게 (clown-idle 48)")]
    [SerializeField] SpriteRenderer[] clownTintTargets;   // 광대 몸·눈 그림
    [SerializeField] Color clownHitColor = new Color(1f, 0.3f, 0.25f);   // 그림 색에 곱해짐 → 얼굴·옷이 빨갛게
    [SerializeField] int clownHitBlinks = 2;               // flashSeconds 동안 빨강 ↔ 원래 몇 번
    Coroutine clownTintRoutine;

    [Header("화면 반응")]
    [SerializeField] float flashSeconds = 0.2f;
    [SerializeField] Color flashColor = new Color(0.85f, 0.25f, 0.22f);
    // 내 잔고가 이 값 이하면 잔고 줄을 어두운 빨강으로 (긴장 연출)
    [SerializeField] int dangerBalance = 3;
    [SerializeField] string dangerColorHex = "#8A3A34";

    Color normalColor;
    Coroutine flashRoutine;

    // 원래 글자 색을 기억해 둔다(깜빡임 뒤 되돌릴 색).
    void Awake()
    {
        normalColor = statusText.color;
        statusText.enabled = showDevText;
        damageFlash.enabled = false;
        screenShake = GameSettings.Shake;   // title-menu 54: 설정 창의 "화면 흔들림"(끄면 맞아도 안 흔들림)
    }

    // game-settings 91: 게임 중 설정에서 흔들림을 바꾸면 바로
    void OnEnable() { GameSettings.Changed += ReadSettings; }
    void OnDisable() { GameSettings.Changed -= ReadSettings; }
    void ReadSettings() { screenShake = GameSettings.Shake; }

    // F1: 개발용 글자 켜고 끄기. 판정과 상관없는 개발 도구라 PlayerInputHandler를 거치지 않고 키보드를 직접 읽는다.
    // release-prep 103: 편집기와 개발용 빌드(Development Build)에서만 — 최종 빌드에서는 F1이 아무 일도 안 함(#41)
    // 122: Unity 6.6이 DEVELOPMENT_BUILD 표시(#if)를 쓰지 말라고 경고 → 실행 중 확인(Debug.isDebugBuild)으로.
    //      Debug.isDebugBuild = 편집기·개발용 빌드에선 true, 최종 빌드에선 false(뜻은 전과 같음)
    GameManager lastGame;   // result-fx 148: 마지막 Refresh 때 받은 게임

    void Update()
    {
        if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            showDevText = !showDevText;
            statusText.enabled = showDevText;
        }
        // result-fx 148: F9 = 바로 승리, F10 = 바로 패배(결과 연출 시험용, F1과 같이 편집기·개발용 빌드에서만)
        if (Debug.isDebugBuild && Keyboard.current != null && lastGame != null)
        {
            if (Keyboard.current.f9Key.wasPressedThisFrame) lastGame.DebugEnd(true);
            else if (Keyboard.current.f10Key.wasPressedThisFrame) lastGame.DebugEnd(false);
        }
    }

    // 피해: 글자를 잠깐 빨강으로. 이미 깜빡이는 중이면 처음부터 다시.
    // monitor-trade 44: playerHit = 맞은 사람이 나인가 → 나면 화면 전체, 광대면 광대 그림만 흔든다.
    // clown-idle 48: 화면 전체 빨강은 내가 맞을 때만. 광대가 맞으면 광대 그림만 빨갛게 깜빡.
    // result-fx 147: 내가 매수해서 맞으면 광대가 웃음(웃는 얼굴 + 두 번 들썩임)
    public void ClownLaugh() => clownView.Laugh();

    public void FlashDamage(bool playerHit)
    {
        if (playerHit)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }
        else
        {
            if (clownTintRoutine != null) StopCoroutine(clownTintRoutine);
            clownTintRoutine = StartCoroutine(ClownTintRoutine());
            // clown-hurt 145: 광대 잔고가 줄면 얼굴에 검은 그늘 — 마지막 한 방(잔고 0)은 승리 연출(137)이 맡으므로 빼고
            if (lastGame != null && !lastGame.Clown.IsBankrupt) clownView.Hurt();
        }

        Transform[] targets = playerHit ? shakeTargets : clownShakeTargets;
        if (screenShake && targets != null && targets.Length > 0)
        {
            // 흔드는 중이면 앞 대상을 먼저 제자리로 돌려놓고(대상이 바뀔 수 있으므로) 새 대상의 자리를 기억
            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
                for (int i = 0; i < shaking.Length; i++) shaking[i].localPosition = shakeHomes[i];
            }
            shaking = targets;
            shakeHomes = HomesOf(shaking);
            shakeRoutine = StartCoroutine(ShakeRoutine(shakeDots, shakeSeconds));
        }
    }

    // result-fx 146: "생존"이 박힐 때 화면 전체를 피해 흔들림과 같은 무늬로(세기·시간은 부르는 쪽이 정함). 흔들림 끄기 설정을 따름
    public void ShakeScreen(float strength, float seconds)
    {
        if (!screenShake || shakeTargets == null || shakeTargets.Length == 0) return;
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            for (int i = 0; i < shaking.Length; i++) shaking[i].localPosition = shakeHomes[i];
        }
        shaking = shakeTargets;
        shakeHomes = HomesOf(shaking);
        shakeRoutine = StartCoroutine(ShakeRoutine(Mathf.RoundToInt(shakeDots * strength), seconds));
    }

    // 피해 흔들림: 정해진 도트 무늬로 0.15초 흔든 뒤 정확히 제자리(정수 도트라 흐려지지 않음)
    // 146: 세기(dots)·시간(seconds)을 받게 함 — 피해 때는 전과 같은 값(shakeDots, shakeSeconds)
    IEnumerator ShakeRoutine(int dots, float seconds)
    {
        Vector2[] pattern = { new Vector2(dots, 0), new Vector2(-dots, 0), new Vector2(0, dots / 2), new Vector2(-dots / 2, 0) };
        float step = seconds / pattern.Length;
        foreach (Vector2 offset in pattern)
        {
            for (int i = 0; i < shaking.Length; i++)
                shaking[i].localPosition = shakeHomes[i] + new Vector3(offset.x, offset.y, 0f);
            yield return new WaitForSeconds(step);
        }
        for (int i = 0; i < shaking.Length; i++) shaking[i].localPosition = shakeHomes[i];
        shakeRoutine = null;
    }

    static Vector3[] HomesOf(Transform[] targets)
    {
        Vector3[] homes = new Vector3[targets.Length];
        for (int i = 0; i < targets.Length; i++) homes[i] = targets[i].localPosition;
        return homes;
    }

    // 광대 그림 색: 빨강 ↔ 흰색(= 원래 색)을 clownHitBlinks번, 모두 flashSeconds 안에. 끝나면 반드시 흰색.
    // SpriteRenderer.color는 그림 색에 곱해지는 값이라 흰색이면 그림 그대로. Animator는 그림만 바꾸고 색은 안 건드림.
    IEnumerator ClownTintRoutine()
    {
        float half = flashSeconds / (clownHitBlinks * 2);
        for (int n = 0; n < clownHitBlinks; n++)
        {
            SetClownTint(clownHitColor);
            yield return new WaitForSeconds(half);
            SetClownTint(Color.white);
            yield return new WaitForSeconds(half);
        }
        SetClownTint(Color.white);
        clownTintRoutine = null;
    }

    void SetClownTint(Color c)
    {
        if (clownTintTargets == null) return;
        foreach (SpriteRenderer r in clownTintTargets)
            if (r != null) r.color = c;
    }

    IEnumerator FlashRoutine()
    {
        statusText.color = flashColor;
        damageFlash.enabled = true;
        yield return new WaitForSeconds(flashSeconds);
        statusText.color = normalColor;
        damageFlash.enabled = false;
        flashRoutine = null;
    }

    // 상태를 읽어서 글자로만 보여준다. 값을 바꾸지 않는다.
    public void Refresh(GameManager game)
    {
        lastGame = game;   // result-fx 148: F9·F10이 쓸 게임(Update에는 인자가 없어서)
        // 그림 쪽 화면 조각들도 같은 상태를 읽어 다시 그린다.                           // ← 25 추가
        terminalView.Refresh(game);                                                    // ← 25 추가
        leverageView.Refresh(game);                                                    // ← 25 추가
        clownView.Refresh(game);                                                       // ← 25 추가
        playerBalance.Refresh(game);
        clownBalance.Refresh(game);
        roundTurnView.Refresh(game);
        actionButtons.Refresh(game);
        itemSlots.Refresh(game);
        closeupPanel.Refresh(game);
        resultPanel.Refresh(game);
        pausePanel.Refresh(game);
        deckReveal.Refresh(game);
        monitorZoom.Refresh(game);
        phoneView.Refresh(game);
        clownPhone.Refresh(game);
        if (clownSpeech != null) clownSpeech.Refresh(game);   // clown-tell 80
        if (turnSpots != null) turnSpots.Refresh(game);       // room-dress 165

        string choice = game.Selected == PlayerAction.Buy ? "[매수]  매도" : " 매수  [매도]";
        string message = game.IsRevealing ? "공개 중..." : game.LastResult;

        // 결과 줄을 덮지 않고 덧붙인다: 내 직전 결과를 읽을 수 있게.
        if (game.IsClownThinking)
        {
            message += "\n광대 생각 중...";
        }

        // 차트 분석으로 아는 다음 캔들 (플레이어만). 그 캔들이 나오면 GameManager가 지운다.
        if (game.PlayerKnownNext.HasValue)
        {
            string next = game.PlayerKnownNext.Value == Candle.Down ? "하락" : "상승";
            message += $"\n차트 분석: 다음 캔들은 {next}";
        }

        // 아이템 확인 중: 이름·설명·조작 안내
        if (game.IsConfirming)
        {
            ItemType item = game.PhoneItems[game.ConfirmingSlot];   // qa 151: 광대 폰을 볼 땐 광대 목록(내 목록을 읽으면 칸이 모자라 오류)
            message += $"\n확인: {game.ItemName(item)} — {game.ItemDescription(item)} / Space 사용, Esc 취소";

            // 거래 정지는 상대가 이미 정지면 쓸 수 없다고 미리 알려 준다.
            if (item == ItemType.TradingHalt && game.Clown.IsHalted)
            {
                message += " (사용 불가: 상대가 이미 정지 상태)";
            }
            if (GameManager.CannotHeal(game.Player, item)) message += " (사용 불가: 잔고가 가득)";   // heal-items 89
        }

        if (game.IsRoundCleared)
        {
            message += $"\n라운드 {game.RoundNumber} 클리어! - Space로 다음 라운드";
        }
        else if (game.IsFinalVictory)
        {
            message += "\n최종 승리! - 다시하기 버튼";
        }
        else if (game.IsRoundOver)
        {
            message += "\n패배... - 다시하기 버튼";
        }

        // 내 잔고가 위험하면 잔고 줄 전체를 어두운 빨강으로 감싼다(TMP 색 태그).
        string balanceLine = $"잔고  플레이어 {game.Player.Balance}{HaltMark(game.Player)} / 광대 {game.Clown.Balance}{HaltMark(game.Clown)}";
        if (game.Player.Balance <= dangerBalance)
        {
            balanceLine = $"<color={dangerColorHex}>{balanceLine}</color>";
        }

        statusText.text =
            $"라운드 {game.RoundNumber} / {game.RoundCount}\n" +
            $"차례: {game.Current.Name}\n" +
            $"선택: {choice}\n" +
            $"{balanceLine}\n" +
            $"레버리지 {game.Leverage.Value}\n" +
            $"남은 캔들  하락 {game.Deck.RemainingDown} / 상승 {game.Deck.RemainingUp}\n" +
            $"아이템  나: {ItemList(game, game.Player, true)} / 광대: {ItemList(game, game.Clown, false)}\n" +
            $"{message}";
    }

    // 거래 정지 상태면 잔고 옆에 붙일 표시.
    string HaltMark(Participant who)
    {
        return who.IsHalted ? " (정지)" : "";
    }

    // 아이템 이름을 쉼표로 잇는다. 내 것은 키 번호(1~4)를 앞에 붙인다. 없으면 "-".
    string ItemList(GameManager game, Participant who, bool withKeys)
    {
        if (who.Items.Count == 0) return "-";

        List<string> names = new List<string>();
        for (int i = 0; i < who.Items.Count; i++)
        {
            string name = game.ItemName(who.Items[i]);
            names.Add(withKeys ? $"{i + 1} {name}" : name);
        }
        return string.Join(", ", names);
    }
}