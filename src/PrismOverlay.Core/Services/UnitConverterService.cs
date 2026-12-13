namespace PrismOverlay.Core.Services;

public static class UnitConverterService
{
    public static IReadOnlyList<string> Categories { get; } =
    [
        "Length", "Weight", "Temperature", "Digital Storage", "Speed", "Time", "Volume", "Area"
    ];

    public static IReadOnlyList<string> GetUnits(string category) => category switch
    {
        "Length" => ["m", "km", "cm", "mm", "mi", "yd", "ft", "in"],
        "Weight" => ["kg", "g", "mg", "lb", "oz"],
        "Temperature" => ["C", "F", "K"],
        "Digital Storage" => ["B", "KB", "MB", "GB", "TB"],
        "Speed" => ["m/s", "km/h", "mph", "knots"],
        "Time" => ["s", "min", "hr", "day"],
        "Volume" => ["L", "mL", "gal", "fl oz"],
        "Area" => ["m²", "km²", "ft²", "acre"],
        _ => ["m"]
    };

    public static double Convert(string category, double value, string from, string to)
    {
        if (from == to) return value;
        if (category == "Temperature")
        {
            double celsius = from switch
            {
                "F" => (value - 32.0) * 5.0 / 9.0,
                "K" => value - 273.15,
                _ => value
            };
            return to switch
            {
                "F" => (celsius * 9.0 / 5.0) + 32.0,
                "K" => celsius + 273.15,
                _ => celsius
            };
        }

        double toBase = ToBaseFactor(category, from);
        double fromBase = ToBaseFactor(category, to);
        return value * toBase / fromBase;
    }

    private static double ToBaseFactor(string category, string unit) => (category, unit) switch
    {
        ("Length", "m") => 1.0,
        ("Length", "km") => 1000.0,
        ("Length", "cm") => 0.01,
        ("Length", "mm") => 0.001,
        ("Length", "mi") => 1609.344,
        ("Length", "yd") => 0.9144,
        ("Length", "ft") => 0.3048,
        ("Length", "in") => 0.0254,

        ("Weight", "kg") => 1.0,
        ("Weight", "g") => 0.001,
        ("Weight", "mg") => 0.000001,
        ("Weight", "lb") => 0.45359237,
        ("Weight", "oz") => 0.028349523125,

        ("Digital Storage", "B") => 1.0,
        ("Digital Storage", "KB") => 1024.0,
        ("Digital Storage", "MB") => 1024.0 * 1024.0,
        ("Digital Storage", "GB") => 1024.0 * 1024.0 * 1024.0,
        ("Digital Storage", "TB") => 1024.0 * 1024.0 * 1024.0 * 1024.0,

        ("Speed", "m/s") => 1.0,
        ("Speed", "km/h") => 1.0 / 3.6,
        ("Speed", "mph") => 0.44704,
        ("Speed", "knots") => 0.514444,

        ("Time", "s") => 1.0,
        ("Time", "min") => 60.0,
        ("Time", "hr") => 3600.0,
        ("Time", "day") => 86400.0,

        ("Volume", "L") => 1.0,
        ("Volume", "mL") => 0.001,
        ("Volume", "gal") => 3.785411784,
        ("Volume", "fl oz") => 0.0295735295625,

        ("Area", "m²") => 1.0,
        ("Area", "km²") => 1_000_000.0,
        ("Area", "ft²") => 0.09290304,
        ("Area", "acre") => 4046.8564224,

        _ => 1.0
    };
}
