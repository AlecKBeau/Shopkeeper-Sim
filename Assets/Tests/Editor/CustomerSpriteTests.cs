using NUnit.Framework;

// Which customer sprites can play which characters, so boy names get boy sprites and girl names get girl sprites.
// Run from Window > General > Test Runner > EditMode.
public class CustomerSpriteTests
{
    [Test]
    public void MaleSprite_PlaysMaleCharacter() => Assert.IsTrue(Customer.SpriteFits(Customer.Gender.Male, "male"));

    [Test]
    public void MaleSprite_DoesNotPlayFemaleCharacter() => Assert.IsFalse(Customer.SpriteFits(Customer.Gender.Male, "female"));

    [Test]
    public void FemaleSprite_PlaysFemaleCharacter() => Assert.IsTrue(Customer.SpriteFits(Customer.Gender.Female, "female"));

    [Test]
    public void FemaleSprite_DoesNotPlayMaleCharacter() => Assert.IsFalse(Customer.SpriteFits(Customer.Gender.Female, "male"));

    [TestCase("male")]
    [TestCase("female")]
    [TestCase("any")]
    public void AnySprite_PlaysEveryone(string gender) => Assert.IsTrue(Customer.SpriteFits(Customer.Gender.Any, gender));

    // A character with gender "any" can use any sprite
    [TestCase(Customer.Gender.Male)]
    [TestCase(Customer.Gender.Female)]
    public void AnyCharacter_FitsEverySprite(Customer.Gender sprite) => Assert.IsTrue(Customer.SpriteFits(sprite, "any"));

    // An older server that doesn't send a gender shouldn't stop customers spawning
    [TestCase(null)]
    [TestCase("")]
    public void MissingGender_FitsEverySprite(string gender) => Assert.IsTrue(Customer.SpriteFits(Customer.Gender.Male, gender));

    [Test]
    public void CaseDoesNotMatter() => Assert.IsTrue(Customer.SpriteFits(Customer.Gender.Female, "FEMALE"));
}
