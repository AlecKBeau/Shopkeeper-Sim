using NUnit.Framework;
using UnityEngine;

public class GameFlowTests
{
    private ShopHUD hud;
    private ShopManager shop;

    [SetUp]
    public void SetUp()
    {
        GameSession.Reset();
        Time.timeScale = 1f;

        var hudGo = new GameObject("TestShopHUD");
        hud = hudGo.AddComponent<ShopHUD>();
        hud.currentSatisfaction = 100f;

        var shopGo = new GameObject("TestShopManager");
        shop = shopGo.AddComponent<ShopManager>();
        shop.HUD = hud;
        shop.Reputation = hud.currentSatisfaction;
        shop.TotalEarned = 0;
        shop.Money = hud.GetMoney();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        GameSession.Reset();

        if (shop != null) Object.DestroyImmediate(shop.gameObject);
        if (hud != null) Object.DestroyImmediate(hud.gameObject);
    }

    [Test]
    public void AddMoney_NotifiesListener_AndUpdatesRoundTotalEarned()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: shop.Reputation, totalEarned: shop.TotalEarned);

        int statsChangedCount = 0;
        shop.OnStatsChanged += () =>
        {
            statsChangedCount++;
            round.UpdateStats(shop.Reputation, shop.TotalEarned);
        };

        shop.AddMoney(50);

        Assert.AreEqual(1, statsChangedCount);
        Assert.AreEqual(50, shop.TotalEarned);
        Assert.AreEqual(50, shop.Money);
        Assert.AreEqual(50, round.TotalEarned);
        Assert.AreEqual(RoundState.Playing, round.State);
    }

    [Test]
    public void EasyMode_ReachingExact50DoesNotWin_Earning51Wins()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: shop.Reputation, totalEarned: shop.TotalEarned);

        shop.OnStatsChanged += () => round.UpdateStats(shop.Reputation, shop.TotalEarned);

        shop.AddMoney(50);
        Assert.AreEqual(50, round.TotalEarned);
        Assert.AreEqual(RoundState.Playing, round.State);

        shop.AddMoney(1);
        Assert.AreEqual(51, round.TotalEarned);
        Assert.AreEqual(RoundState.Won, round.State);
        Assert.IsTrue(round.IsOver);
    }

    [Test]
    public void EasyMode_TimeExpiresAt50Earned_LosesWith50Recorded()
    {
        RoundRules easyRules = Difficulty.Easy.CreateRules();
        var round = new Round(easyRules, reputation: shop.Reputation, totalEarned: shop.TotalEarned);

        shop.OnStatsChanged += () => round.UpdateStats(shop.Reputation, shop.TotalEarned);

        shop.AddMoney(50);
        round.Tick(easyRules.RoundSeconds);

        Assert.AreEqual(RoundState.Lost, round.State);
        Assert.IsTrue(round.IsOver);
        Assert.AreEqual(50, round.TotalEarned);
    }

    [Test]
    public void SpendingMoney_ReducesAvailableMoney_WithoutReducingTotalEarned()
    {
        shop.AddMoney(50);
        bool spent = shop.TrySpendMoney(20);

        Assert.IsTrue(spent);
        Assert.AreEqual(30, shop.Money);
        Assert.AreEqual(50, shop.TotalEarned);
    }

    [Test]
    public void ReputationDropBelowThreshold_LosesRoundEvenWithEarnings()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: shop.Reputation, totalEarned: shop.TotalEarned);

        shop.OnStatsChanged += () =>
        {
            if (!round.IsOver)
            {
                round.UpdateStats(shop.Reputation, shop.TotalEarned);
            }
        };

        shop.AddMoney(25);
        shop.RecordCustomerExit(-85);

        Assert.AreEqual(15f, shop.Reputation, 0.001f);
        Assert.AreEqual(RoundState.Lost, round.State);
        Assert.AreEqual(25, shop.TotalEarned);
    }

    [Test]
    public void GameSession_ConsumeSkipMenu_ResetsAfterSingleRead()
    {
        GameSession.SelectedDifficulty = Difficulty.Hard;
        GameSession.SkipMenuOnNextLoad = true;

        Assert.IsTrue(GameSession.ConsumeSkipMenu());
        Assert.IsFalse(GameSession.ConsumeSkipMenu());
        Assert.AreEqual(Difficulty.Hard, GameSession.SelectedDifficulty);
    }
}
