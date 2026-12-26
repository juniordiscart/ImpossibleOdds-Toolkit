namespace ImpossibleOdds.Examples.Runnables
{
	using UnityEngine;
	using UnityEngine.UI;
	using ImpossibleOdds.Runnables;
	using TMPro;

	public class TestRunnables : MonoBehaviour
	{
		[SerializeField]
		private Button btnPrintFrames = null;
		[SerializeField]
		private TextMeshProUGUI txtUpdateCounter = null;

		private FrameCounter frameCounter = null;

		private void Start()
		{
			Application.targetFrameRate = 60;

			frameCounter = new FrameCounter();
			SceneRunner.Get.AddUpdate(frameCounter);
			SceneRunner.Get.AddFixedUpdate(frameCounter);

			OnPrintFrames();
			btnPrintFrames.onClick.AddListener(OnPrintFrames);
		}

		private void OnPrintFrames()
		{
			txtUpdateCounter.text = $"Updates: {frameCounter.UpdateCounter}, Fixed updates: {frameCounter.FixedUpdateCounter}";
		}
	}
}
