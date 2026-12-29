using System.Collections.Generic;

namespace Shop;

public class OrderLookup
{
    private readonly IReadOnlyDictionary<int, decimal> _totals;

    public OrderLookup(IReadOnlyDictionary<int, decimal> totals)
    {
        _totals = totals;
    }

    public decimal GetTotal(int orderId)
    {
        if (!_totals.TryGetValue(orderId, out var total))
        {
            return 0;
        }

        return total;
    }
}
