using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Darp.MvvmValidator;
using DateToday.Avalonia.Messaging;
using DateToday.Avalonia.Resources;
using DateToday.DomainServices;
using DateToday.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;

namespace DateToday.Avalonia.ViewModels;

/// <summary>
/// Exposes the <see cref="WidgetModel.Content" /> domain, such that it may be mutated via the
/// <see cref="Views.ContentConfigView" />.
/// </summary>
/// <remarks>
/// <para>
/// In order to facilitate trimming and NativeAOT compilation, data validation is handled by the
/// Darp.MvvmValidator package. Note that the current validity of the ContentConfigViewModel is
/// assessed during execution of <see cref="ValidatingObservableObject.OnPropertyChanged" />; it is
/// not possible to determine the validity of any given field until this process occurs.
/// </para>
/// <para>
/// Validation of the <see cref="DateTimeFormat" /> field via <see cref="ValidateDateTimeFormat" />
/// might seem unintuitive at first. Consider that, in order to test whether an input format string
/// is valid, it is necessary to format a <see cref="DateTime" /> object using it. In other words,
/// when the input format string is valid, the process of validating it always produces a formatted
/// string representation of the input DateTime object. I have decided that the app should actually
/// use this formatted string. The alternative would be to throw it away, and instruct the
/// <see cref="WidgetViewModel" /> to generate a new one when the WidgetModel's
/// <see cref="ContentConfig.DateTimeFormat" /> is updated. Instead, the new
/// <see cref="ContentConfig.DateTimeText" /> value is sent to the WidgetModel via the
/// <see cref="WeakReferenceMessenger" />. This occurs in
/// <see cref="OnPropertyChanged(PropertyChangedEventArgs)" />.
/// </para>
/// </remarks>

internal sealed partial class ContentConfigViewModel : ValidatingObservableObject
{
	private static readonly ReadOnlyObservableCollection<CultureInfo> s_availableLocales =
		new([with(CultureInfo.GetCultures(CultureTypes.SpecificCultures)
							 .OrderBy(culture => culture.DisplayName))]);

	private readonly IWidgetModelSnapshot _widgetModelSnapshot;
	private readonly WidgetModelMutationService _widgetModelMutationService;
	private readonly bool _isPropertyInitialisationComplete;

	private string _cachedDateTimeText = string.Empty;

	public ContentConfigViewModel(
		IWidgetModelSnapshot widgetModelSnapshot,
		WidgetModelMutationService widgetModelMutationService)
	{
		_widgetModelSnapshot = widgetModelSnapshot;
		_widgetModelMutationService = widgetModelMutationService;

		DateTimeFormat = _widgetModelSnapshot.Content.DateTimeFormat;
		DateTimeCulture = _widgetModelSnapshot.Content.DateTimeCulture;
		IsOrdinalDaySuffixEnabled = _widgetModelSnapshot.Content.IsOrdinalDaySuffixEnabled;
		RefreshIntervalSeconds = _widgetModelSnapshot.Content.RefreshIntervalSeconds;

		IsOrdinalDaySuffixSupported =
			DateTimeFormat.Length > 1 &&
			OrdinalDaySuffixSupportedCultures.IsSupported(DateTimeCulture);

		_isPropertyInitialisationComplete = true;
	}

	[ObservableProperty]
	[Required(
		ErrorMessageResourceType =
			typeof(Strings),
		ErrorMessageResourceName =
			nameof(Strings.ContentConfigViewModel_Validation_DateTimeFormat_Empty))]
	[CustomValidation(typeof(ContentConfigViewModel), nameof(ValidateDateTimeFormat))]
	public partial string DateTimeFormat { get; set; }

	[ObservableProperty]
	[Required(
		ErrorMessageResourceType =
			typeof(Strings),
		ErrorMessageResourceName =
			nameof(Strings.ContentConfigViewModel_Validation_DateTimeCulture_Invalid))]
	public partial CultureInfo DateTimeCulture { get; set; }

	[ObservableProperty]
	public partial bool IsOrdinalDaySuffixEnabled { get; set; }

	[ObservableProperty]
	// The Required attribute has no effect on this field.
	public partial uint RefreshIntervalSeconds { get; set; }

	[ObservableProperty]
	/* The ContentConfigView is expected to bind to this field the visibility of its
	 * IsOrdinalDaySuffixEnabled control switch. */
	public partial bool IsOrdinalDaySuffixSupported { get; private set; }

	public static ReadOnlyObservableCollection<CultureInfo> AvailableLocales => s_availableLocales;

