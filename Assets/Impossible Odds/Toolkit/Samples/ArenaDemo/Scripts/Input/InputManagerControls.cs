#if ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Keyboard and mouse through the built-in Input Manager: WASD or the arrow keys to move,
	/// the mouse to aim, and the left mouse button or Space to fire.
	/// Used when the project's Active Input Handling includes the Input Manager.
	/// </summary>
	public class InputManagerControls : IPlayerInput, IGameCommands
	{
		private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);

		private readonly Camera camera;
		private readonly UiRoot ui;

		public Vector3 Move
		{
			get => Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")), 1f);
		}

		public bool Fire
		{
			// A click on the UI, e.g. on the Under the Hood overlay, doesn't fire.
			get => (Input.GetMouseButton(0) && !ui.IsPointerOverUi(Input.mousePosition)) || Input.GetKey(KeyCode.Space);
		}

		public bool Back
		{
			get => Input.GetKeyDown(KeyCode.Escape);
		}

		public bool Confirm
		{
			get => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
		}

		public bool ToggleOverlay
		{
			get => Input.GetKeyDown(KeyCode.F1);
		}

		public bool ReloadConfig
		{
			get => Input.GetKeyDown(KeyCode.F5);
		}

		public InputManagerControls(Camera camera, UiRoot ui)
		{
			camera.ThrowIfNull(nameof(camera));
			ui.ThrowIfNull(nameof(ui));
			this.camera = camera;
			this.ui = ui;
		}

		public bool TryGetAimPoint(out Vector3 point)
		{
			Ray ray = camera.ScreenPointToRay(Input.mousePosition);
			if (Ground.Raycast(ray, out float distance))
			{
				point = ray.GetPoint(distance);
				return true;
			}

			point = Vector3.zero;
			return false;
		}

		public bool TryGetChoice(int choiceCount, out int choice)
		{
			for (int i = 0; i < Mathf.Min(choiceCount, 9); ++i)
			{
				if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
				{
					choice = i;
					return true;
				}
			}

			choice = -1;
			return false;
		}
	}
}
#endif
