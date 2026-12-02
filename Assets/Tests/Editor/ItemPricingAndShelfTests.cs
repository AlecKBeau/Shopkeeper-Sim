using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ItemPricingAndShelfTests
{
    private ItemSO smallItem;
    private ItemSO largeItem;
    private Shelf shelf;
    private PlayerHands hands;
    private List<ShelfSlot> testSlots;

    private ItemSO CreateItem(string id, string name, int basePrice, int currentPrice, bool isLarge)
    {
        var item = ScriptableObject.CreateInstance<ItemSO>();
        item.itemID = id;
        item.itemName = name;
        item.basePrice = basePrice;
        item.currentPrice = currentPrice;
        item.isLarge = isLarge;
        return item;
    }

    [SetUp]
    public void SetUp()
    {
        smallItem = CreateItem("itm_apple", "Apple", basePrice: 5, currentPrice: 0, isLarge: false);
        largeItem = CreateItem("itm_melon", "Watermelon", basePrice: 12, currentPrice: 0, isLarge: true);

        var shelfGo = new GameObject("TestShelf");
        shelf = shelfGo.AddComponent<Shelf>();

        testSlots = new List<ShelfSlot>
        {
            new ShelfSlot { item = smallItem, stock = 3, maxStock = 5 },
            new ShelfSlot { item = largeItem, stock = 2, maxStock = 3 }
        };

        var handsGo = new GameObject("TestPlayerHands");
        hands = handsGo.AddComponent<PlayerHands>();
    }

    [TearDown]
    public void TearDown()
    {
        if (testSlots != null) testSlots.Clear();
        if (hands != null) Object.DestroyImmediate(hands.gameObject);
        if (shelf != null) Object.DestroyImmediate(shelf.gameObject);
        if (largeItem != null) Object.DestroyImmediate(largeItem);
        if (smallItem != null) Object.DestroyImmediate(smallItem);
    }

    [Test]
    public void GetPrice_UsesBasePriceWhenCurrentPriceIsZeroOrNegative_AndCurrentPriceWhenPositive()
    {
        smallItem.basePrice = 8;
        smallItem.currentPrice = 0;
        Assert.AreEqual(8, ShopManager.GetPrice(smallItem));

        smallItem.currentPrice = -3;
        Assert.AreEqual(8, ShopManager.GetPrice(smallItem));

        smallItem.currentPrice = 11;
        Assert.AreEqual(11, ShopManager.GetPrice(smallItem));
    }

    [Test]
    public void PlayerHands_LargeItemRequiresBothHands_AndSmallItemFitsOneHand()
    {
        Assert.IsTrue(hands.TryAddItem(smallItem));
        Assert.AreEqual(smallItem, hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
        Assert.AreEqual(0, hands.GetNewestHand());

        Assert.IsFalse(hands.TryAddItem(largeItem));
        Assert.IsTrue(hands.TryAddItem(smallItem));
        Assert.AreEqual(smallItem, hands.hands[1]);
        Assert.AreEqual(1, hands.GetNewestHand());

        Assert.IsFalse(hands.TryAddItem(smallItem));
    }

    [Test]
    public void PlayerHands_RemoveLargeItem_ClearsBothHands()
    {
        Assert.IsTrue(hands.TryAddItem(largeItem));
        Assert.AreEqual(largeItem, hands.hands[0]);
        Assert.AreEqual(largeItem, hands.hands[1]);

        ItemSO removed = hands.RemoveItem(0);

        Assert.AreEqual(largeItem, removed);
        Assert.IsNull(hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
        Assert.AreEqual(-1, hands.GetNewestHand());
    }

    [Test]
    public void ShelfSlotStock_AndHandsCapacity_MatchExpectedTakeRules()
    {
        ShelfSlot appleSlot = testSlots[0];
        appleSlot.stock = 2;

        Assert.IsTrue(appleSlot.stock > 0 && hands.TryAddItem(smallItem));
        appleSlot.stock--;
        Assert.AreEqual(1, appleSlot.stock);
        Assert.AreEqual(smallItem, hands.hands[0]);

        Assert.IsTrue(appleSlot.stock > 0 && hands.TryAddItem(smallItem));
        appleSlot.stock--;
        Assert.AreEqual(0, appleSlot.stock);
        Assert.AreEqual(smallItem, hands.hands[1]);

        Assert.IsFalse(hands.TryAddItem(smallItem));
    }

    [Test]
    public void ShelfSlotStock_FailsWhenOutOfStock()
    {
        ShelfSlot melonSlot = testSlots[1];
        melonSlot.stock = 0;

        bool canTake = melonSlot.stock > 0 && hands.TryAddItem(largeItem);

        Assert.IsFalse(canTake);
        Assert.AreEqual(0, melonSlot.stock);
        Assert.IsNull(hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
    }

    [Test]
    public void ShelfSlotStock_AndHandsItem_MatchExpectedReturnRules()
    {
        ShelfSlot appleSlot = testSlots[0];
        appleSlot.stock = 5;
        appleSlot.maxStock = 5;

        Assert.IsTrue(hands.TryAddItem(smallItem));

        Assert.IsFalse(appleSlot.stock < appleSlot.maxStock);
        Assert.AreEqual(5, appleSlot.stock);
        Assert.AreEqual(smallItem, hands.hands[0]);

        appleSlot.stock = 4;
        if (appleSlot.stock < appleSlot.maxStock && hands.hands[0] == appleSlot.item)
        {
            hands.RemoveItem(0);
            appleSlot.stock++;
        }

        Assert.AreEqual(5, appleSlot.stock);
        Assert.IsNull(hands.hands[0]);
    }
}
