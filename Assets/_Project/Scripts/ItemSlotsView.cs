using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 내 아이템 슬롯 4칸(아이콘·선택 테두리·클릭). 클릭은 1~4 키와 같다.
// item-phone 63: 4칸은 모니터에서 폰 화면(2×2)으로 옮겨 감. item-phone 64: 광대 아이콘은 광대 폰으로.
public class ItemSlotsView : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] Button[] slotButtons;   // 4개
    [SerializeField] Image[] slotFrames;     // 4개 (선택이면 노란 테두리)
    [SerializeField] Image[] slotIcons;      // 4개
    // item-phone 64: 광대 아이템 아이콘(왼쪽 위)은 광대 폰(ClownPhoneView)으로 옮겨 감
    [SerializeField] Sprite slotNormal;
    [SerializeField] Sprite slotSelected;
    // ItemType 순서대로: 차트 분석, 찌라시, 거래 정지, 복권
    [SerializeField] Sprite[] itemIcons;

    [Header("새 칸 표시 (item-phone 65)")]
    [SerializeField] Graphic[] newMarks;      // 4칸 오른쪽 위 작은 "N"(내 폰에서 새로 받은 칸만, 한 번 열었다 닫으면 사라짐)

    [Header("적대적 인수로 고를 수 없는 칸 (takeover 126)")]
    // 투명도는 이 UI에서 안 먹어서(시험으로 확인) 어둡게 곱하는 색으로
    [SerializeField] Color dimTint = new Color(0.3f, 0.3f, 0.35f, 1f);

    [Header("눌림 (ui-revamp 33)")]
    [SerializeField] float pressSeconds = 0.1f;
    Vector2[] slotHomes;
    int lastConfirming = -1;

    void Awake()
    {
        slotHomes = new Vector2[slotFrames.Length];
        for (int i = 0; i < slotFrames.Length; i++) slotHomes[i] = slotFrames[i].rectTransform.anchoredPosition;
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int cell = i;   // 반복 변수 i를 그대로 쓰면 모든 버튼이 마지막 값(4)을 보게 된다 → 칸마다 따로 복사
            // more-items 127: 화면 칸 cell = 실제 칸 번호(스크롤만큼 뒤). 누르는 순간의 스크롤로 계산
            slotButtons[i].onClick.AddListener(() => game.ViewSlot(game.PhoneFirstVisible + cell));   // item-phone 66: 광대 폰이면 보기만
        }
    }

    TMP_Text[] keyLabels;   // more-items 127: 칸 번호 글자(스크롤하면 5~8로 바뀜)

    // polish-fx 131: 마우스를 움직였을 때 올라간 칸으로 금색 틀(움직일 때만 — 키보드로 고른 칸을 가만있는 마우스가 덮지 않게)
    Camera uiCamera;
    bool cameraFound;
    void Update()
    {
        if (game == null || !game.IsPhoneOpen || game.IsConfirming || Mouse.current == null) return;
        if (Mouse.current.delta.ReadValue().sqrMagnitude <= 0f) return;
        if (!cameraFound)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            cameraFound = true;
        }
        Vector2 pos = Mouse.current.position.ReadValue();
        for (int i = 0; i < slotFrames.Length; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(slotFrames[i].rectTransform, pos, uiCamera)) continue;
            game.HoverPhoneSlot(game.PhoneFirstVisible + i);
            return;
        }
    }

    // 칸 왼쪽 위 번호 글자("Key")를 처음 쓸 때 찾아 둠 — 폰이 닫혀 있으면(꺼진 오브젝트) Awake 전에 Refresh가 불릴 수 있어서
    TMP_Text[] KeyLabels()
    {
        if (keyLabels != null) return keyLabels;
        keyLabels = new TMP_Text[slotFrames.Length];
        for (int i = 0; i < slotFrames.Length; i++)
        {
            Transform k = slotFrames[i].transform.Find("Key");
            keyLabels[i] = k != null ? k.GetComponent<TMP_Text>() : null;
        }
        return keyLabels;
    }

    // more-items 127 Q5: 화면에 보이는 4칸은 그대로 두고, 칸 i에 "실제 칸 번호 = 스크롤 첫 칸 + i"를 보여 준다(줄 단위 스크롤)
    public void Refresh(GameManager game)
    {
        int first = game.PhoneFirstVisible;
        TMP_Text[] keys = KeyLabels();
        ShowItems(slotIcons, game.PhoneItems, first);   // item-phone 66: 열린 폰(내 것 또는 광대 것)의 아이템
        // takeover 126 Q4: 적대적 인수로 고르는 중이면 지금 못 쓰는 칸(이미 정지·잔고 가득 등)은 흐리게
        for (int i = 0; i < slotIcons.Length; i++)
        {
            int s = first + i;
            slotIcons[i].color = game.IsTakingOver && s < game.PhoneItems.Count && !game.CanTakeSlot(s) ? dimTint : Color.white;
            if (i < keys.Length && keys[i] != null) keys[i].text = (s + 1).ToString();
        }
        // item-phone 64: 광대 아이템은 ClownPhoneView가 보여 준다

        // item-phone 65: 새로 받은 칸(맨 뒤 PlayerNewItems칸)에 "N" — 내 폰을 볼 때만
        if (newMarks != null)
        {
            int count = game.Player.Items.Count;
            int firstNew = count - game.PlayerNewItems;
            for (int i = 0; i < newMarks.Length; i++)
            {
                int s = first + i;
                if (newMarks[i] != null) newMarks[i].enabled = !game.IsViewingClownPhone && s >= firstNew && s < count;
            }
        }

        // item-phone 63: 칸이 폰 목록 안으로 옮겨 감 → 금색 틀 = Space를 누르면 열릴 칸(PhoneCursor)
        for (int i = 0; i < slotFrames.Length; i++)
        {
            slotFrames[i].sprite = game.PhoneCursor == first + i ? slotSelected : slotNormal;
        }

        // 다른 칸을 확인하기 시작한 순간(1~4 키든 클릭이든) → 그 칸이 1도트 눌림
        // item-phone 63: 칸이 폰 안(꺼져 있을 수 있음)으로 옮겨 감 → 보이지 않을 때는 눌림을 건너뜀(꺼진 오브젝트는 코루틴을 못 돌림)
        int cell = game.ConfirmingSlot - first;   // more-items 127: 실제 칸 번호 → 화면 칸
        if (game.ConfirmingSlot >= 0 && game.ConfirmingSlot != lastConfirming && cell >= 0 && cell < slotFrames.Length && gameObject.activeInHierarchy)
        {
            StartCoroutine(Press(cell));
        }
        lastConfirming = game.ConfirmingSlot;
    }

    // item-phone 63: 칸을 누르면 상세가 열리며 목록이 꺼진다 → 눌림 도중 멈춘 칸이 1도트 내려간 채 남지 않게 제자리로
    void OnDisable()
    {
        if (slotHomes == null) return;
        for (int i = 0; i < slotFrames.Length; i++) slotFrames[i].rectTransform.anchoredPosition = slotHomes[i];
    }

    IEnumerator Press(int slot)
    {
        RectTransform rt = slotFrames[slot].rectTransform;
        rt.anchoredPosition = slotHomes[slot] + new Vector2(0f, -1f);
        yield return new WaitForSeconds(pressSeconds);
        rt.anchoredPosition = slotHomes[slot];
    }

    // 아이템이 있는 칸만 아이콘을 보인다. (int)item = enum 순서 번호 → itemIcons의 같은 번호 그림
    void ShowItems(Image[] icons, IReadOnlyList<ItemType> items, int first)
    {
        for (int i = 0; i < icons.Length; i++)
        {
            bool has = first + i < items.Count;   // more-items 127: 스크롤만큼 뒤의 칸
            icons[i].enabled = has;
            if (has) icons[i].sprite = itemIcons[(int)items[first + i]];
        }
    }
}
