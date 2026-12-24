using Avalonia.Controls;
using DateToday.Avalonia.PresentationServices;
using DateToday.Avalonia.Resources;
using DateToday.Avalonia.ViewModels;
using DateToday.Avalonia.Views;
using DateToday.DomainServices;
using DateToday.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Text;

namespace DateToday.DependencyInjection;

internal static class ServiceCollectionExtensions
{
	private static readonly string s_persistedStateDirectoryPath =
		Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
			Strings.Suspension_DirectoryName_DateToday);

	private static readonly string s_persistedStateFilename =
		Strings.Suspension_Filename_WidgetState;

	private static readonly CompositeFormat s_failedToSaveStateExceptionFormat =
		CompositeFormat.Parse(Strings.Suspension_Exception_FailedToPersistState_MessageTemplate);

	private static readonly CompositeFormat s_failedToReadStateExceptionFormat =
		CompositeFormat.Parse(
			Strings.Suspension_Exception_FailedToDeserialiseState_MessageTemplate);

	public static IServiceCollection AddDomainServices(this IServiceCollection collection)
	{
		collection.AddSingleton(
			_ => new WidgetSuspensionService(
				s_persistedStateDirectoryPath,
				s_persistedStateFilename,
				s_failedToSaveStateExceptionFormat,
				s_failedToReadStateExceptionFormat));

		collection.AddSingleton(serviceProvider =>
		{
			WidgetSuspensionService widgetSuspensionService =
				serviceProvider.GetRequiredService<WidgetSuspensionService>();

			if (widgetSuspensionService.TryLoadState(out WidgetModel? widgetModel))
			{
				return widgetModel;
			}

			return WidgetModel.CreateDefault();
		});

		collection.AddSingleton<IWidgetModelSnapshot>(
			serviceProvider => serviceProvider.GetRequiredService<WidgetModel>());

		collection.AddSingleton<WidgetModelMutationService>();

		return collection;
	}

	public static IServiceCollection AddPresentationServices(
		this IServiceCollection collection, IResourceHost application)
	{
		collection.AddSingleton<WidgetViewModel>();

		collection.AddSingleton<IPositionController>(
			serviceProvider => serviceProvider.GetRequiredService<WidgetViewModel>());

		collection.AddSingleton<WidgetView>();

		collection.AddSingleton<IScreenInformationProvider>(
			serviceProvider => serviceProvider.GetRequiredService<WidgetView>());

		collection.AddSingleton<Lazy<IScreenInformationProvider>>(
			serviceProvider => new Lazy<IScreenInformationProvider>(
				() => serviceProvider.GetRequiredService<WidgetView>()));

		collection.AddSingleton<WidgetDialogService>();

		collection.AddSingleton(new GeometryProvider(application));

		collection.AddSingleton<UnhandledExceptionNotifier>(
			serviceProvider =>
				ActivatorUtilities.CreateInstance<UnhandledExceptionNotifier>(
					serviceProvider
				).Initialise());

		return collection;
	}
}
