using NUnit.Framework;
using Shipping;

public class Tariff
{
    [TestCase(500, 1200)]
    [TestCase(501, 1440)]
    public void Tarifa(int grams, int cents) =>
        Assert.That(Postage.Cents(grams), Is.EqualTo(cents));
}
