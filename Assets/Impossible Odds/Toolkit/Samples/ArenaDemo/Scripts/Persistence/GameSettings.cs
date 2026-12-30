using ImpossibleOdds.Xml;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player's preferences, saved as settings.xml. Every value is an XML attribute,
	/// so the whole file is a single element:
	///
	/// &lt;Settings MasterVolume="0.8" SfxVolume="1" Difficulty="Normal" ShowFps="false" ScreenShake="true" /&gt;
	///
	/// The RootName must match when the file is read back. See Docs/Xml.md#setup.
	/// </summary>
	[XmlObject(RootName = "Settings")]
	public class GameSettings
	{
		[XmlAttribute("MasterVolume")]
		private float masterVolume = 0.8f;
		[XmlAttribute("SfxVolume")]
		private float sfxVolume = 1f;
		[XmlAttribute("Difficulty")]
		private Difficulty difficulty = Difficulty.Normal;
		[XmlAttribute("ShowFps")]
		private bool showFps = false;
		[XmlAttribute("ScreenShake")]
		private bool screenShake = true;

		public float MasterVolume
		{
			get => masterVolume;
			set => masterVolume = Mathf.Clamp01(value);
		}

		public float SfxVolume
		{
			get => sfxVolume;
			set => sfxVolume = Mathf.Clamp01(value);
		}

		public Difficulty Difficulty
		{
			get => difficulty;
			set => difficulty = value;
		}

		public bool ShowFps
		{
			get => showFps;
			set => showFps = value;
		}

		public bool ScreenShake
		{
			get => screenShake;
			set => screenShake = value;
		}
	}
}
