using DateToday.Models;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace DateToday.DomainServices;

/// <summary>
/// A generic service capable of loading and saving an application state to persistent storage.
/// </summary>

internal static class GenericSuspensionService
{
	/// <summary>
	/// Attempts to serialise an application state to persistent storage by means of synchronous
	/// operations.
	/// </summary>
	/// <typeparam name="T">The application state type.</typeparam>
	/// <param name="state">The application state.</param>
	/// <param name="exception">
	/// If an <see cref="IOException" /> occurs during serialisation, it will be assigned to this
	/// parameter; otherwise <see langword="null" />.
	/// </param>
	/// <param name="typeInfo">The source-generated metadata for <typeparamref name="T" />.</param>
	/// <param name="directoryPath">
	/// The location in persistent storage of the directory into which the application state file
	/// will be saved.
	/// </param>
	/// <param name="filename">
	/// The desired name of the application state file.
	/// </param>
	/// <param name="exceptionFormat">
	/// A <see cref="CompositeFormat" /> into which, in the event that a serialisation exception
	/// occurs, the <paramref name="directoryPath" /> and internal exception message will be
	/// inserted. The resulting friendly error message will be passed to an
	/// <see cref="IOException" /> and assigned to <paramref name="exception" />.
	/// </param>
	/// <returns>
	/// <see langword="true" /> if the application state was persisted successfully; otherwise
	/// <see langword="false" />.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	/// Thrown when <paramref name="state" />, <paramref name="typeInfo" />,
	/// <paramref name="directoryPath" />, <paramref name="filename" />,
	/// or <paramref name="exceptionFormat" /> are <see langword="null" />.
	/// </exception>

	public static bool TrySaveState<T>(
		T state,
		[NotNullWhen(false)] out IOException? exception,
		JsonTypeInfo<T> typeInfo,
		string directoryPath,
		string filename,
		CompositeFormat exceptionFormat)
			where T : ISuspensionState
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(typeInfo);
		ArgumentNullException.ThrowIfNull(exceptionFormat);

