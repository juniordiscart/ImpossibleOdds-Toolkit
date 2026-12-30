using System;
using System.Collections.Generic;
using ImpossibleOdds.Xml;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The best scores, saved as highscores.xml. The entries are a list of child elements:
	///
	/// &lt;HighScores&gt;
	///   &lt;Entries&gt;
	///     &lt;Entry Rank="1"&gt;
	///       &lt;Name&gt;JAN&lt;/Name&gt;
	///       ...
	///
	/// See Docs/Xml.md#arrays-and-lists.
	/// </summary>
	[XmlObject(RootName = "HighScores")]
	public class HighScoreTable
	{
		public const int Capacity = 10;

		[XmlListElement("Entries", EntryName = "Entry")]
		private List<HighScoreEntry> entries = new List<HighScoreEntry>();

		public IReadOnlyList<HighScoreEntry> Entries
		{
			get => entries;
		}

		/// <summary>
		/// Whether a score is good enough to make it into the table.
		/// </summary>
		public bool Qualifies(int score)
		{
			return (score > 0) && ((entries.Count < Capacity) || (score > entries[entries.Count - 1].Score));
		}

		/// <summary>
		/// Adds an entry at its place in the table and drops whatever falls off the end.
		/// </summary>
		/// <returns>The rank of the new entry (1 is the best), or 0 when it didn't qualify.</returns>
		public int Add(HighScoreEntry entry)
		{
			entry.ThrowIfNull(nameof(entry));

			if (!Qualifies(entry.Score))
			{
				return 0;
			}

			// A new score goes below existing entries with the same score.
			int index = entries.FindIndex(e => e.Score < entry.Score);
			if (index < 0)
			{
				index = entries.Count;
			}

			entries.Insert(index, entry);
			if (entries.Count > Capacity)
			{
				entries.RemoveRange(Capacity, entries.Count - Capacity);
			}

			for (int i = 0; i < entries.Count; ++i)
			{
				entries[i].Rank = i + 1;
			}

			return index + 1;
		}
	}

	/// <summary>
	/// One line in the high score table. The rank is an attribute, the other values are elements.
	/// </summary>
	[XmlObject]
	public class HighScoreEntry
	{
		[XmlAttribute("Rank")]
		private int rank = 0;
		[XmlElement("Name")]
		private string name = string.Empty;
		[XmlElement("Score")]
		private int score = 0;
		[XmlElement("Wave")]
		private int wave = 0;
		[XmlElement("Difficulty")]
		private Difficulty difficulty = Difficulty.Normal;
		[XmlElement("Date")]
		private DateTime date = DateTime.MinValue;

		public int Rank
		{
			get => rank;
			internal set => rank = value;
		}

		public string Name
		{
			get => name;
		}

		public int Score
		{
			get => score;
		}

		public int Wave
		{
			get => wave;
		}

		public Difficulty Difficulty
		{
			get => difficulty;
		}

		public DateTime Date
		{
			get => date;
		}

		/// <summary>
		/// Used by the XML processor when reading the table back.
		/// </summary>
		public HighScoreEntry()
		{ }

		public HighScoreEntry(string name, int score, int wave, Difficulty difficulty, DateTime date)
		{
			this.name = name;
			this.score = score;
			this.wave = wave;
			this.difficulty = difficulty;
			this.date = date;
		}
	}
}
