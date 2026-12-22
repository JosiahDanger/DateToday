using System.Globalization;

namespace DateToday.DomainServices;

/// <summary>
/// The cultures for which automated ordinal day suffix insertion is supported.
/// </summary>
/// <remarks>
/// Note that, in some cultures, identical ordinal indicators follow the day numeral regardless of
/// its position in the month. For example, in German, the static '.' character is inserted after
/// any day numeral. If user wishes for dates to be displayed with these symbols, the user may
/// simply insert them manually into the custom date format.
///
/// Below is an inexhaustive list of cultures for which explicit ordinal indicator insertion support
/// is not necessary.
///
/// - Chinese
/// - Danish
/// - Finnish
/// - German
/// - Hungarian
/// - Japanese
/// - Korean
/// - Norwegian
/// </remarks>

internal enum OrdinalDaySuffixSupportedCulture
{
	English,
	French,
	Greek,
	Italian,
	Portuguese,
	Spanish
}

internal static class OrdinalDaySuffixSupportedCultures
{
	public static bool IsSupported(CultureInfo culture) => GetSupportedCulture(culture) is not null;

	public static OrdinalDaySuffixSupportedCulture? GetSupportedCulture(CultureInfo culture) =>
		culture.TwoLetterISOLanguageName switch
		{
			"en" => OrdinalDaySuffixSupportedCulture.English,
			"fr" => OrdinalDaySuffixSupportedCulture.French,
			"el" => OrdinalDaySuffixSupportedCulture.Greek,
			"it" => OrdinalDaySuffixSupportedCulture.Italian,
			"pt" => OrdinalDaySuffixSupportedCulture.Portuguese,
			"es" => OrdinalDaySuffixSupportedCulture.Spanish,
			_ => null
		};
}
