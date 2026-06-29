#nullable enable

using NUnit.Framework;

[TestFixture]
public class ElementalInteractionsTest
{
    [Test]
    public void Fire_Beats_Ice()
    {
        float mult = ElementalInteractions.interactionMatrix[Element.Fire][Element.Ice];
        Assert.AreEqual(2f, mult, 0.001f);
    }

    [Test]
    public void Ice_Beats_Lightning()
    {
        float mult = ElementalInteractions.interactionMatrix[Element.Ice][Element.Lightning];
        Assert.AreEqual(2f, mult, 0.001f);
    }

    [Test]
    public void Lightning_Beats_Fire()
    {
        float mult = ElementalInteractions.interactionMatrix[Element.Lightning][Element.Fire];
        Assert.AreEqual(2f, mult, 0.001f);
    }

    [Test]
    public void SameElement_Resists()
    {
        Assert.AreEqual(0.5f, ElementalInteractions.interactionMatrix[Element.Fire][Element.Fire], 0.001f);
        Assert.AreEqual(0.5f, ElementalInteractions.interactionMatrix[Element.Ice][Element.Ice], 0.001f);
        Assert.AreEqual(0.5f, ElementalInteractions.interactionMatrix[Element.Lightning][Element.Lightning], 0.001f);
    }

    [Test]
    public void Physical_Neutral_To_Elements()
    {
        Assert.AreEqual(1f, ElementalInteractions.interactionMatrix[Element.Physical][Element.Fire], 0.001f);
        Assert.AreEqual(1.5f, ElementalInteractions.interactionMatrix[Element.Fire][Element.Physical], 0.001f);
    }
}
