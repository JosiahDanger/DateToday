using DateToday.Avalonia.Resources;
using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DateToday.DomainServices;

internal partial class DateTimeTextFormatter
{
	private static readonly CompositeFormat s_ordinalDaySuffixUnsupportedCultureExceptionFormat =
		CompositeFormat.Parse(
			Strings
			.DateTimeTextFormatter_Exception_UnsupportedOrdinalDaySuffixCulture_MessageTemplate);

	/// <summary>
	/// Returns a string representation of an input <see cref="DateTime" /> object, using the input
	/// format string and <see cref="CultureInfo" /> object, optionally inserting an ordinal day
	/// suffix (for supported cultures).
	/// </summary>
	/// <remarks>
	/// <see cref="OrdinalDaySuffixSupportedCulture" /> acts as a list of cultures for which ordinal
	/// day suffix insertion is supported.
	/// </remarks>
	/// <param name="dateTimeToFormat">
	/// The <see cref="DateTime" /> value to format into a string.
	/// </param>
	/// <param name="format">
	/// A standard or custom .NET date and time format string.
	/// </param>
	/// <param name="culture">
	/// The culture whose conventions are used to format the input <see cref="DateTime" /> object.
	/// </param>
	/// <param name="doInsertOrdinalDaySuffix">
	/// <see langword="true" /> to insert an ordinal day suffix after the first unescaped, unquoted,
	/// standalone <c>d</c> specifier in a custom format string; otherwise,
	/// <see langword="false" />. An ordinal day suffix is never inserted when
	/// <paramref name="format" /> is a single-character standard .NET date and time format string.
	/// </param>
	/// <returns>
	/// A formatted string representation of the input <see cref="DateTime" /> object.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	/// Thrown when <paramref name="format" /> is <see langword="null" />.
	/// </exception>
	/// <exception cref="ArgumentNullException">
	/// Thrown when <paramref name="culture" /> is <see langword="null" />.
	/// </exception>
	/// <exception cref="FormatException">
	/// Thrown when <paramref name="format" /> is not a valid date and time format string.
	/// </exception>
	/// <exception cref="InvalidOperationException">
	/// Thrown when the method attempts to generate an ordinal day suffix for an unsupported
	/// culture. <see cref="OrdinalDaySuffixSupportedCulture" /> acts as a list of cultures for
	/// which ordinal day suffix insertion is supported.
	/// </exception>

	public static string FormatWithOrdinalDaySuffixOrThrow(
		DateTime dateTimeToFormat,
		string format,
		CultureInfo culture,
		bool doInsertOrdinalDaySuffix)
	{
		ArgumentNullException.ThrowIfNull(format);
		ArgumentNullException.ThrowIfNull(culture);

		/* "A custom date and time format string consists of two or more characters. Date and time
		 * formatting methods interpret any single-character string as a standard date and time
		 * format string."
		 *
		 * Source:
		 * https://learn.microsoft.com/en-gb/dotnet/standard/base-types/custom-date-and-time-format-strings#notes
		 *
		 * Therefore, the application will attempt to insert an ordinal day suffix only when the
		 * input format string has a length of at least two characters. */

		if (doInsertOrdinalDaySuffix
			&& format.Length > 1
			&& FindFormatSpecifierPosition('d', format) is int dayPosition)
		{
			int insertIndex = ++dayPosition;
			string ordinalDaySuffix = GetOrdinalDaySuffix(culture, dateTimeToFormat.Day);

			format = $"{format[..insertIndex]}'{ordinalDaySuffix}'{format[insertIndex..]}";
		}

		return FormatOrThrow(dateTimeToFormat, format, culture);
	}

	private static string FormatOrThrow(
		DateTime dateTimeToFormat, string format, CultureInfo culture)
	{
		try
		{
			return dateTimeToFormat.ToString(format, culture);
		}
		catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
		{
			throw new FormatException(
				Strings.DateTimeTextFormatter_Exception_DateTimeFormat_Invalid, ex);
		}
	}

	[GeneratedRegex(@"'[^']*'|""[^""]*""|\\.|(.)\1*", RegexOptions.Singleline)]
	private static partial Regex CustomFormatTokeniserRegex();