	public static ValidationResult? ValidateDateTimeFormat(
		string dateTimeFormat, ValidationContext context)
	{
		if (context.ObjectInstance is not ContentConfigViewModel contentConfigViewModel)
		{
			throw new InvalidOperationException(
				Strings.ContentConfigViewModel_Exception_UnsupportedValidationContext);
		}

		/* It has been observed that a value of null will be assigned to the DateTimeCulture field
		 * when the user deletes its contents. Therefore, it is necessary here to read directly from
		 * the WidgetModel. */

		CultureInfo lastValidCulture =
			contentConfigViewModel._widgetModelSnapshot.Content.DateTimeCulture;

		if (contentConfigViewModel._isPropertyInitialisationComplete)
		{
			try
			{
				contentConfigViewModel._cachedDateTimeText =
					DateTimeTextFormatter.FormatWithOrdinalDaySuffixOrThrow(
						DateTime.Now,
						dateTimeFormat,
						lastValidCulture,
						contentConfigViewModel.IsOrdinalDaySuffixEnabled);

				if (string.IsNullOrWhiteSpace(contentConfigViewModel._cachedDateTimeText))
				{
					return new ValidationResult(
						Strings.
						ContentConfigViewModel_Validation_DateTimeFormat_InputGeneratedEmptyString,
						[nameof(DateTimeFormat)]);
				}
			}
			catch (FormatException ex)
			{
				return new ValidationResult(ex.Message, [nameof(DateTimeFormat)]);
			}
		}

		return ValidationResult.Success;
	}

	protected override void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		/* Darp.MvvmValidator executes ViewModel validation logic within base.OnPropertyChanged(…).
		 * It is not possible to determine the validity of any given field until this process
		 * occurs. */

		base.OnPropertyChanged(e);

		if (!_isPropertyInitialisationComplete)
		{
			return;
		}

		bool isDateTimeFormatValid = false;
		bool isDateTimeCultureValid = false;

		if (e.PropertyName == nameof(DateTimeFormat) || e.PropertyName == nameof(DateTimeCulture))
		{
			isDateTimeFormatValid = !GetErrors(nameof(DateTimeFormat)).Any();
			isDateTimeCultureValid = !GetErrors(nameof(DateTimeCulture)).Any();

			/* "A custom date and time format string consists of two or more characters. Date and
			 * time formatting methods interpret any single-character string as a standard date and
			 * time format string."
			 *
			 * Source:
			 * https://learn.microsoft.com/en-gb/dotnet/standard/base-types/custom-date-and-time-format-strings#notes
			 *
			 * Therefore, the application will attempt to insert an ordinal day suffix only when the
			 * input format string has a length of at least two characters. */

			IsOrdinalDaySuffixSupported =
				isDateTimeFormatValid &&
				isDateTimeCultureValid &&
				DateTimeFormat.Length > 1 &&
				OrdinalDaySuffixSupportedCultures.IsSupported(DateTimeCulture);
		}

		switch (e.PropertyName)
		{
			case nameof(DateTimeFormat):

				if (!isDateTimeFormatValid)
				{
					break;
				}

				_widgetModelMutationService.MutateContentConfig(
					content =>
						content with
						{
							DateTimeFormat = this.DateTimeFormat
						});

				WeakReferenceMessenger.Default.Send(
					new DateTimeTextChangedMessage(_cachedDateTimeText));

				break;

			case nameof(DateTimeCulture):

				if (!isDateTimeCultureValid)
				{
					break;
				}

				_widgetModelMutationService.MutateContentConfig(
				content =>
					content with
					{
						DateTimeCulture = this.DateTimeCulture
					});

				break;
		}
	}

	partial void OnIsOrdinalDaySuffixSupportedChanged(bool value)
	{
		if (!_isPropertyInitialisationComplete)
		{
			return;
		}

		if (!IsOrdinalDaySuffixSupported && IsOrdinalDaySuffixEnabled)
		{
			IsOrdinalDaySuffixEnabled = false;
		}
	}

	partial void OnIsOrdinalDaySuffixEnabledChanged(bool value)
	{
		if (!_isPropertyInitialisationComplete)
		{
			return;
		}

		_widgetModelMutationService.MutateContentConfig(
			content =>
				content with
				{
					IsOrdinalDaySuffixEnabled = this.IsOrdinalDaySuffixEnabled
				});
	}

	partial void OnRefreshIntervalSecondsChanged(uint value)
	{
		if (!_isPropertyInitialisationComplete)
		{
			return;
		}

		_widgetModelMutationService.MutateContentConfig(
			content =>
				content with
				{
					RefreshIntervalSeconds = this.RefreshIntervalSeconds
				});
	}
}
