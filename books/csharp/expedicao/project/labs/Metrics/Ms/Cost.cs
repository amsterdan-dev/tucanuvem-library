using Shipping;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class Cost
{
    [TestMethod]
    [DataRow(500, 1200)]
    public void Tarifa(int grams, int cents) =>
        Assert.AreEqual(cents, Postage.Cents(grams));
}
