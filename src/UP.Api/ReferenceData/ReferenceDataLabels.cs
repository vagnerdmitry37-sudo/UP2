using System.Globalization;
using System.Resources;

using UP.Domain.Settings;

namespace UP.Api.ReferenceData;

internal static class ReferenceDataLabels
{
    private static readonly ResourceManager Resources = new(typeof(ReferenceDataLabels));

    public static string Label<TEnum>(this TEnum value, InterfaceLanguage language = InterfaceLanguage.English)
        where TEnum : struct, Enum =>
        Resources.GetString($"{typeof(TEnum).Name}_{value}", Culture(language))
            ?? throw new ArgumentOutOfRangeException(nameof(value), value, null);

    private static CultureInfo Culture(InterfaceLanguage language) => language switch
    {
        InterfaceLanguage.English => CultureInfo.InvariantCulture,
        InterfaceLanguage.Russian => CultureInfo.GetCultureInfo("ru"),
        InterfaceLanguage.Czech => CultureInfo.GetCultureInfo("cs"),
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
    };
}
