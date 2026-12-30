using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Small pieces of UI that are built in code, because their number depends on the game.
	/// </summary>
	public static class UiElements
	{
		/// <summary>
		/// A row with a name on the left and a value on the right.
		/// </summary>
		public static VisualElement StatRow(string name, string value)
		{
			VisualElement row = new VisualElement();
			row.AddToClassList("stat-row");
			row.Add(Label(name, "stat-row__name"));
			row.Add(Label(value, "stat-row__value"));
			return row;
		}

		public static Label Label(string text, params string[] classes)
		{
			Label label = new Label(text);
			foreach (string c in classes)
			{
				label.AddToClassList(c);
			}

			return label;
		}
	}
}
