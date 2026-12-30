#if ARENA_DEMO_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Keyboard and mouse through the Input System package, with the same keys as InputManagerControls.
	/// Used when the Input System package is installed and enabled in the project's Active Input Handling.
	/// The demo's assembly only references the package when it's installed (see the assembly definition's
	/// version defines), so the demo also compiles without it.
	/// </summary>
	public class InputSystemControls : IPlayerInput, IGameCommands
	{
		private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);
		private static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
		private static readonly Key[] NumpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

		private readonly Camera camera;
		private readonly UiRoot ui;

		public Vector3 Move
		{
			get
			{
				Keyboard keyboard = Keyboard.current;
				if (keyboard == null)
				{
					return Vector3.zero;
				}

				float x = Axis(keyboard.aKey, keyboard.leftArrowKey, keyboard.dKey, keyboard.rightArrowKey);
				float z = Axis(keyboard.sKey, keyboard.downArrowKey, keyboard.wKey, keyboard.upArrowKey);
				return Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
			}
		}

		public bool Fire
		{
			get
			{
				Mouse mouse = Mouse.current;
				// A click on the UI, e.g. on the Under the Hood overlay, doesn't fire.
				bool click = (mouse != null) && mouse.leftButton.isPressed && !ui.IsPointerOverUi(mouse.position.ReadValue());
				return click || IsHeld(Key.Space);
			}
		}

		public bool Back
		{
			get => WasPressed(Key.Escape);
		}

		public bool Confirm
		{
			get => WasPressed(Key.Enter) || WasPressed(Key.NumpadEnter);
		}

		public bool ToggleOverlay
		{
			get => WasPressed(Key.F1);
		}

		public bool ReloadConfig
		{
			get => WasPressed(Key.F5);
		}

		public InputSystemControls(Camera camera, UiRoot ui)
		{
			camera.ThrowIfNull(nameof(camera));
			ui.ThrowIfNull(nameof(ui));
			this.camera = camera;
			this.ui = ui;
		}

		public bool TryGetAimPoint(out Vector3 point)
		{
			Mouse mouse = Mouse.current;
			if (mouse != null)
			{
				Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
				if (Ground.Raycast(ray, out float distance))
				{
					point = ray.GetPoint(distance);
					return true;
				}
			}

			point = Vector3.zero;
			return false;
		}

		public bool TryGetChoice(int choiceCount, out int choice)
		{
			for (int i = 0; i < Mathf.Min(choiceCount, DigitKeys.Length); ++i)
			{
				if (WasPressed(DigitKeys[i]) || WasPressed(NumpadKeys[i]))
				{
					choice = i;
					return true;
				}
			}

			choice = -1;
			return false;
		}

		private static float Axis(KeyControl negative, KeyControl negativeAlt, KeyControl positive, KeyControl positiveAlt)
		{
			float value = 0f;
			if (negative.isPressed || negativeAlt.isPressed)
			{
				value -= 1f;
			}

			if (positive.isPressed || positiveAlt.isPressed)
			{
				value += 1f;
			}

			return value;
		}

		private static bool WasPressed(Key key)
		{
			Keyboard keyboard = Keyboard.current;
			return (keyboard != null) && keyboard[key].wasPressedThisFrame;
		}

		private static bool IsHeld(Key key)
		{
			Keyboard keyboard = Keyboard.current;
			return (keyboard != null) && keyboard[key].isPressed;
		}
	}
}
#endif