		try
		{
			SaveStateOrThrow(state, typeInfo, directoryPath, filename, exceptionFormat);

			exception = null;
			return true;
		}
		catch (IOException ex)
		{
			exception = ex;
			return false;
		}
	}

	[SuppressMessage(
		"Security",
		"CA5394",
		Justification =
			"""
				The method uses Random.Shared.Next() to generate a name for a temporary file.
				Cryptographic security is neither useful nor important here.
			""")]

	private static void SaveStateOrThrow<T>(
		T state,
		JsonTypeInfo<T> typeInfo,
		string directoryPath,
		string filename,
		CompositeFormat exceptionFormat)
			where T : ISuspensionState
	{
		// This will throw an ArgumentNullException if either string is null.
		string filepathToState = Path.Combine(directoryPath, filename);

		string temporaryFilepathToState = Path.Combine(
			directoryPath,
			$"{filename}.{Random.Shared.Next():x8}.tmp");

		try
		{
			Directory.CreateDirectory(directoryPath);

			/* In order to avoid a scenario in which a corrupt file is left in persistent storage,
			 * this method will first attempt to serialise the input state into a temporary file.
			 * Only when this process succeeds is any existing persisted state overwritten. */

			{
				using FileStream fileStreamForTemporaryStateFile =
					File.Open(
						temporaryFilepathToState,
						FileMode.CreateNew,
						FileAccess.Write,
						FileShare.None);

				JsonSerializer.Serialize(fileStreamForTemporaryStateFile, state, typeInfo);
				fileStreamForTemporaryStateFile.Flush(flushToDisk: true);
			}

			File.Move(temporaryFilepathToState, filepathToState, overwrite: true);
		}
		catch (Exception ex)
		when (ex is PathTooLongException
				 or IOException
				 or UnauthorizedAccessException
				 or JsonException)
		{
			string failedToPersistStateExceptionMessage =
				string.Format(
					CultureInfo.InvariantCulture,
					exceptionFormat,
					directoryPath,
					ex.Message);

			throw new IOException(failedToPersistStateExceptionMessage, ex);
		}
		finally
		{
			/* In the event that execution of this method was interrupted by an exception, a new
			 * temporary file could still exist. Therefore, the method attempts to delete it here.
			 * The File.Delete(…) method will succeed regardless of whether the temporary file
			 * exists, provided that no exception is raised. */

			try
			{
				File.Delete(temporaryFilepathToState);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				/* A best-effort attempt was made to delete the temporary file. If an IOException or
				 * UnauthorizedAccessException were raised, they must not replace any prior
				 * exception that caused state persistence to fail. Therefore, these exceptions are
				 * swallowed silently. */
			}
		}
	}

	/// <summary>
	/// Attempts to deserialise an application state from persistent storage by means of synchronous
	/// operations.
	/// </summary>
	/// <remarks>
	/// The method returns <see langword="true" />, and a <see langword="null" />
	/// <paramref name="state" /> in two cases: when no application state file exists, and when the
	/// file contains the literal JSON value <c>null</c>. Callers should interpret a
	/// <see langword="null" /> <paramref name="state" /> as a signal to use a default application
	/// state, rather than as an error.
	/// </remarks>
	/// <typeparam name="T">The expected application state type.</typeparam>
	/// <param name="state">
	/// The application state if it exists in persistent storage and has been deserialised
	/// successfully; <see langword="null" /> if no persisted state exists, if the persisted value
	/// is the JSON literal <c>null</c>, or if deserialisation failed.
	/// </param>
	/// <param name="exception">
	/// If an <see cref="IOException" /> occurs during deserialisation, it will be assigned to this
	/// parameter; otherwise <see langword="null" />.
	/// </param>
	/// <param name="typeInfo">The source-generated metadata for <typeparamref name="T" />.</param>
	/// <param name="directoryPath">
	/// The location in persistent storage of the directory from which the application state file
	/// will be loaded.
	/// </param>
	/// <param name="filename">
	/// The name of the application state file.
	/// </param>
	/// <param name="exceptionFormat">
	/// A <see cref="CompositeFormat" /> into which, in the event that a deserialisation exception
	/// occurs, the <paramref name="directoryPath" /> and internal exception message will be
	/// inserted. The resulting friendly error message will be passed to an
	/// <see cref="IOException" /> and assigned to <paramref name="exception" />.
	/// </param>
	/// <returns>
	/// <see langword="false" /> when an exception was raised during deserialisation; otherwise
	/// <see langword="true" />.
	/// </returns>
	/// <exception cref="ArgumentNullException">
	/// Thrown when <paramref name="typeInfo" />, <paramref name="directoryPath"/>,
	/// <paramref name="filename"/>, or <paramref name="exceptionFormat" /> are
	/// <see langword="null" />.
	/// </exception>

	public static bool TryLoadState<T>(
		out T? state,
		out IOException? exception,
		JsonTypeInfo<T> typeInfo,
		string directoryPath,
		string filename,
		CompositeFormat exceptionFormat)
			where T : ISuspensionState
	{
		ArgumentNullException.ThrowIfNull(typeInfo);
		ArgumentNullException.ThrowIfNull(exceptionFormat);

		try
		{
			state = LoadStateOrThrow(typeInfo, directoryPath, filename, exceptionFormat);
			exception = null;

			return true;
		}
		catch (IOException ex)
		{
			state = default;
			exception = ex;

			return false;
		}
	}

	private static T? LoadStateOrThrow<T>(
		JsonTypeInfo<T> typeInfo,
		string directoryPath,
		string filename,
		CompositeFormat exceptionFormat)
			where T : ISuspensionState
	{
		// This will throw an ArgumentNullException if either string is null.
		string filepath = Path.Combine(directoryPath, filename);

		try
		{
			using FileStream targetFileStream = File.OpenRead(filepath);
			return JsonSerializer.Deserialize(targetFileStream, typeInfo);
		}
		catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
		{
			return default;
		}
		catch (Exception ex)
		when (ex is PathTooLongException
				 or UnauthorizedAccessException
				 or IOException
				 or JsonException)
		{
			string failedToDeserialiseStateExceptionMessage =
				string.Format(
					CultureInfo.InvariantCulture,
					exceptionFormat,
					directoryPath,
					ex.Message);

			throw new IOException(failedToDeserialiseStateExceptionMessage, ex);
		}
	}
}
