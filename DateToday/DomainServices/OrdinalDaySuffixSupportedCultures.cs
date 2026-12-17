using System.Globalization;

namespace DateToday.DomainServices;

internal enum OrdinalDaySuffixSupportedCulture
{
	English,
	French,
	German
}

internal static class OrdinalDaySuffixSupportedCultures
{
	public static bool IsSupported(CultureInfo? culture) =>
		culture is not null
		&& GetSupportedCulture(culture) is not null;

	public static OrdinalDaySuffixSupportedCulture? GetSupportedCulture(CultureInfo culture) =>
		culture.TwoLetterISOLanguageName switch
		{
			"en" => OrdinalDaySuffixSupportedCulture.English,
			"fr" => OrdinalDaySuffixSupportedCulture.French,
			"de" => OrdinalDaySuffixSupportedCulture.German,
			_ => null
		};
}
