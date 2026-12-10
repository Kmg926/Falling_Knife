using UnityEngine;
using UnityEngine.InputSystem;

// 키 입력을 받아 GameManager에 전달만 한다. 규칙 판정은 하지 않는다.
// 광대 차례 입력은 GameManager가 무시한다.
public class PlayerInputHandler : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] InputActionReference selectAction;
    [SerializeField] InputActionReference executeAction;

    [Header("아이템 (1~4 확인, Esc 취소)")]
    [SerializeField] InputActionReference item1Action;
    [SerializeField] InputActionReference item2Action;
    [SerializeField] InputActionReference item3Action;
    [SerializeField] InputActionReference item4Action;
    [SerializeField] InputActionReference cancelAction;

    void OnEnable()
    {
        selectAction.action.performed += OnSelect;
        executeAction.action.performed += OnExecute;
        item1Action.action.performed += OnItem1;
        item2Action.action.performed += OnItem2;
        item3Action.action.performed += OnItem3;
        item4Action.action.performed += OnItem4;
        cancelAction.action.performed += OnCancel;

        selectAction.action.Enable();
        executeAction.action.Enable();
        item1Action.action.Enable();
        item2Action.action.Enable();
        item3Action.action.Enable();
        item4Action.action.Enable();
        cancelAction.action.Enable();
    }

    void OnDisable()
    {
        selectAction.action.performed -= OnSelect;
        executeAction.action.performed -= OnExecute;
        item1Action.action.performed -= OnItem1;
        item2Action.action.performed -= OnItem2;
        item3Action.action.performed -= OnItem3;
        item4Action.action.performed -= OnItem4;
        cancelAction.action.performed -= OnCancel;

        selectAction.action.Disable();
        executeAction.action.Disable();
        item1Action.action.Disable();
        item2Action.action.Disable();
        item3Action.action.Disable();
        item4Action.action.Disable();
        cancelAction.action.Disable();
    }

    // A·← = -1 (매수), D·→ = +1 (매도)
    void OnSelect(InputAction.CallbackContext context)
    {
        float direction = context.ReadValue<float>();
        // input-consistency 125 C: 폰 목록이 열려 있으면 ←→ = 금색 틀 이동(매수·매도 고르기 대신)
        if (game.IsPhoneOpen && !game.IsConfirming)
        {
            if (direction != 0f) game.MovePhoneCursor(direction > 0 ? 1 : -1);
            return;
        }
        if (direction < 0) game.Select(PlayerAction.Buy);
        else if (direction > 0) game.Select(PlayerAction.Sell);
    }

    void OnExecute(InputAction.CallbackContext context)
    {
        game.Execute();
    }

    // 1~4 키 → 슬롯 0~3 (화면 번호는 1부터, 코드 번호는 0부터)
    void OnItem1(InputAction.CallbackContext context) { game.SelectItem(0); }
    void OnItem2(InputAction.CallbackContext context) { game.SelectItem(1); }
    void OnItem3(InputAction.CallbackContext context) { game.SelectItem(2); }
    void OnItem4(InputAction.CallbackContext context) { game.SelectItem(3); }

    // Esc
    // Esc·우클릭: 아이템 확인 중이면 취소. 아니면 Esc만 일시정지(우클릭은 취소 전용 — 실수로 멈추지 않게).
    void OnCancel(InputAction.CallbackContext context)
    {
        if (game.IsConfirming)
        {
            game.CancelItem();      // item-phone 63: 상세 → 폰 목록
            return;
        }
        // item-phone 63: 폰 목록이 열려 있으면 Esc·우클릭 모두 "폰 닫기"
        if (game.IsPhoneOpen)
        {
            game.ClosePhone();
            return;
        }
        // monitor-trade 43: 모니터 확대 화면이 열려 있으면 Esc·우클릭 모두 "닫기"
        if (game.IsMonitorOpen)
        {
            game.CloseMonitor();
            return;
        }
        // input-consistency 125 E: 일시정지 중에는 우클릭도 Esc처럼 "닫기"(설정 창이면 설정만 닫고, 아니면 계속하기)
        if (context.control.device is Keyboard || game.IsPaused || game.IsSettingsOpen) game.TogglePause();
    }

    // input-consistency 125 C: ↑↓·W/S는 입력 파일에 동작이 없어(게임에선 안 씀) 폰 목록일 때만 직접 읽는다
    void Update()
    {
        // qa 151: 결과 화면 앞 연출은 클릭으로도 건너뜀(result-fx Spec: Space·클릭·Esc)
        if (game.IsEnding && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) game.Execute();
        Keyboard kb = Keyboard.current;
        // more-items 127 Q7: 5~8 키 = 5~8번 칸(2·3라운드 칸이 8개). 1~4는 입력 파일 동작(Item1~4) 그대로
        if (kb != null)
        {
            if (kb.digit5Key.wasPressedThisFrame) game.SelectItem(4);
            else if (kb.digit6Key.wasPressedThisFrame) game.SelectItem(5);
            else if (kb.digit7Key.wasPressedThisFrame) game.SelectItem(6);
            else if (kb.digit8Key.wasPressedThisFrame) game.SelectItem(7);
        }
        if (!game.IsPhoneOpen || game.IsConfirming) return;
        // more-items 127 Q6: 폰 목록에서 휠 = 한 줄 스크롤(아래로 굴리면 아래 줄)
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel < 0f) game.ScrollPhone(1);
            else if (wheel > 0f) game.ScrollPhone(-1);
        }
        if (kb == null) return;
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) game.MovePhoneCursor(-1, true);
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) game.MovePhoneCursor(1, true);
    }
}