	/// <summary>
	/// Finds the position of a target format specifier character in a DateTime format string.
	/// Instances of this character are ignored when they compose a run of repeated characters, are
	/// enclosed in quotes, or are preceded by a backslash.
	/// </summary>
	/// <param name="targetFormatSpecifier">
	/// The format specifier character to locate, such as <c>d</c>.
	/// </param>
	/// <param name="format">
	/// The custom DateTime format string within which to search.
	/// </param>
	/// <returns>
	/// The zero-based index corresponding to the first instance of a
	/// <paramref name="targetFormatSpecifier" /> character that does not compose a run of repeated
	/// characters, is not enclosed in quotes, and is not escaped with a backslash. If no such
	/// character exists, or if <paramref name="format" /> is empty, the method will return
	/// <see langword="null" />.
	/// </returns>

	private static int? FindFormatSpecifierPosition(char targetFormatSpecifier, string format)
	{
		foreach (Match match in CustomFormatTokeniserRegex().Matches(format))
		{
			if (match.Length == 1 && match.Value[0] == targetFormatSpecifier)
			{
				return match.Index;
			}
		}

		return null;
	}

	/// <summary>
	/// Gets the ordinal day suffix for a day of the month in the specified culture.
	/// </summary>
	/// <param name="culture">
	/// The culture whose ordinal day suffix rules are applied.
	/// </param>
	/// <param name="dayNumberInMonth">
	/// The day of the month, from 1 to 31.
	/// </param>
	/// <returns>
	/// The suffix to insert after the day number.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	/// Thrown when <paramref name="culture" /> is unsupported.
	/// </exception>

	private static string GetOrdinalDaySuffix(CultureInfo culture, int dayNumberInMonth)
	{
		static InvalidOperationException CreateUnsupportedCultureException(
			CultureInfo unsupportedCulture)
		{
			string unsupportedCultureExceptionMessage =
				string.Format(
					CultureInfo.InvariantCulture,
					s_ordinalDaySuffixUnsupportedCultureExceptionFormat,
					unsupportedCulture.DisplayName);

			return new InvalidOperationException(unsupportedCultureExceptionMessage);
		}

		if (OrdinalDaySuffixSupportedCultures.GetSupportedCulture(culture)
			is not OrdinalDaySuffixSupportedCulture locale)
		{
			throw CreateUnsupportedCultureException(culture);
		}

		return locale switch
		{
			OrdinalDaySuffixSupportedCulture.English =>
				GetEnglishOrdinalDaySuffix(dayNumberInMonth),

			OrdinalDaySuffixSupportedCulture.French =>
				GetFrenchOrdinalDaySuffix(dayNumberInMonth),

			OrdinalDaySuffixSupportedCulture.Greek =>
				GetGreekOrdinalDaySuffix(dayNumberInMonth),

			OrdinalDaySuffixSupportedCulture.Italian =>
				GetItalianOrdinalDaySuffix(dayNumberInMonth),

			OrdinalDaySuffixSupportedCulture.Portuguese =>
				GetPortugueseOrdinalDaySuffix(dayNumberInMonth),

			OrdinalDaySuffixSupportedCulture.Spanish =>
				GetSpanishOrdinalDaySuffix(dayNumberInMonth),

			_ => throw CreateUnsupportedCultureException(culture)
		};
	}

	private static string GetEnglishOrdinalDaySuffix(int dayNumberInMonth) =>
		dayNumberInMonth switch
		{
			1 or 21 or 31 => "st",
			2 or 22 => "nd",
			3 or 23 => "rd",
			_ => "th",
		};

	private static string GetFrenchOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth == 1 ? "er" : string.Empty;
	}

	private static string GetGreekOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth == 1 ? "η" : string.Empty;
	}

	private static string GetItalianOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth == 1 ? "º" : string.Empty;
	}

	private static string GetPortugueseOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth == 1 ? "º" : string.Empty;
	}

	private static string GetSpanishOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth == 1 ? ".º" : string.Empty;
	}
}
