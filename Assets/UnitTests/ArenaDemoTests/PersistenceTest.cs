using System;
using System.IO;
using ImpossibleOdds.Samples.ArenaDemo;
using NUnit.Framework;

namespace ImpossibleOdds.Samples.ArenaDemo.Tests
{
	public class PersistenceTest
	{
		private string directory = string.Empty;

		[SetUp]
		public void SetUp()
		{
			directory = Path.Combine(Path.GetTempPath(), $"ArenaDemoTests_{Guid.NewGuid():N}");
			Directory.CreateDirectory(directory);
		}

		[TearDown]
		public void TearDown()
		{
			if (Directory.Exists(directory))
			{
				Directory.Delete(directory, true);
			}
		}

		[Test]
		public void Settings_MissingFile_LoadsDefaultsWithoutWriting()
		{
			SettingsService service = new SettingsService(directory);
			service.Load();

			Assert.That(service.Settings.Difficulty, Is.EqualTo(Difficulty.Normal));
			Assert.That(service.Settings.MasterVolume, Is.EqualTo(0.8f));
			Assert.That(File.Exists(service.FilePath), Is.False);
		}

		[Test]
		public void Settings_SerializeCurrent_ShowsTheValuesWithoutWriting()
		{
			SettingsService service = new SettingsService(directory);
			service.Load();
			service.Settings.Difficulty = Difficulty.Hard;

			string xml = service.SerializeCurrent();

			Assert.That(xml, Does.Contain("<Settings "));
			Assert.That(xml, Does.Contain("Difficulty=\"Hard\""));
			Assert.That(File.Exists(service.FilePath), Is.False);
		}

		[Test]
		public void HighScores_SerializeCurrent_ShowsTheEntries()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Load();
			Assert.That(service.SerializeCurrent(), Does.Contain("<HighScores"));

			service.Submit("Ada", 500, 3, Difficulty.Easy);
			string xml = service.SerializeCurrent();

			Assert.That(xml, Does.Contain("<Name>Ada</Name>"));
			Assert.That(xml, Does.Contain("<Score>500</Score>"));
		}

		[Test]
		public void Settings_RoundTrip()
		{
			SettingsService service = new SettingsService(directory);
			service.Load();
			service.Settings.MasterVolume = 0.25f;
			service.Settings.SfxVolume = 0.5f;
			service.Settings.Difficulty = Difficulty.Hard;
			service.Settings.ShowFps = true;
			service.Settings.ScreenShake = false;
			service.Save();

			SettingsService reloaded = new SettingsService(directory);
			reloaded.Load();

			Assert.That(reloaded.Settings.MasterVolume, Is.EqualTo(0.25f));
			Assert.That(reloaded.Settings.SfxVolume, Is.EqualTo(0.5f));
			Assert.That(reloaded.Settings.Difficulty, Is.EqualTo(Difficulty.Hard));
			Assert.That(reloaded.Settings.ShowFps, Is.True);
			Assert.That(reloaded.Settings.ScreenShake, Is.False);
		}

		[Test]
		public void Settings_AreWrittenAsAttributesOfTheSettingsElement()
		{
			SettingsService service = new SettingsService(directory);
			service.Settings.Difficulty = Difficulty.Hard;
			service.Save();

			string xml = File.ReadAllText(service.FilePath);
			Assert.That(xml, Does.Contain("<Settings "));
			Assert.That(xml, Does.Contain("Difficulty=\"Hard\""));
			Assert.That(xml, Does.Contain("MasterVolume=\"0.8\""));
		}

		[Test]
		public void Settings_Save_RaisesSettingsChanged()
		{
			SettingsService service = new SettingsService(directory);
			GameSettings received = null;
			service.onSettingsChanged += s => received = s;
			service.Save();

			Assert.That(received, Is.SameAs(service.Settings));
		}

		[Test]
		public void Settings_VolumeIsClamped()
		{
			GameSettings settings = new GameSettings();
			settings.MasterVolume = 2f;
			settings.SfxVolume = -1f;

			Assert.That(settings.MasterVolume, Is.EqualTo(1f));
			Assert.That(settings.SfxVolume, Is.EqualTo(0f));
		}

		[Test]
		public void Settings_InvalidXml_FallsBackToDefaultsAndKeepsTheFile()
		{
			SettingsService service = new SettingsService(directory);
			File.WriteAllText(service.FilePath, "<Settings MasterVolume=");
			service.Load();

			Assert.That(service.Settings.MasterVolume, Is.EqualTo(0.8f));
			Assert.That(File.Exists(service.FilePath), Is.False);
			Assert.That(File.ReadAllText(service.FilePath + XmlFileStore.CorruptFileExtension), Is.EqualTo("<Settings MasterVolume="));
		}

		[Test]
		public void Settings_WrongRootElement_FallsBackToDefaults()
		{
			SettingsService service = new SettingsService(directory);
			File.WriteAllText(service.FilePath, "<HighScores />");
			service.Load();

			Assert.That(service.Settings.Difficulty, Is.EqualTo(Difficulty.Normal));
			Assert.That(File.Exists(service.FilePath + XmlFileStore.CorruptFileExtension), Is.True);
		}

		[Test]
		public void Settings_UnknownEnumValue_FallsBackToDefaults()
		{
			SettingsService service = new SettingsService(directory);
			File.WriteAllText(service.FilePath, "<Settings Difficulty=\"Nightmare\" />");
			service.Load();

			Assert.That(service.Settings.Difficulty, Is.EqualTo(Difficulty.Normal));
			Assert.That(File.Exists(service.FilePath + XmlFileStore.CorruptFileExtension), Is.True);
		}

