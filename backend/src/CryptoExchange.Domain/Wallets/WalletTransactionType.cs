namespace CryptoExchange.Domain.Wallets;

public enum WalletTransactionType
{
    InitialGrant = 1,
    Deposit = 2,
    OrderFreeze = 3,
    OrderUnfreeze = 4,
    TradeDebit = 5,
    TradeCredit = 6,
    TradeFee = 7,
    GridBotFreeze = 8,
    GridBotUnfreeze = 9,
    GridBotProfit = 10
}
