using System;
using System.IO;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Reads and writes objects as XML files, and never lets a damaged file stop the game.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class XmlFileStore
	{
		public const string CorruptFileExtension = ".corrupt";

		// Indented output, so the files are easy to read and edit by hand.
		private static readonly XmlOptions Options = new XmlOptions()
		{
			CompactOutput = false
		};

		/// <summary>
		/// Reads an object from an XML file. When the file doesn't exist, a default object is returned.
		/// When it can't be read, it's renamed with the .corrupt extension, so it can be inspected
		/// later, and a default object is returned.
		/// </summary>
		public static T LoadOrDefault<T>(string path, Func<T> createDefault)
		{
			if (!File.Exists(path))
			{
				return createDefault();
			}

			try
			{
				using StreamReader reader = File.OpenText(path);
				return XmlProcessor.Deserialize<T>(reader);
			}
			catch (Exception e) when ((e is XmlException) || (e is SerializationException))
			{
				// The XML processor throws the toolkit's XmlException for text that isn't valid XML,
				// and a SerializationException for valid XML that doesn't fit the type.
				// See Docs/Xml.md#errors.
				string corruptPath = path + CorruptFileExtension;
				File.Copy(path, corruptPath, true);
				File.Delete(path);
				Log.Warning($"{path} couldn't be read and was moved to {corruptPath}. Default values are used instead. Reason: {e.Message}");
				return createDefault();
			}
		}

		public static void Save(string path, object value)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			using StreamWriter writer = File.CreateText(path);
			XmlProcessor.Serialize(value, writer, Options);
		}

		/// <summary>
		/// The XML text a value would be saved as, for display purposes.
		/// </summary>
		public static string Serialize(object value)
		{
			return XmlProcessor.Serialize(value, Options);
		}

		/// <summary>
		/// The raw text of a file, for display purposes.
		/// </summary>
		public static string ReadText(string path)
		{
			return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
		}
	}
}
