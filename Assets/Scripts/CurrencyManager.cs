using UnityEngine;
using System;

public class CurrencyManager : MonoBehaviour
{
    [SerializeField] private int balance = 0;

    public int Balance => balance;
    public event Action<int> OnBalanceChanged;

    public void AddMoney(int amount)
    {
        if (amount <= 0)
            return;

        balance += amount;
        NotifyBalanceChanged();
    }

    public bool SpendMoney(int amount)
    {
        if (amount <= 0 || !CanAfford(amount))
            return false;

        balance -= amount;
        NotifyBalanceChanged();
        return true;
    }

    public bool CanAfford(int amount)
    {
        return amount > 0 && amount <= balance;
    }

    private void NotifyBalanceChanged()
    {
        Debug.Log($"[Currency] Current balance: {balance}");
        OnBalanceChanged?.Invoke(balance);
    }

    [ContextMenu("Test/Add 100 Coins")]
    private void TestAddMoney()
    {
        AddMoney(100);
    }

    [ContextMenu("Test/Spend 50 Coins")]
    private void TestSpendMoney()
    {
        if (!SpendMoney(50))
            Debug.Log("[Currency] Insufficient funds.");
    }
}
