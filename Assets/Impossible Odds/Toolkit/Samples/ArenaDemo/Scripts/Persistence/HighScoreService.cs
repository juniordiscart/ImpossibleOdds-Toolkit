using System;
using System.Collections.Generic;
using System.IO;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	public interface IHighScoreService
	{
		IReadOnlyList<HighScoreEntry> Entries
		{
			get;
		}

		string FilePath
		{
			get;
		}

		bool Qualifies(int score);

		/// <summary>
		/// Adds a score to the table and saves it.
		/// </summary>
		/// <returns>The rank of the new entry (1 is the best), or 0 when it didn't qualify.</returns>
		int Submit(string name, int score, int wave, Difficulty difficulty);

		void Load();

		/// <summary>
		/// The current table as XML, as it would be saved.
		/// </summary>
		string SerializeCurrent();
	}

	/// <summary>
	/// Keeps the high score table in an XML file.
	/// </summary>
	public class HighScoreService : IHighScoreService
	{
		public const string FileName = "highscores.xml";
		public const int MaxNameLength = 12;

		private readonly string filePath;
		private HighScoreTable table = new HighScoreTable();

		public IReadOnlyList<HighScoreEntry> Entries
		{
			get => table.Entries;
		}

		public string FilePath
		{
			get => filePath;
		}

		public HighScoreService(string directory)
		{
			directory.ThrowIfNullOrWhitespace(nameof(directory));
			filePath = Path.Combine(directory, FileName);
		}

		public bool Qualifies(int score)
		{
			return table.Qualifies(score);
		}

		public int Submit(string name, int score, int wave, Difficulty difficulty)
		{
			name = string.IsNullOrWhiteSpace(name) ? "PLAYER" : name.Trim();
			if (name.Length > MaxNameLength)
			{
				name = name.Substring(0, MaxNameLength);
			}

			int rank = table.Add(new HighScoreEntry(name, score, wave, difficulty, DateTime.Now));
			if (rank > 0)
			{
				XmlFileStore.Save(filePath, table);
			}

			return rank;
		}

		public void Load()
		{
			table = XmlFileStore.LoadOrDefault(filePath, () => new HighScoreTable());
		}

		public string SerializeCurrent()
		{
			return XmlFileStore.Serialize(table);
		}
	}
}
