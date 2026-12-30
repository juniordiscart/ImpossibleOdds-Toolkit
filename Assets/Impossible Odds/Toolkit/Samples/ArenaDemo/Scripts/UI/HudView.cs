using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The in-game HUD: score, combo, wave, health, FPS and the banner at the start of a wave.
	/// Labels only change when their value does, so the UI isn't rebuilt every frame.
	/// </summary>
	public class HudView
	{
		private const float BannerDuration = 1.6f;
		private const float LowHealthFraction = 0.3f;
		private const float FpsInterval = 0.5f;

		private readonly Label score;
		private readonly VisualElement combo;
		private readonly Label comboLabel;
		private readonly VisualElement comboFill;
		private readonly Label wave;
		private readonly Label fps;
		private readonly Label banner;
		private readonly Label healthLabel;
		private readonly VisualElement healthFill;

		private int shownScore = -1;
		private int shownCombo = -1;
		private int shownWave = -1;
		private int shownHealth = -1;
		private int shownMaxHealth = -1;
		private int bannerWave = -1;
		private float bannerTimeLeft = 0f;
		private int fpsFrames = 0;
		private float fpsTime = 0f;

		public HudView(VisualElement panel)
		{
			score = UiRoot.Find<Label>(panel, UiNames.HudScore);
			combo = UiRoot.Find<VisualElement>(panel, UiNames.HudCombo);
			comboLabel = UiRoot.Find<Label>(panel, UiNames.HudComboLabel);
			comboFill = UiRoot.Find<VisualElement>(panel, UiNames.HudComboFill);
			wave = UiRoot.Find<Label>(panel, UiNames.HudWave);
			fps = UiRoot.Find<Label>(panel, UiNames.HudFps);
			banner = UiRoot.Find<Label>(panel, UiNames.HudBanner);
			healthLabel = UiRoot.Find<Label>(panel, UiNames.HudHealthLabel);
			healthFill = UiRoot.Find<VisualElement>(panel, UiNames.HudHealthFill);

			// Nothing on the HUD takes clicks, so they reach the game and fire the gun.
			panel.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
		}

		/// <summary>
		/// Forgets what's shown, e.g. for a new run, so everything is written again on the next update.
		/// </summary>
		public void Reset()
		{
			shownScore = shownCombo = shownWave = shownHealth = shownMaxHealth = bannerWave = -1;
		}

		public void Update(GameplayScope gameplay, bool showFps)
		{
			GameSession session = gameplay.Session;

			if (session.Score != shownScore)
			{
				shownScore = session.Score;
				score.text = shownScore.ToString("N0");
			}

			int currentCombo = gameplay.Score.Combo;
			if (currentCombo != shownCombo)
			{
				shownCombo = currentCombo;
				comboLabel.text = $"Combo x{currentCombo}";
				combo.EnableInClassList("hud__combo--inactive", currentCombo <= 1);
			}

			comboFill.style.width = Length.Percent(gameplay.Score.ComboTimeFraction * 100f);

			if (session.Wave != shownWave)
			{
				shownWave = session.Wave;
				wave.text = $"WAVE {shownWave}";
			}

			UpdateHealth(session.Player);
			UpdateBanner(session.Wave);
			UpdateFps(showFps);
		}

		private void UpdateHealth(PlayerStats player)
		{
			int health = Mathf.CeilToInt(player.Health);
			int maxHealth = Mathf.CeilToInt(player.MaxHealth);
			if ((health == shownHealth) && (maxHealth == shownMaxHealth))
			{
				return;
			}

			shownHealth = health;
			shownMaxHealth = maxHealth;
			float fraction = (maxHealth > 0) ? (player.Health / player.MaxHealth) : 0f;
			healthLabel.text = $"{health} / {maxHealth}";
			healthFill.style.width = Length.Percent(fraction * 100f);
			healthFill.EnableInClassList("bar__fill--low", fraction <= LowHealthFraction);
		}

		private void UpdateBanner(int currentWave)
		{
			// The banner announces each new wave once. The fade itself is a USS transition on opacity.
			if (currentWave != bannerWave)
			{
				bannerWave = currentWave;
				bannerTimeLeft = BannerDuration;
				banner.text = $"WAVE {currentWave}";
				banner.AddToClassList("hud__banner--visible");
			}

			if (bannerTimeLeft > 0f)
			{
				bannerTimeLeft -= Time.unscaledDeltaTime;
				if (bannerTimeLeft <= 0f)
				{
					banner.RemoveFromClassList("hud__banner--visible");
				}
			}
		}

		private void UpdateFps(bool showFps)
		{
			fps.EnableInClassList(UiRoot.HiddenClass, !showFps);
			if (!showFps)
			{
				return;
			}

			++fpsFrames;
			fpsTime += Time.unscaledDeltaTime;
			if (fpsTime >= FpsInterval)
			{
				fps.text = $"{Mathf.RoundToInt(fpsFrames / fpsTime)} FPS";
				fpsFrames = 0;
				fpsTime = 0f;
			}
		}
	}
}
