
using escape.Interfaces;

namespace escape.Economy;

public class RupeeWallet : IGameResettable
{
    public int Balance { get; private set; }

    public void Add(int amount = 1)
    {
        if (amount > 0)
            Balance += amount;
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || Balance < amount)
            return false;

        Balance -= amount;
        return true;
    }

    public void Reset()
    {
        Balance = 0;
    }
}