		[Test]
		public void HighScores_AreKeptInDescendingOrderWithRanks()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Submit("B", 200, 2, Difficulty.Normal);
			service.Submit("A", 300, 3, Difficulty.Normal);
			service.Submit("C", 100, 1, Difficulty.Normal);

			Assert.That(service.Entries, Has.Count.EqualTo(3));
			Assert.That(service.Entries[0].Name, Is.EqualTo("A"));
			Assert.That(service.Entries[1].Name, Is.EqualTo("B"));
			Assert.That(service.Entries[2].Name, Is.EqualTo("C"));
			Assert.That(service.Entries[0].Rank, Is.EqualTo(1));
			Assert.That(service.Entries[2].Rank, Is.EqualTo(3));
		}

		[Test]
		public void HighScores_EqualScoreGoesBelowTheExistingOne()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Submit("FIRST", 100, 1, Difficulty.Normal);
			int rank = service.Submit("SECOND", 100, 1, Difficulty.Normal);

			Assert.That(rank, Is.EqualTo(2));
			Assert.That(service.Entries[1].Name, Is.EqualTo("SECOND"));
		}

		[Test]
		public void HighScores_KeepOnlyTheBestEntries()
		{
			HighScoreService service = new HighScoreService(directory);
			for (int i = 1; i <= HighScoreTable.Capacity + 2; ++i)
			{
				service.Submit($"P{i}", i * 10, 1, Difficulty.Normal);
			}

			Assert.That(service.Entries, Has.Count.EqualTo(HighScoreTable.Capacity));
			Assert.That(service.Entries[0].Score, Is.EqualTo((HighScoreTable.Capacity + 2) * 10));
			Assert.That(service.Entries[HighScoreTable.Capacity - 1].Score, Is.EqualTo(30));
			Assert.That(service.Entries[HighScoreTable.Capacity - 1].Rank, Is.EqualTo(HighScoreTable.Capacity));
		}

		[Test]
		public void HighScores_Qualifies()
		{
			HighScoreService service = new HighScoreService(directory);
			Assert.That(service.Qualifies(1), Is.True);
			Assert.That(service.Qualifies(0), Is.False);

			for (int i = 1; i <= HighScoreTable.Capacity; ++i)
			{
				service.Submit($"P{i}", i * 10, 1, Difficulty.Normal);
			}

			Assert.That(service.Qualifies(10), Is.False);
			Assert.That(service.Qualifies(11), Is.True);
		}

		[Test]
		public void HighScores_NonQualifyingScore_ReturnsZeroAndDoesNotWrite()
		{
			HighScoreService service = new HighScoreService(directory);
			int rank = service.Submit("NOBODY", 0, 1, Difficulty.Normal);

			Assert.That(rank, Is.EqualTo(0));
			Assert.That(service.Entries, Is.Empty);
			Assert.That(File.Exists(service.FilePath), Is.False);
		}

		[Test]
		public void HighScores_NameIsTrimmedAndShortened()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Submit("  ABCDEFGHIJKLMNOP  ", 30, 1, Difficulty.Normal);
			service.Submit("   ", 20, 1, Difficulty.Normal);

			Assert.That(service.Entries[0].Name, Is.EqualTo("ABCDEFGHIJKL"));
			Assert.That(service.Entries[1].Name, Is.EqualTo("PLAYER"));
		}

		[Test]
		public void HighScores_RoundTrip()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Submit("JAN", 18450, 12, Difficulty.Hard);
			service.Submit("ANA", 900, 3, Difficulty.Easy);
			HighScoreEntry original = service.Entries[0];

			HighScoreService reloaded = new HighScoreService(directory);
			reloaded.Load();

			Assert.That(reloaded.Entries, Has.Count.EqualTo(2));
			HighScoreEntry entry = reloaded.Entries[0];
			Assert.That(entry.Rank, Is.EqualTo(1));
			Assert.That(entry.Name, Is.EqualTo("JAN"));
			Assert.That(entry.Score, Is.EqualTo(18450));
			Assert.That(entry.Wave, Is.EqualTo(12));
			Assert.That(entry.Difficulty, Is.EqualTo(Difficulty.Hard));
			Assert.That(entry.Date, Is.EqualTo(original.Date));
			Assert.That(reloaded.Entries[1].Difficulty, Is.EqualTo(Difficulty.Easy));
		}

		[Test]
		public void HighScores_AreWrittenAsEntryElements()
		{
			HighScoreService service = new HighScoreService(directory);
			service.Submit("JAN", 100, 2, Difficulty.Normal);

			string xml = File.ReadAllText(service.FilePath);
			Assert.That(xml, Does.Contain("<HighScores"));
			Assert.That(xml, Does.Contain("<Entries>"));
			Assert.That(xml, Does.Contain("<Entry Rank=\"1\">"));
			Assert.That(xml, Does.Contain("<Name>JAN</Name>"));
		}

		[Test]
		public void HighScores_InvalidXml_FallsBackToAnEmptyTable()
		{
			HighScoreService service = new HighScoreService(directory);
			File.WriteAllText(service.FilePath, "this is not xml");
			service.Load();

			Assert.That(service.Entries, Is.Empty);
			Assert.That(File.Exists(service.FilePath + XmlFileStore.CorruptFileExtension), Is.True);
		}
	}
}
