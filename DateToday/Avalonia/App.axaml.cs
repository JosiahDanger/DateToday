using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using DateToday.Avalonia.PresentationServices;
using DateToday.Avalonia.Resources;
using DateToday.Avalonia.ViewModels;
using DateToday.Avalonia.Views;
using DateToday.DependencyInjection;
using DateToday.DomainServices;
using DateToday.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Threading.Tasks;

namespace DateToday.Avalonia;

internal sealed partial class App : Application, IDisposable
{
	/// <summary>
	/// The dependency injection container. Instantiated exactly once in
	/// <see cref="OnFrameworkInitializationCompleted" />. It remains active throughout the entire
	/// application lifetime.
	/// </summary>

	private ServiceProvider? _services;
	private bool _isAppShutdownAfoot;

	public override void Initialize()
	{
		AvaloniaXamlLoader.Load(this);
	}

	/// <summary>
	/// Executed immediately after the Avalonia framework is initialised. It is responsible for
	/// instantiating the application dependency injection container, deserialising the persisted
	/// application state should it exist, and subscribing to lifetime event handlers of the primary
	/// application window (<see cref="WidgetView" />).
	/// </summary>
	/// <remarks>
	/// In the event that a persisted application state exists, deserialisation failure is recorded
	/// in <see cref="WidgetSuspensionService.LoadStateException" /> for later error handling.
	/// </remarks>

	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
		{
			_services = new ServiceCollection()
				.AddDomainServices()
				.AddPresentationServices(this)
				.BuildServiceProvider();

			WidgetView widgetView = _services.GetRequiredService<WidgetView>();
			WidgetViewModel widgetViewModel = _services.GetRequiredService<WidgetViewModel>();

			widgetView.DataContext = widgetViewModel;

			widgetView.Opened += OnWidgetViewOpened;
			widgetView.Closing += OnWidgetViewClosing;

			desktopLifetime.MainWindow = widgetView;
		}

		base.OnFrameworkInitializationCompleted();
	}

	/// <summary>
	///	Orchestrates the app shutdown sequence, including event unsubscription. It attempts to
	///	serialise the singleton <see cref="WidgetModel" /> state, and if it fails, notifies the user
	///	via an alert dialog.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This method is executed asynchronously because it must await
	/// <see cref="WidgetDialogService.ShowAlertAsync" /> and <see cref="Dispatcher.InvokeAsync" />.
	/// </para>
	/// <para>
	/// The alert dialog must be closed via the UI thread before its parent window closes, otherwise
	/// a runtime error will occur. To ensure the intended chronology of events, closure of the
	/// <see cref="WidgetView" /> is marshalled back to the UI thread via the Dispatcher.
	/// </para>
	/// </remarks>

	private async Task CleanUpAndCloseAsync()
	{
		if (_services == null)
		{
			throw new InvalidOperationException(Strings.Application_Exception_ServiceProvider_Null);
		}

		WidgetView widgetView = _services.GetRequiredService<WidgetView>();

		widgetView.Opened -= OnWidgetViewOpened;
		widgetView.Closing -= OnWidgetViewClosing;

		WidgetModel widgetModel = _services.GetRequiredService<WidgetModel>();

		WidgetSuspensionService widgetSuspensionService =
			_services.GetRequiredService<WidgetSuspensionService>();

		WidgetDialogService widgetDialogService =
			_services.GetRequiredService<WidgetDialogService>();

		try
		{
			if (!widgetSuspensionService.TrySaveState(widgetModel, out IOException? ex))
			{
				await widgetDialogService.ShowAlertAsync(
					AlertFlavour.Warning,
					ex.Message
				).ConfigureAwait(false);
			}
		}
		finally
		{
			/* Dispose() must be called before the primary application window is closed, otherwise
			 * it won't be executed. */

			this.Dispose();
			await Dispatcher.UIThread.InvokeAsync(() => widgetView.Close());
		}
	}

	/// <summary>
	/// Handles the <see cref="WidgetView" /> <see cref="Window.Closing" /> event. Immediately
	/// pauses window closure and initiates asynchronous cleanup of the application state and
	/// services.
	/// </summary>
	/// <remarks>
	/// Closure of WidgetView is cancelled immediately in order to allow
	/// <see cref="CleanUpAndCloseAsync" /> to carry out its cleanup and shutdown operations before
	/// the application is terminated. This independent asynchronous cleanup task is intentionally
	/// not awaited; application shutdown will proceed afterwards.
	/// </remarks>

	private void OnWidgetViewClosing(object? sender, WindowClosingEventArgs e)
	{
		if (_isAppShutdownAfoot)
		{
			return;
		}

		_isAppShutdownAfoot = true;
		e.Cancel = true;

		_ = CleanUpAndCloseAsync();
	}

	/// <summary>
	/// Handles the <see cref="WidgetView" /> <see cref="Window.Opened" /> event. Its
	/// responsibilities include instantiation of the <see cref="WidgetDialogService" /> and
	/// <see cref="UnhandledExceptionNotifier" />. An alert is displayed to the user if prior
	/// deserialisation of the application state by the <see cref="WidgetSuspensionService" />
	/// raised an exception.
	/// </summary>
	/// <remarks>
	/// It is intentional that this event handler is responsible for instantiating the
	/// WidgetDialogService. Consider that Avalonia permits modal dialogs to spawn only when their
	/// parent window is open. Furthermore, since the UnhandledExceptionNotifier is itself dependent
	/// on the WidgetDialogService, it too is instantiated immediately afterwards. Thus is minimised
	/// the period of vulnerability during which no exception handler is active.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// Thrown if the <see cref="ServiceProvider" /> has not been instantiated. This would indicate
	/// a dependency injection configuration error and should not occur during normal operation.
	/// </exception>

	private async void OnWidgetViewOpened(object? sender, EventArgs e)
	{
		if (_services == null)
		{
			throw new InvalidOperationException(Strings.Application_Exception_ServiceProvider_Null);
		}

		WidgetDialogService widgetDialogService =
			_services.GetRequiredService<WidgetDialogService>();

		// Force instantiation of the UnhandledExceptionNotifier.
		_ = _services.GetRequiredService<UnhandledExceptionNotifier>();

		WidgetSuspensionService widgetSuspensionService =
			_services.GetRequiredService<WidgetSuspensionService>();

		if (widgetSuspensionService.LoadStateException is IOException ex)
		{
			await widgetDialogService.ShowAlertAsync(
				AlertFlavour.Warning,
				ex.Message
			).ConfigureAwait(false);
		}
	}

	public void Dispose()
	{
		_services?.Dispose();
	}
}
