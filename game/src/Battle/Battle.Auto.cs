using Godot;

namespace BubbleDefense;

/// <summary>
/// Auto-continue: while it is on, the next round is sent the moment a round is cleared, so the
/// player does not have to press the round button every time. It only follows a cleared round:
/// switching it on between rounds waits for the next round to be sent by hand, and an overrun
/// (which starts the run again) never sends a round by itself. The tutorial does not have it.
/// </summary>
public partial class Battle
{
	Button _autoBtn = null!;
	bool _auto;
	/// <summary>A round was cleared this step and has not been followed up yet.</summary>
	bool _roundCleared;

	void BuildAutoButton()
	{
		_autoBtn = TextButton("Auto", 28, SpeedOff, new Color("3a2606"), new Vector2(150, 80));
		_autoBtn.TooltipText = "Send each round as soon as the last one is cleared";
		_autoBtn.Pressed += () =>
		{
			if (_net != null) { Do(new Act { T = "auto", V = _auto ? 0 : 1 }); return; }
			_auto = !_auto;
			Paint(_autoBtn, _auto);
		};
		_hud.AddChild(_autoBtn);
	}

	/// <summary>Beside the round button.</summary>
	void LayoutAutoButton(float bottom)
	{
		_autoBtn.Position = new Vector2(24 + 250 + 16, bottom - 104);
		_autoBtn.Size = new Vector2(150, 80);
	}

	void UpdateAutoButton() => _autoBtn.Visible = !_tutorial && _waveBtn.Visible && _net?.IsHost != false;

	/// <summary>Called every step, after UpdateRoundEnd has had its say.</summary>
	void AutoContinue()
	{
		if (!_roundCleared) return;
		_roundCleared = false;
		SaveRun();
		if (_auto && !_tutorial && !_won && !RoundRunning) SendWave();
	}
}
