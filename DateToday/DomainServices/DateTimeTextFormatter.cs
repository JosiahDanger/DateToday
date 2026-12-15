using DateToday.Avalonia.Resources;
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DateToday.DomainServices;

internal partial class DateTimeTextFormatter
{
	public static string FormatWithOrdinalDaySuffixOrThrow(
		string format, CultureInfo culture, bool doInsertOrdinalDaySuffix)
	{
		DateTime currentDateTime = DateTime.Now;

		if (!doInsertOrdinalDaySuffix
			|| FindFormatSpecifierPosition('d', format) is not int dayPosition)
		{
			return FormatOrThrow(currentDateTime, format, culture);
		}

		int splitIndex = ++dayPosition;

		string firstSubstring = format[..splitIndex];
		string secondSubstring = format[splitIndex..];

		string firstFormat =
			firstSubstring.Length == 1
			? "%" + firstSubstring
			: firstSubstring;

		string secondFormat =
			secondSubstring.Length == 1
			? @"\" + secondSubstring
			: secondSubstring;

		string firstText = FormatOrThrow(currentDateTime, firstFormat, culture);

		string secondText =
			secondSubstring.Length == 0
			? string.Empty
			: FormatOrThrow(currentDateTime, secondFormat, culture);

		return $"{firstText}{GetOrdinalDaySuffix(currentDateTime.Day)}{secondText}";
	}

	private static string FormatOrThrow(DateTime dateTime, string format, CultureInfo culture)
	{
		try
		{
			return dateTime.ToString(format, culture);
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
	/// <exception cref="ArgumentNullException">
	/// Thrown if <paramref name="format" /> is <see langword="null" />.
	/// </exception>

	private static int? FindFormatSpecifierPosition(char targetFormatSpecifier, string format)
	{
		ArgumentNullException.ThrowIfNull(format);

		foreach (Match match in CustomFormatTokeniserRegex().Matches(format))
		{
			if (match.Length == 1 && match.Value[0] == targetFormatSpecifier)
			{
				return match.Index;
			}
		}

		return null;
	}

	private static string GetOrdinalDaySuffix(int dayNumberInMonth)
	{
		return dayNumberInMonth switch
		{
			1 or 21 or 31 => "st",
			2 or 22 => "nd",
			3 or 23 => "rd",
			_ => "th",
		};
	}
}
