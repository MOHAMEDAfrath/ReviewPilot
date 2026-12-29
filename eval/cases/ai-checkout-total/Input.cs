namespace Shop;

public class Checkout
{
    public decimal GetTotal(decimal subtotal, decimal discount)
    {
        var discounted = subtotal - discount;
        return discounted + 5;
    }
}
