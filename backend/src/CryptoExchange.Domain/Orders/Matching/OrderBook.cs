namespace CryptoExchange.Domain.Orders.Matching;

/// <summary>
/// 單一交易對之純領域記憶體盤口與撮合引擎。
/// 實作「價格優先、時間優先（Price-Time Priority）」並支援 Memento 快照回滾，
/// 確保若 PostgreSQL 交易失敗 Rollback，記憶體盤口能無損還原。
/// </summary>
public sealed class OrderBook
{
    private readonly SortedDictionary<decimal, LinkedList<OrderBookEntry>> _asks = new();
    private readonly SortedDictionary<decimal, LinkedList<OrderBookEntry>> _bids =
        new(Comparer<decimal>.Create((left, right) => right.CompareTo(left)));
    private readonly Dictionary<Guid, (OrderSide Side, decimal Price)> _orderIndex = new();

    private long _nextSequenceNumber;

    public string Symbol { get; }

    public decimal LastPrice { get; private set; }

    public OrderBook(string symbol, decimal initialPrice)
    {
        Symbol = symbol.Trim().ToUpperInvariant();
        LastPrice = initialPrice;
    }

    public void UpdateLastPrice(decimal price)
    {
        if (price > 0m)
        {
            LastPrice = price;
        }
    }

    /// <summary>
    /// 預演撮合（不修改盤口），讓應用層在開始 DB 交易前即可知道所有會涉及的對手方 AccountId，
    /// 以便先依固定順序對 PostgreSQL wallet_balances 加上悲觀鎖 SELECT ... FOR UPDATE。
    /// </summary>
    public MatchPlan SimulateMatch(
        Guid incomingAccountId,
        OrderSide incomingSide,
        OrderType incomingType,
        decimal limitPrice,
        decimal quantity)
    {
        SortedDictionary<decimal, LinkedList<OrderBookEntry>> oppositeBook = GetOppositeBook(incomingSide);
        List<MatchExecution> executions = [];
        decimal remaining = quantity;

        foreach (KeyValuePair<decimal, LinkedList<OrderBookEntry>> priceLevel in oppositeBook)
        {
            if (remaining <= 0m)
            {
                break;
            }

            bool isPriceCrossed = IsPriceCrossed(incomingSide, incomingType, limitPrice, priceLevel.Key);

            if (!isPriceCrossed)
            {
                break;
            }

            foreach (OrderBookEntry maker in priceLevel.Value)
            {
                if (remaining <= 0m)
                {
                    break;
                }

                // 防止自成交（Self-Trade Prevention）
                if (maker.AccountId == incomingAccountId)
                {
                    continue;
                }

                decimal fillQuantity = Math.Min(remaining, maker.RemainingQuantity);

                executions.Add(new MatchExecution(
                    maker.OrderId,
                    maker.AccountId,
                    maker.Price,
                    fillQuantity));

                remaining -= fillQuantity;
            }
        }

        bool shouldRestOnBook = incomingType == OrderType.Limit && remaining > 0m;

        return new MatchPlan(executions, remaining, shouldRestOnBook);
    }

    /// <summary>
    /// 將已驗證的撮合結果實際套用至記憶體盤口。
    /// </summary>
    public void ApplyMatchResult(Order incomingOrder, MatchPlan matchPlan)
    {
        foreach (MatchExecution execution in matchPlan.Executions)
        {
            ConsumeMakerOrder(execution.MakerOrderId, execution.Quantity);
            LastPrice = execution.ExecutionPrice;
        }

        if (matchPlan.ShouldRestOnBook && incomingOrder.RemainingQuantity > 0m)
        {
            AddRestingOrder(
                incomingOrder.Id,
                incomingOrder.AccountId,
                incomingOrder.Side,
                incomingOrder.Price,
                incomingOrder.RemainingQuantity);
        }
    }

    public void RestoreOpenOrder(Order openOrder)
    {
        if (openOrder.Status is not (OrderStatus.Open or OrderStatus.PartiallyFilled))
        {
            return;
        }

        if (openOrder.Type is not (OrderType.Limit or OrderType.StopLimit) || openOrder.RemainingQuantity <= 0m)
        {
            return;
        }

        if (_orderIndex.ContainsKey(openOrder.Id))
        {
            return;
        }

        AddRestingOrder(
            openOrder.Id,
            openOrder.AccountId,
            openOrder.Side,
            openOrder.Price,
            openOrder.RemainingQuantity);
    }

    public bool RemoveOrder(Guid orderId)
    {
        if (!_orderIndex.TryGetValue(orderId, out (OrderSide Side, decimal Price) location))
        {
            return false;
        }

        SortedDictionary<decimal, LinkedList<OrderBookEntry>> book = GetOwnBook(location.Side);

        if (!book.TryGetValue(location.Price, out LinkedList<OrderBookEntry>? queue))
        {
            _orderIndex.Remove(orderId);

            return false;
        }

        LinkedListNode<OrderBookEntry>? current = queue.First;

        while (current is not null)
        {
            if (current.Value.OrderId == orderId)
            {
                queue.Remove(current);
                break;
            }

            current = current.Next;
        }

        if (queue.Count == 0)
        {
            book.Remove(location.Price);
        }

        _orderIndex.Remove(orderId);

        return true;
    }

