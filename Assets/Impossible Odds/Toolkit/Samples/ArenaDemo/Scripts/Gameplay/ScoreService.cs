using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Awards points for kills. Kills in quick succession build up a combo that multiplies the points;
	/// the combo drops back when no enemy is destroyed for a while.
	/// </summary>
	[Injectable]
	public class ScoreService : IRunnable
	{
		public const int MaxCombo = 5;
		public const int KillsPerComboStep = 3;
		public const float ComboTimeout = 2.5f;

		[Inject]
		private GameSession session = null;

		private int killStreak = 0;
		private float comboTimeLeft = 0f;

		public int Combo
		{
			get => Mathf.Min(MaxCombo, 1 + (killStreak / KillsPerComboStep));
		}

		/// <summary>
		/// Time left before the combo drops, from 0 to 1.
		/// </summary>
		public float ComboTimeFraction
		{
			get => Mathf.Clamp01(comboTimeLeft / ComboTimeout);
		}

		public void RegisterKill(int baseScore)
		{
			int points = Mathf.RoundToInt(baseScore * session.Profile.ScoreMultiplier * Combo);
			session.AddKill(points, Combo);
			++killStreak;
			comboTimeLeft = ComboTimeout;
		}

		public void Update()
		{
			if (comboTimeLeft <= 0f)
			{
				return;
			}

			comboTimeLeft -= Time.deltaTime;
			if (comboTimeLeft <= 0f)
			{
				killStreak = 0;
			}
		}
	}
}
