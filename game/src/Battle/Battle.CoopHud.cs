using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// What co-op adds to the screen: who is playing and what they hold, giving coins, each bug's owner,
/// and what to do when a phone drops.
/// </summary>
public partial class Battle
{
	/// <summary>Further behind than this many ticks, a phone shows how far it has caught up.</summary>
	const int CatchUpFrom = 600;

	readonly List<(Button chip, Painter mark, Seat seat)> _chips = new();
	PanelContainer _banner = null!;
	Label _bannerText = null!;
	Button _carryOn = null!, _bannerLeave = null!;
	PanelContainer? _giveBox, _leaveBox;
	Seat? _giveTo;
	readonly List<(Button button, int amount)> _gives = new();
	Control _catchUp = null!;
	Label _catchUpText = null!;
	long _catchUpStart = -1;

	static readonly Color Dark = new(0.094f, 0.133f, 0.055f, 0.9f);

	void BuildCoopHud()
	{
		foreach (var seat in _seats)
		{
			if (seat == null) continue;
			var chip = new Button { FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, ClipText = true };
			chip.AddThemeFontOverride("font", _bold);
			chip.AddThemeFontSizeOverride("font_size", 20);
			foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) chip.AddThemeColorOverride(n, Cream);
			var box = Box(Dark, Net.SeatColors[seat.Index], 3, 16);
			box.ContentMarginLeft = 46f;
			box.ContentMarginRight = 8f;
			foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) chip.AddThemeStyleboxOverride(n, box);
			var s = seat;
			chip.Pressed += () => ShowGive(s);
			var mark = new Painter(c =>
			{
				Net.DrawSeat(c, s.Index, new Vector2(24, 25), 10f, Net.SeatColors[s.Index]);
				if (s is { Ready: true, Left: false }) c.DrawCircle(new Vector2(Area.ChipWidth - 16, 25), 7f, new Color("8fe060"));
			});
			chip.AddChild(mark);
			chip.Position = new Vector2(20, Area.ChipTop + _chips.Count * Area.ChipStep);
			chip.Size = new Vector2(Area.ChipWidth, 50);
			_hud.AddChild(chip);
			_chips.Add((chip, mark, seat));
		}

		_banner = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false };
		_banner.AddThemeStyleboxOverride("panel", Box(new Color(0.23f, 0.14f, 0.06f, 0.95f), new Color("e6c277"), 3, 28, 28f));
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 22);
		_banner.AddChild(row);
		_bannerText = Words("", 26, new Color("fff6d8"));
		row.AddChild(_bannerText);
		_carryOn = TextButton("Carry on", 24, new Color("ffc83d"), new Color("3a2606"), new Vector2(160, 60));
		_carryOn.Pressed += () => _net!.CarryOn();
		row.AddChild(_carryOn);
		_bannerLeave = TextButton("Leave", 24, new Color("efe0b6"), new Color("3a2606"), new Vector2(150, 60));
		_bannerLeave.Pressed += Leave;
		row.AddChild(_bannerLeave);
		_hud.AddChild(_banner);

		var cover = new ColorRect { Color = new Color(0.07f, 0.11f, 0.04f, 0.92f), MouseFilter = MouseFilterEnum.Stop, Visible = false };
		cover.SetAnchorsPreset(LayoutPreset.FullRect);
		var center = new CenterContainer();
		center.SetAnchorsPreset(LayoutPreset.FullRect);
		cover.AddChild(center);
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 24);
		center.AddChild(col);
		_catchUpText = Words("", 40, Cream);
		col.AddChild(_catchUpText);
		var give_up = TextButton("Leave", 26, new Color("efe0b6"), new Color("3a2606"), new Vector2(220, 72));
		give_up.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		give_up.Pressed += Leave;
		col.AddChild(give_up);
		AddChild(_catchUp = cover);
	}

	void UpdateCoopHud()
	{
		var net = _net!;
		foreach (var (chip, mark, seat) in _chips)
		{
			chip.Text = seat.Left ? $"{seat.Name} left" : seat.Away ? $"{seat.Name}  away" : $"{seat.Name}  {seat.Coins}";
			chip.Modulate = new Color(1, 1, 1, seat.Left || seat.Away ? 0.55f : 1f);
			mark.QueueRedraw();
		}

		if (net.IsHost && _timePack && _fastBtn.GetMeta("on", false).AsBool() != (net.Speed == 2))
		{
			_fastBtn.SetMeta("on", net.Speed == 2);
			Paint(_fastBtn, net.Speed == 2);
		}

		foreach (var (button, amount) in _gives)
			button.Disabled = net.Offline || Me.Coins < Math.Max(1, amount);
		if (_giveTo is { Left: true }) CloseGive();

		long behind = net.End - _tick;
		if (behind <= (_catchUpStart < 0 ? CatchUpFrom : 30)) _catchUpStart = -1;
		else if (_catchUpStart < 0) _catchUpStart = _tick;
		_catchUp.Visible = _catchUpStart >= 0;
		if (_catchUp.Visible)
			_catchUpText.Text = $"Catching up… {100 * (_tick - _catchUpStart) / Math.Max(1, net.End - _catchUpStart)}%";

		bool carry = false, leave = false;
		string text = "";
		if (net.Phase == Phase.Over) { if (!_won) (text, leave) = (net.Why, true); }
		else if (net.Offline) (text, leave) = ("Lost the connection. Waiting for the host…", true);
		else if (net.OutOfStep) (text, leave) = ("The phones no longer agree about this match. Start a new one.", true);
		else if (net.WaitingFor != "") (text, carry) = ($"Waiting for {net.WaitingFor}… {net.WaitLeft} s", net.IsHost);
		else if (_held && !net.IsHost) text = "The host paused the match";
		_banner.Visible = text != "";
		if (!_banner.Visible) return;
		_bannerText.Text = text;
		_carryOn.Visible = carry;
		_bannerLeave.Visible = leave;
		_banner.ResetSize();
		_banner.Position = new Vector2((Size.X - StripWidth - _banner.Size.X) / 2f, 150);
	}

	/// <summary>The round button asks each player, and the round starts when all have answered.</summary>
	void ShowReady(bool running)
	{
		_waveBtn.Modulate = new Color(1, 1, 1, running ? 0.55f : 1f);
		if (running) return;
		var here = _seats.Where(s => s is { Left: false, Away: false }).ToList();
		int ready = here.Count(s => s!.Ready);
		if (here.Count > 1) _waveBtn.Text = Me.Ready ? $"Ready!  {ready}/{here.Count}" : $"Round {_wave + 1}?  {ready}/{here.Count}";
		if (Me.Ready) _waveBtn.Modulate = new Color(0.72f, 1f, 0.55f);
	}

	// ------------------------------------------------------------ giving

	void ShowGive(Seat to)
	{
		bool same = _giveTo == to;
		CloseGive();
		if (same || to == Me || to.Left) return;
		_giveTo = to;
		var box = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		box.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), new Color("8a6a3a"), 4, 22, 20f));
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 10);
		box.AddChild(col);
		col.AddChild(Words($"Give {to.Name} coins", 26, Ink));
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 12);
		col.AddChild(row);
		foreach (var (label, amount) in new[] { ("50", 50), ("100", 100), ("500", 500), ("All", -1) })
		{
			var button = TextButton(label, 26, new Color("ffc83d"), new Color("3a2606"), new Vector2(92, 66));
			button.Pressed += () => Do(new Act { T = "give", I = to.Index, V = amount });
			row.AddChild(button);
			_gives.Add((button, amount));
		}
		var close = TextButton("Close", 24, new Color("efe0b6"), new Color("3a2606"), new Vector2(100, 66));
		close.Pressed += CloseGive;
		row.AddChild(close);
		_hud.AddChild(box);
		var chip = _chips.First(c => c.seat == to).chip;
		box.Position = new Vector2(20 + Area.ChipWidth + 12, chip.Position.Y);
		_giveBox = box;
	}

	void CloseGive()
	{
		_giveBox?.QueueFree();
		_giveBox = null;
		_giveTo = null;
		_gives.Clear();
	}

	// ------------------------------------------------------------ owners

	/// <summary>Each bug's name in its owner's colour, with the owner's shape, when there is more than one.</summary>
	void DrawOwners(CanvasItem c)
	{
		if (_net == null || _players < 2) return;
		const int size = 19;
		foreach (var t in _towers)
		{
			if (t.Selling) continue;
			var color = Net.SeatColors[t.SeatNo];
			float width = _bold.GetStringSize(t.Def.Name, HorizontalAlignment.Left, -1, size).X;
			var at = t.Position + new Vector2(-(width + 18) / 2f, t.Def.Footprint + 15);
			// A bug at the edge of the map keeps its whole name on it.
			at.X = Mathf.Clamp(at.X, 4f, MapData.Width - width - 22f);
			if (at.Y > MapData.Height - 4) at.Y = t.Position.Y - t.Def.Footprint - 6;
			Net.DrawSeat(c, t.SeatNo, at + new Vector2(6, -6), 6f, color);
			c.DrawStringOutline(_bold, at + new Vector2(18, 0), t.Def.Name, HorizontalAlignment.Left, -1, size, 7, new Color(0.1f, 0.07f, 0.02f, 0.95f));
			c.DrawString(_bold, at + new Vector2(18, 0), t.Def.Name, HorizontalAlignment.Left, -1, size, color);
		}
	}

	/// <summary>Someone else's bug: what it is and how it is doing, with nothing to buy or sell.</summary>
	void FillTheirCard(VBoxContainer col, Tower tower)
	{
		var head = new HBoxContainer();
		head.AddThemeConstantOverride("separation", 24);
		col.AddChild(head);
		var name = Words($"{_seats[tower.SeatNo]?.Name}'s {tower.Def.Name}", 28, Ink);
		name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		name.HorizontalAlignment = HorizontalAlignment.Left;
		head.AddChild(name);
		head.AddChild(_cardPops = Words(CardPops(tower), 22, Ink));
		var upgrades = string.Join("\n", Enumerable.Range(0, tower.Def.Paths.Count).Where(p => tower.Tiers[p] > 0)
			.Select(p => $"{tower.Def.Paths[p].Name}: {tower.Def.Paths[p].Tiers[tower.Tiers[p] - 1].Name} ({tower.Tiers[p]})"));
		var line = Words(upgrades == "" ? "No upgrades yet" : upgrades, 20, Ink);
		line.HorizontalAlignment = HorizontalAlignment.Left;
		col.AddChild(line);
	}

	// ------------------------------------------------------------ leaving

	/// <summary>Leaving cannot be taken back, so it is asked about first.</summary>
	void AskLeave()
	{
		// Nothing is given up by walking away from a match that is over, or one this phone has lost.
		if (_won || _net!.Phase == Phase.Over || _net.Offline) { Leave(); return; }
		if (_leaveBox != null) return;
		var box = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		box.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), new Color("8a6a3a"), 5, 28, 36f));
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 18);
		box.AddChild(col);
		col.AddChild(Words("Leave the match?", 40, Ink));
		col.AddChild(Words(_net.IsHost ? "You are the host, so this ends the game for everyone."
			: "Your bugs stay, and your coins are shared among the others. You cannot come back.", 26, Ink));
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 28);
		col.AddChild(row);
		var stay = TextButton("Stay", 30, new Color("ffc83d"), new Color("3a2606"), new Vector2(240, 80));
		stay.Pressed += () => CloseCoopPopup();
		row.AddChild(stay);
		var go = TextButton("Leave", 30, new Color("e8825a"), new Color("2b1006"), new Vector2(240, 80));
		go.Pressed += Leave;
		row.AddChild(go);
		_hud.AddChild(box);
		box.ResetSize();
		box.Position = new Vector2((Size.X - StripWidth - box.Size.X) / 2f, (Size.Y - box.Size.Y) / 2f);
		_leaveBox = box;
	}

	/// <summary>Closes the topmost co-op popup, and says whether there was one.</summary>
	bool CloseCoopPopup()
	{
		if (_leaveBox != null)
		{
			_leaveBox.QueueFree();
			_leaveBox = null;
			return true;
		}
		if (_giveBox == null) return false;
		CloseGive();
		return true;
	}

	public override void _ExitTree()
	{
		if (_net != null) DisplayServer.ScreenSetKeepOn(false);
	}
}
