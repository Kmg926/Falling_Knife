using System.Collections.Generic;

// 광대가 할 일 하나: 아이템을 쓰거나, 매수/매도를 한다.
public struct ClownMove
{
    public bool UsesItem;
    public ItemType Item;
    public ItemType Target;   // takeover 126: 적대적 인수로 플레이어에게서 빼앗아 바로 쓸 아이템
    public PlayerAction Action;

    public static ClownMove UseItem(ItemType item)
    {
        return new ClownMove { UsesItem = true, Item = item };
    }

    public static ClownMove Takeover(ItemType target)
    {
        return new ClownMove { UsesItem = true, Item = ItemType.Takeover, Target = target };
    }

    public static ClownMove Act(PlayerAction action)
    {
        return new ClownMove { UsesItem = false, Action = action };
    }
}

// 광대의 "판단"만 한다. 기억할 상태가 없어서 Scene에 붙이지 않는다(static).
// GDD 광대 규칙 ①~④ 순서. 아이템을 하나 쓰면 GameManager가 다시 물어본다(①부터 다시).
public static class ClownAI
{
    public static ClownMove Decide(int remainingDown, int remainingUp, IReadOnlyList<ItemType> items,
                                   int balance, bool opponentHalted, Candle? knownNext, int lotteryThreshold,
                                   int maxBalance,   // heal-items 90: 회복 상한(= 시작 잔고)
                                   IReadOnlyList<ItemType> playerItems = null)   // takeover 126: 빼앗을 수 있는 플레이어 아이템
    {
        // ①′ flip-item 101: 다음이 하락인 걸 알고 작전이 있으면 → 작전(뒤집은 뒤 다시 물으면 상승을 아니까 ①에서 매수)
        if (knownNext.HasValue && knownNext.Value == Candle.Down && Has(items, ItemType.Flip)) return ClownMove.UseItem(ItemType.Flip);

        // ① 차트 분석으로 다음 캔들을 알면 그대로: 상승이면 매수, 하락이면 매도
        if (knownNext.HasValue)
        {
            return ClownMove.Act(knownNext.Value == Candle.Up ? PlayerAction.Buy : PlayerAction.Sell);
        }
        if (Has(items, ItemType.ChartAnalysis)) return ClownMove.UseItem(ItemType.ChartAnalysis);

        // ② 거래 정지가 있고 플레이어가 정지 상태가 아니면 사용
        if (Has(items, ItemType.TradingHalt) && !opponentHalted) return ClownMove.UseItem(ItemType.TradingHalt);

        // ②′ takeover 126 Q8: 적대적 인수가 있고 플레이어에게 지금 쓸모 있는 아이템이 있으면 빼앗아 바로 씀(없으면 안 씀)
        if (Has(items, ItemType.Takeover) && playerItems != null)
        {
            ItemType? target = PickTakeoverTarget(playerItems, balance, opponentHalted, knownNext, lotteryThreshold, maxBalance);
            if (target.HasValue) return ClownMove.Takeover(target.Value);
        }

        // ③-1 heal-items 90: 잔고가 기준값 이하이고 회복 아이템(배당금)이 있으면 사용(복권보다 먼저 — 확실한 회복이 운보다 앞). 가득이면 쓰지 않음.
        if (balance <= lotteryThreshold && balance < maxBalance && Has(items, ItemType.Dividend)) return ClownMove.UseItem(ItemType.Dividend);
        // ③-2 risk-bond 121: 위험 채권(전 구제 금융, 50% +2 / 50% −1)은 잔고가 기준값 이하일 때 "마지막 희망"으로(Grilling Q7).
        //      단 잔고 1이면 지면 바로 파산이라 쓰지 않음(2 이상일 때만)
        if (balance <= lotteryThreshold && balance >= 2 && Has(items, ItemType.Bailout)) return ClownMove.UseItem(ItemType.Bailout);
        // ③ 잔고가 기준값 이하이고 복권이 있으면 사용 (GDD는 잔고 1, gdd-changes #32)
        if (balance <= lotteryThreshold && Has(items, ItemType.Lottery)) return ClownMove.UseItem(ItemType.Lottery);

        // ④ 남은 덱의 하락 비율 50% 이상이면 찌라시(있으면) 또는 매도, 미만이면 매수
        int total = remainingDown + remainingUp;
        if (total == 0) return ClownMove.Act(PlayerAction.Buy);    // 안전장치

        float downRatio = (float)remainingDown / total;
        if (downRatio >= 0.5f)
        {
            if (Has(items, ItemType.Rumor)) return ClownMove.UseItem(ItemType.Rumor);
            return ClownMove.Act(PlayerAction.Sell);
        }
        return ClownMove.Act(PlayerAction.Buy);
    }

    // takeover 126 Q8: 광대가 플레이어 폰에서 빼앗아 "지금 바로" 쓸 아이템. 쓸모 있는 것만, 이 순서로 첫 번째.
    // 작전은 다음 캔들을 모르면 오히려 독이라 고르지 않음. 적대적 인수는 플레이어에게 다른 아이템이 남을 때만(연쇄로 하나 더 빼앗음).
    // 고를 게 없으면 null(GameManager가 연쇄 인수 때도 이 함수로 다음 것을 고름)
    public static ItemType? PickTakeoverTarget(IReadOnlyList<ItemType> playerItems, int balance, bool opponentHalted,
                                               Candle? knownNext, int lotteryThreshold, int maxBalance)
    {
        if (!knownNext.HasValue && Has(playerItems, ItemType.ChartAnalysis)) return ItemType.ChartAnalysis;
        if (!opponentHalted && Has(playerItems, ItemType.TradingHalt)) return ItemType.TradingHalt;
        if (Has(playerItems, ItemType.Rumor)) return ItemType.Rumor;
        if (balance < maxBalance && Has(playerItems, ItemType.Dividend)) return ItemType.Dividend;
        if (balance <= lotteryThreshold && balance >= 2 && Has(playerItems, ItemType.Bailout)) return ItemType.Bailout;
        if (balance <= lotteryThreshold && Has(playerItems, ItemType.Lottery)) return ItemType.Lottery;
        if (Has(playerItems, ItemType.Takeover))
        {
            // 연쇄: 인수를 빼앗은 뒤 남은 것에서 또 쓸모 있는 게 있을 때만(아니면 빼앗아도 버리게 됨)
            var rest = new List<ItemType>(playerItems);
            rest.Remove(ItemType.Takeover);
            if (PickTakeoverTarget(rest, balance, opponentHalted, knownNext, lotteryThreshold, maxBalance).HasValue) return ItemType.Takeover;
        }
        return null;
    }

    static bool Has(IReadOnlyList<ItemType> items, ItemType item)
    {
        foreach (ItemType i in items)
        {
            if (i == item) return true;
        }
        return false;
    }
}
