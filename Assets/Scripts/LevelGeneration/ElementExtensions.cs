#nullable enable

/// <summary>Rock-paper-scissors helpers: Fire → Ice → Lightning → Fire.</summary>
public static class ElementExtensions
{
  public static Element GetCounterTo(this Element dominant)
  {
    return dominant switch
    {
      Element.Fire => Element.Lightning,
      Element.Ice => Element.Fire,
      Element.Lightning => Element.Ice,
      _ => Element.Physical
    };
  }

  public static Element? TryParseUpgradePrefix(string upgradeName)
  {
    if (upgradeName.StartsWith("Fire_")) return Element.Fire;
    if (upgradeName.StartsWith("Ice_")) return Element.Ice;
    if (upgradeName.StartsWith("Lightning_")) return Element.Lightning;
    return null;
  }
}
