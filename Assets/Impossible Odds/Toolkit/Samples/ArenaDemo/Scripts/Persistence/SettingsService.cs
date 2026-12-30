using System;
using System.IO;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	public interface ISettingsService
	{
		/// <summary>
		/// Raised after the settings were saved.
		/// </summary>
		event Action<GameSettings> onSettingsChanged;

		GameSettings Settings
		{
			get;
		}

		string FilePath
		{
			get;
		}

		void Load();

		void Save();

		/// <summary>
		/// The current settings as XML, as they would be saved.
		/// </summary>
		string SerializeCurrent();
	}

	/// <summary>
	/// Keeps the player's preferences in an XML file.
	/// </summary>
	public class SettingsService : ISettingsService
	{
		public const string FileName = "settings.xml";

		private readonly string filePath;

		public event Action<GameSettings> onSettingsChanged;

		public GameSettings Settings
		{
			get;
			private set;
		} = new GameSettings();

		public string FilePath
		{
			get => filePath;
		}

		public SettingsService(string directory)
		{
			directory.ThrowIfNullOrWhitespace(nameof(directory));
			filePath = Path.Combine(directory, FileName);
		}

		public void Load()
		{
			Settings = XmlFileStore.LoadOrDefault(filePath, () => new GameSettings());
		}

		public void Save()
		{
			XmlFileStore.Save(filePath, Settings);
			onSettingsChanged.InvokeIfNotNull(Settings);
		}

		public string SerializeCurrent()
		{
			return XmlFileStore.Serialize(Settings);
		}
	}
}
