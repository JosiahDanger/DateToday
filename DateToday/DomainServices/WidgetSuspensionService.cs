using DateToday.Models;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.Json.Serialization.Metadata;

namespace DateToday.DomainServices;

/// <summary>
/// An application-specific abstraction layer. It receives suspension configuration, and delegates
/// to <see cref="GenericSuspensionService" /> the saving and loading of application state. Its
/// methods handle mapping between <see cref="WidgetModel" /> and <see cref="WidgetModelDto" />.
/// </summary>
/// <remarks>
/// Should the <see cref="GenericSuspensionService" /> report an error during execution of
/// <see cref="GenericSuspensionService.TryLoadState" />, the resulting <see cref="IOException" />
/// will be recorded in <see cref="WidgetSuspensionService.LoadStateException" />.
/// </remarks>

internal sealed class WidgetSuspensionService(
	string persistedStateDirectoryPath,
	string persistedStateFilename,
	CompositeFormat failedToSaveStateExceptionFormat,
	CompositeFormat failedToReadStateExceptionFormat)
{
	private static readonly JsonTypeInfo<WidgetModelDto> s_widgetModelDtoTypeInfo =
		WidgetModelDtoSerialiserContext.Default.WidgetModelDto;

	private IOException? _loadStateException;
	public IOException? LoadStateException => _loadStateException;

	public bool TrySaveState(
		WidgetModel widgetModel, [NotNullWhen(false)] out IOException? exception)
	{
		WidgetModelDto widgetModelDto = WidgetModelDto.FromModel(widgetModel);

		return
			GenericSuspensionService
			.TrySaveState(
				widgetModelDto,
				out exception,
				s_widgetModelDtoTypeInfo,
				persistedStateDirectoryPath,
				persistedStateFilename,
				failedToSaveStateExceptionFormat);
	}

	public bool TryLoadState([NotNullWhen(true)] out WidgetModel? widgetModel)
	{
		bool isStateReadSuccessfully =
			GenericSuspensionService
			.TryLoadState(
				out WidgetModelDto? widgetModelDto,
				out _loadStateException,
				s_widgetModelDtoTypeInfo,
				persistedStateDirectoryPath,
				persistedStateFilename,
				failedToReadStateExceptionFormat);

		widgetModel = null;

		if (isStateReadSuccessfully && widgetModelDto is not null)
		{
			widgetModel = widgetModelDto.ToModel();
			return true;
		}

		return false;
	}
}