    public IReadOnlyList<Guid> GetOrderIdsByAccount(Guid accountId)
    {
        List<Guid> matchedIds = [];

        foreach (LinkedList<OrderBookEntry> queue in _asks.Values)
        {
            foreach (OrderBookEntry entry in queue)
            {
                if (entry.AccountId == accountId)
                {
                    matchedIds.Add(entry.OrderId);
                }
            }
        }

        foreach (LinkedList<OrderBookEntry> queue in _bids.Values)
        {
            foreach (OrderBookEntry entry in queue)
            {
                if (entry.AccountId == accountId)
                {
                    matchedIds.Add(entry.OrderId);
                }
            }
        }

        return matchedIds;
    }

    public OrderBookSnapshot GetSnapshot(int depth = 15)
    {
        List<OrderBookPriceLevel> askLevels = BuildLevels(_asks, depth);
        List<OrderBookPriceLevel> bidLevels = BuildLevels(_bids, depth);

        return new OrderBookSnapshot(
            Symbol,
            askLevels,
            bidLevels,
            LastPrice,
            DateTimeOffset.UtcNow);
    }

    public OrderBookMemento CreateMemento()
    {
        List<OrderBookEntry> allEntries = [];

        foreach (LinkedList<OrderBookEntry> queue in _asks.Values)
        {
            allEntries.AddRange(queue);
        }

        foreach (LinkedList<OrderBookEntry> queue in _bids.Values)
        {
            allEntries.AddRange(queue);
        }

        return new OrderBookMemento(allEntries, LastPrice, _nextSequenceNumber);
    }

    public void RestoreMemento(OrderBookMemento memento)
    {
        _asks.Clear();
        _bids.Clear();
        _orderIndex.Clear();

        LastPrice = memento.LastPrice;
        _nextSequenceNumber = memento.NextSequenceNumber;

        IEnumerable<OrderBookEntry> orderedEntries = memento.Entries.OrderBy(entry => entry.SequenceNumber);

        foreach (OrderBookEntry entry in orderedEntries)
        {
            SortedDictionary<decimal, LinkedList<OrderBookEntry>> book = GetOwnBook(entry.Side);

            if (!book.TryGetValue(entry.Price, out LinkedList<OrderBookEntry>? queue))
            {
                queue = new LinkedList<OrderBookEntry>();
                book[entry.Price] = queue;
            }

            queue.AddLast(entry);
            _orderIndex[entry.OrderId] = (entry.Side, entry.Price);
        }
    }

    private void AddRestingOrder(
        Guid orderId,
        Guid accountId,
        OrderSide side,
        decimal price,
        decimal remainingQuantity)
    {
        SortedDictionary<decimal, LinkedList<OrderBookEntry>> book = GetOwnBook(side);

        if (!book.TryGetValue(price, out LinkedList<OrderBookEntry>? queue))
        {
            queue = new LinkedList<OrderBookEntry>();
            book[price] = queue;
        }

        _nextSequenceNumber += 1;
        OrderBookEntry entry = new(orderId, accountId, side, price, remainingQuantity, _nextSequenceNumber);

        queue.AddLast(entry);
        _orderIndex[orderId] = (side, price);
    }

    private void ConsumeMakerOrder(Guid makerOrderId, decimal fillQuantity)
    {
        if (!_orderIndex.TryGetValue(makerOrderId, out (OrderSide Side, decimal Price) location))
        {
            return;
        }

        SortedDictionary<decimal, LinkedList<OrderBookEntry>> book = GetOwnBook(location.Side);

        if (!book.TryGetValue(location.Price, out LinkedList<OrderBookEntry>? queue))
        {
            return;
        }

        LinkedListNode<OrderBookEntry>? node = queue.First;

        while (node is not null)
        {
            if (node.Value.OrderId == makerOrderId)
            {
                decimal nextRemaining = node.Value.RemainingQuantity - fillQuantity;

                if (nextRemaining <= 0m)
                {
                    queue.Remove(node);
                    _orderIndex.Remove(makerOrderId);
                }
                else
                {
                    node.Value = node.Value with { RemainingQuantity = nextRemaining };
                }

                break;
            }

            node = node.Next;
        }

        if (queue.Count == 0)
        {
            book.Remove(location.Price);
        }
    }

    private SortedDictionary<decimal, LinkedList<OrderBookEntry>> GetOwnBook(OrderSide side)
    {
        return side == OrderSide.Buy ? _bids : _asks;
    }

    private SortedDictionary<decimal, LinkedList<OrderBookEntry>> GetOppositeBook(OrderSide side)
    {
        return side == OrderSide.Buy ? _asks : _bids;
    }

    private static bool IsPriceCrossed(
        OrderSide incomingSide,
        OrderType incomingType,
        decimal limitPrice,
        decimal makerPrice)
    {
        if (incomingType == OrderType.Market)
        {
            return true;
        }

        if (incomingSide == OrderSide.Buy)
        {
            return limitPrice >= makerPrice;
        }

        return limitPrice <= makerPrice;
    }

    private static List<OrderBookPriceLevel> BuildLevels(
        SortedDictionary<decimal, LinkedList<OrderBookEntry>> book,
        int depth)
    {
        List<OrderBookPriceLevel> levels = [];
        decimal cumulativeQuantity = 0m;

        foreach (KeyValuePair<decimal, LinkedList<OrderBookEntry>> level in book)
        {
            if (levels.Count >= depth)
            {
                break;
            }

            decimal levelQuantity = 0m;

            foreach (OrderBookEntry entry in level.Value)
            {
                levelQuantity += entry.RemainingQuantity;
            }

            if (levelQuantity <= 0m)
            {
                continue;
            }

            cumulativeQuantity += levelQuantity;
            levels.Add(new OrderBookPriceLevel(level.Key, levelQuantity, cumulativeQuantity));
        }

        return levels;
    }
}
