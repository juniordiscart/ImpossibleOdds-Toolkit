using ImpossibleOdds.Json;
using ImpossibleOdds.Xml;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The difficulty levels of the game.
	/// The enum is written by name in both the JSON config (JsonEnumString) and the XML settings (XmlEnumString),
	/// so that the files stay readable and survive reordering the values.
	/// The DisplayName attribute gives each value the text shown in the UI, without a switch statement.
	/// See Docs/CoreUtilities.md#enums and Docs/Json.md#enum-string-values--aliases.
	/// </summary>
	[JsonEnumString, XmlEnumString]
	public enum Difficulty
	{
		[DisplayName(Name = "Relaxed")]
		Easy,
		[DisplayName(Name = "Standard")]
		Normal,
		[DisplayName(Name = "Impossible Odds")]
		Hard
	}
}
