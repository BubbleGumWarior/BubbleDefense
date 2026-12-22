using Godot;

namespace BubbleDefense;

/// <summary>
/// Pause and 2x speed, from the Bar's Time manipulation pack. While paused, bugs can still be placed,
/// upgraded and sold; abilities wait. The tutorial has neither button.
/// </summary>
public partial class Battle
{
	Button _pauseBtn = null!, _fastBtn = null!;
	bool _timePack, _held, _fast;

	static readonly Color SpeedOff = new("efe0b6"), SpeedOn = new("9ed36a");

	void BuildSpeedButtons(bool owned)
	{
		_timePack = owned;
		_pauseBtn = TextButton("Pause", 28, SpeedOff, new Color("3a2606"), new Vector2(150, 80));
		// In co-op these are the host's: pause goes to everyone as an action, 2x sends bigger turns.
		_pauseBtn.Pressed += () =>
		{
			if (_net != null) Do(new Act { T = "pause", V = _held ? 0 : 1 });
			else SetHeld(!_held);
		};
		_fastBtn = TextButton("2x", 32, SpeedOff, new Color("3a2606"), new Vector2(110, 80));
		_fastBtn.Pressed += () =>
		{
			if (_net != null) { _net.SetSpeed(_net.Speed == 2 ? 1 : 2); return; }
			_fast = !_fast;
			Paint(_fastBtn, _fast);
		};
		_pauseBtn.Visible = _fastBtn.Visible = owned;
		_hud.AddChild(_pauseBtn);
		_hud.AddChild(_fastBtn);
	}

	/// <summary>Top right, beside the shop: an open card never covers them there.</summary>
	void LayoutSpeedButtons()
	{
		float right = Size.X - StripWidth - 14f;
		_fastBtn.Position = new Vector2(right - 110, 14);
		_fastBtn.Size = new Vector2(110, 80);
		_pauseBtn.Position = new Vector2(right - 110 - 16 - 150, 14);
		_pauseBtn.Size = new Vector2(150, 80);
	}

	void UpdateSpeedButtons() => _pauseBtn.Visible = _fastBtn.Visible = _timePack && !_tutorial && _waveBtn.Visible;

	void SetHeld(bool held)
	{
		_held = held;
		Ground.Held = Air.Held = held;
		if (held) _targeting = false;
		_pauseBtn.Text = held ? "Resume" : "Pause";
		Paint(_pauseBtn, held);
	}

	static void Paint(Button button, bool on)
	{
		var bg = on ? SpeedOn : SpeedOff;
		var box = Box(bg, bg.Darkened(0.35f), 3, 18, 18f);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) button.AddThemeStyleboxOverride(n, box);
	}

	/// <summary>A paused frame: the bubbles, the clock and every shot stand still.</summary>
	void Hold(float dt)
	{
		foreach (var t in _towers) t.Animate(dt);
		_ghost?.Animate(dt);
		// A bug sold during the pause still leaves.
		for (int i = _towers.Count - 1; i >= 0; i--)
			if (_towers[i].Gone) RemoveBug(i);
		// So that a bug placed during the pause buffs and lights at once.
		UpdateBuffs();
		UpdateLight();
		Ground.UpdateLive(dt);
		Air.UpdateLive(dt);
	}
}
