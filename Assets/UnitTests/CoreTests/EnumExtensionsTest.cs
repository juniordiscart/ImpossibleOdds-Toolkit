using ImpossibleOdds;
using NUnit.Framework;

namespace Tests
{
	public class EnumExtensionsTest
	{
		public enum GameMode
		{
			[DisplayName(Name = "Time Trial", LocalizationKey = "gamemodes/time_trial")]
			TimeTrial,
			[DisplayName(Name = "Race")]
			Race,
			[DisplayName(LocalizationKey = "gamemodes/free_roam")]
			FreeRoam,
			Undecorated
		}

		[TestCase(GameMode.TimeTrial, "Time Trial")]
		[TestCase(GameMode.Race, "Race")]
		[TestCase(GameMode.FreeRoam, "FreeRoam")] // Only a localization key: falls back to the code name.
		[TestCase(GameMode.Undecorated, "Undecorated")]
		public void DisplayName_ReturnsTheDefinedNameOrElseTheCodeName(GameMode value, string expected)
		{
			Assert.AreEqual(expected, value.DisplayName());
		}

		[TestCase(GameMode.TimeTrial, "gamemodes/time_trial")]
		[TestCase(GameMode.Race, "")] // Only a display name.
		[TestCase(GameMode.FreeRoam, "gamemodes/free_roam")]
		[TestCase(GameMode.Undecorated, "")]
		public void LocalizationKey_ReturnsTheDefinedKeyOrElseEmpty(GameMode value, string expected)
		{
			Assert.AreEqual(expected, value.LocalizationKey());
		}
	}
}
