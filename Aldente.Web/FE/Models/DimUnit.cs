namespace Aldente.Web.Models;

/// Eenheid voor de afmeting van een regel (standaard cm).
public enum DimUnit
{
    Mm,
    Cm,
    M,
}

public static class DimUnitExtensions
{
    public static string ToDisplay(this DimUnit unit) => unit switch
    {
        DimUnit.Mm => "mm",
        DimUnit.Cm => "cm",
        DimUnit.M => "m",
        _ => "cm",
    };
}
