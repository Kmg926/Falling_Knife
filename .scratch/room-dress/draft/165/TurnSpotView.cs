using UnityEngine;

// room-dress 165(2026-12-11, 사용자 "스포트라이트 전등 써먹을 곳" → 차례 표시): 차례인 사람의 잔고 보드를 벽 조명이 비춘다. 읽기만 한다.
// - 내 차례 = 왼쪽, 광대 차례 = 오른쪽. 시작 스토리 중이거나 라운드가 끝나면 둘 다 꺼짐.
// - 거래 정지로 건너뛰면: 그 사람 조명이 켜지려다 지직거리며 꺼지고, 다시 차례인 사람 조명이 켜짐.
public class TurnSpotView : MonoBehaviour
{
    [SerializeField] SpriteRenderer mySpot;      // 켜진 렌즈 + 빛. 투명도가 밝기
    [SerializeField] SpriteRenderer clownSpot;
    [SerializeField] float onSeconds = 0.25f;    // 꺼짐 → 켜짐
    [SerializeField] float offSeconds = 0.12f;   // 켜짐 → 꺼짐
    [SerializeField] float sputterStep = 0.07f;  // 지직거림 한 칸의 길이
    [SerializeField] float[] sputter = { 0.8f, 0f, 0.5f, 0f, 0f, 0.7f, 0.2f, 0f, 0.35f, 0f };   // 칸마다 밝기

    GameManager game;
    Participant player, clown;                   // 라운드가 바뀌면 새 사람이 됨 → 정지가 풀린 것으로 잘못 보지 않게 기억
    bool playerHalted, clownHalted;              // 지난번 Refresh 때 정지 상태였나
    float myLight, clownLight;                   // 지금 밝기 0~1
    SpriteRenderer sputtering;                   // 지직거리는 조명(없으면 null)
    float sputterAt;

    void Awake()
    {
        Show(mySpot, 0f);
        Show(clownSpot, 0f);
    }

    public void Refresh(GameManager game)
    {
        this.game = game;
        // 정지는 차례를 건너뛸 때만 풀린다 → 같은 사람이 "정지였다가 풀림" = 방금 건너뜀
        if (game.Player == player && playerHalted && !game.Player.IsHalted) Sputter(mySpot);
        if (game.Clown == clown && clownHalted && !game.Clown.IsHalted) Sputter(clownSpot);
        player = game.Player;
        clown = game.Clown;
        playerHalted = player.IsHalted;
        clownHalted = clown.IsHalted;
    }

    void Sputter(SpriteRenderer spot)
    {
        sputtering = spot;
        sputterAt = Time.time;
    }

    void Update()
    {
        if (game == null) return;
        bool off = game.IsIntro || game.IsRoundOver;
        int step = (int)((Time.time - sputterAt) / Mathf.Max(0.01f, sputterStep));
        if (off || step >= sputter.Length) sputtering = null;

        bool mine = game.Current == game.Player;
        bool steady = !off && sputtering == null;   // 지직거리는 동안은 차례인 쪽도 잠깐 꺼 둠
        myLight = Step(myLight, steady && mine);
        clownLight = Step(clownLight, steady && !mine);
        Show(mySpot, sputtering == mySpot ? sputter[step] : myLight);
        Show(clownSpot, sputtering == clownSpot ? sputter[step] : clownLight);
    }

    float Step(float now, bool on)
    {
        float seconds = Mathf.Max(0.01f, on ? onSeconds : offSeconds);
        return Mathf.MoveTowards(now, on ? 1f : 0f, Time.deltaTime / seconds);
    }

    static void Show(SpriteRenderer spot, float light)
    {
        Color c = spot.color;
        c.a = light;
        spot.color = c;
    }
}
