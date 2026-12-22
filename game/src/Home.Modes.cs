using Godot;
using System.Globalization;

namespace BubbleDefense;

/// <summary>
/// The mode picker: tapping a map opens a sheet with the four modes side by side. A tap on a mode
/// remembers it and starts the match; a tap outside, or Back, closes the sheet. A map with a match
/// waiting (docs/RESUME.md) also offers Continue and Abandon, and asks before a new match replaces it.
/// </summary>
public partial class Home
{
	Control? _modeSheet;
	string _modeMap = "", _modeMapId = "";
	/// <summary>What the sheet is asking to confirm: null, <see cref="AskAbandon"/> or the mode of a new match.</summary>
	string? _modeAsk;
	const string AskAbandon = "abandon";
	/// <summary>Where the map row was scrolled to, so that rebuilding it does not jump back.</summary>
	int _mapScroll;

	void OpenModes(string map, string id, int scroll)
	{
		_mapScroll = scroll;
		ShowModes(map, id);
	}

	void ShowModes(string map, string id, string? ask = null)
	{
		CloseModes();
		(_modeMap, _modeMapId, _modeAsk) = (map, id, ask);
		var run = RunStore.Info(id);
		float cq = _cq;
		string remembered = GameData.ModeById(Save.Mode).Id;

		var sheet = new Control { MouseFilter = MouseFilterEnum.Stop, ZIndex = 90 };
		sheet.SetAnchorsPreset(LayoutPreset.FullRect);
		var dim = new ColorRect { Color = new Color(0.04f, 0.07f, 0.02f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		dim.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) BackFromModes(); };
		sheet.AddChild(dim);

		var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
		center.SetAnchorsPreset(LayoutPreset.FullRect);
		sheet.AddChild(center);

		var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		var psb = new StyleBoxFlat { BgColor = new Color("f6ecd2"), BorderColor = new Color("8a6a3a"), ShadowColor = new Color(0, 0, 0, 0.4f), ShadowSize = 12, ShadowOffset = new Vector2(0, 6) };
		psb.SetBorderWidthAll(Mathf.Max(3, Mathf.RoundToInt(0.3f * cq)));
		psb.SetCornerRadiusAll(Mathf.RoundToInt(1.6f * cq));
		psb.SetContentMarginAll(2.2f * cq);
		panel.AddThemeStyleboxOverride("panel", psb);
		center.AddChild(panel);

		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", Mathf.RoundToInt((run != null ? 1f : 1.4f) * cq));
		panel.AddChild(col);
		var title = Text(map, 2.8f * cq, Ink, true, HorizontalAlignment.Center);
		col.AddChild(title);
		if (run != null && ask != null)
		{
			AskModes(col, run, ask, cq);
			AddChild(sheet);
			_modeSheet = sheet;
			return;
		}
		// With a match waiting the sheet has one more row, so the lines about the map give way to it.
		if (run != null) col.AddChild(ContinueRow(run, cq));
		else
		{
			string tracks = MapData.Load($"res://data/maps/{id}.json").Summary;
			if (tracks != "") col.AddChild(Text(tracks, 1.8f * cq, Ink, true, HorizontalAlignment.Center));
		}
		col.AddChild(Text(run != null ? "Or start a new game" : "Choose a mode", 1.8f * cq, InkSoft, false, HorizontalAlignment.Center));

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", Mathf.RoundToInt(1.5f * cq));
		col.AddChild(row);
		foreach (var mode in GameData.Modes)
			row.AddChild(ModeCard(mode, mode.Id == remembered, run != null, cq));

		var back = SheetButton("Back", new Color("efe0b6"), 12f, cq);
		back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		back.Pressed += CloseModes;
		col.AddChild(back);

		AddChild(sheet);
		_modeSheet = sheet;
	}

	Button SheetButton(string text, Color bg, float width, float cq)
	{
		var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width * cq, 4.4f * cq) };
		button.AddThemeFontOverride("font", _bold);
		button.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(1.9f * cq));
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) button.AddThemeColorOverride(n, Ink);
		var sb = new StyleBoxFlat { BgColor = bg, BorderColor = new Color("8a6a3a") };
		sb.SetBorderWidthAll(3);
		sb.SetCornerRadiusAll(999);
		sb.ContentMarginLeft = sb.ContentMarginRight = 1.6f * cq;
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) button.AddThemeStyleboxOverride(n, sb);
		return button;
	}

	/// <summary>The match waiting on this map: what it is, and the way back into it or out of it.</summary>
	Control ContinueRow(RunInfo run, float cq)
	{
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", Mathf.RoundToInt(1.5f * cq));
		var what = Text($"{run.Mode.Name}, round {run.Round} of {run.Mode.Rounds}\n{run.Lives} {(run.Lives == 1 ? "life" : "lives")}, {run.Hero.Name}",
			1.9f * cq, Ink, true, HorizontalAlignment.Left, VerticalAlignment.Center);
		row.AddChild(what);
		var go = SheetButton("Continue", Gold, 20f, cq);
		go.CustomMinimumSize = new Vector2(20f * cq, 6f * cq);
		go.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(2.4f * cq));
		go.Pressed += () => ContinueRun(run);
		row.AddChild(go);
		var drop = SheetButton("Abandon", new Color("efe0b6"), 13f, cq);
		drop.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		drop.Pressed += () => ShowModes(_modeMap, _modeMapId, AskAbandon);
		row.AddChild(drop);
		return row;
	}

	/// <summary>Losing a match takes a second tap, on a button that says so.</summary>
	void AskModes(VBoxContainer col, RunInfo run, string ask, float cq)
	{
		bool abandon = ask == AskAbandon;
		string question = abandon
			? $"Abandon your {run.Mode.Name} game on round {run.Round}?\nIt cannot be brought back."
			: $"You have a {run.Mode.Name} game on round {run.Round} here.\nStart a new {GameData.ModeById(ask).Name} game and lose it?";
		col.AddChild(Text(question, 2.1f * cq, Ink, true, HorizontalAlignment.Center));
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", Mathf.RoundToInt(3f * cq));
		col.AddChild(row);
		var keep = SheetButton("Keep my game", Gold, 18f, cq);
		keep.Pressed += () => ShowModes(_modeMap, _modeMapId);
		row.AddChild(keep);
		var lose = SheetButton(abandon ? "Abandon it" : "Start new game", new Color("e8825a"), 18f, cq);
		lose.Pressed += () =>
		{
			RunStore.Delete(_modeMapId);
			if (!abandon) { StartMatch(ask); return; }
			CloseModes();
			// The map's badge goes with the game.
			_tileScroll = _mapScroll;
			if (_openScreen != null) BuildScreen(_openScreen, animate: false);
		};
		row.AddChild(lose);
	}

	/// <summary>Back, or a tap outside: from a question to the sheet, from the sheet to the maps.</summary>
	void BackFromModes()
	{
		// A frame later: the Android Back notice arrives while nothing can be added to the screen.
		if (_modeAsk != null) Callable.From(() => ShowModes(_modeMap, _modeMapId)).CallDeferred();
		else CloseModes();
	}

	Button ModeCard(ModeDef mode, bool remembered, bool shorter, float cq)
	{
		var card = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(16f * cq, (shorter ? 17.5f : 21f) * cq) };
		var bg = remembered ? new Color("fff1b8") : new Color("fff8e6");
		var sb = new StyleBoxFlat { BgColor = bg, BorderColor = remembered ? Gold : new Color("b99a62") };
		sb.SetBorderWidthAll(Mathf.Max(3, Mathf.RoundToInt(remembered ? 0.4f * cq : 0.25f * cq)));
		sb.SetCornerRadiusAll(Mathf.RoundToInt(1.3f * cq));
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) card.AddThemeStyleboxOverride(n, sb);

		var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		box.SetAnchorsPreset(LayoutPreset.FullRect);
		box.OffsetLeft = box.OffsetTop = 1.2f * cq;
		box.OffsetRight = box.OffsetBottom = -1.2f * cq;
		box.AddThemeConstantOverride("separation", Mathf.RoundToInt(0.7f * cq));
		card.AddChild(box);
		box.AddChild(Text(mode.Name, 2.6f * cq, Ink, true, HorizontalAlignment.Center));
		box.AddChild(Text($"{mode.Rounds} rounds", 1.9f * cq, Ink, true, HorizontalAlignment.Center));
		box.AddChild(Text($"{mode.Lives} {(mode.Lives == 1 ? "life" : "lives")}", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));
		box.AddChild(Text($"{mode.Coins.ToString("N0", CultureInfo.InvariantCulture)} coins", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));
		box.AddChild(Text($"Costs x{mode.CostMul.ToString("0.##", CultureInfo.InvariantCulture)}", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));

		string id = mode.Id;
		card.Pressed += () =>
		{
			// A match is waiting here: ask before a new one takes its place.
			if (RunStore.Has(_modeMapId)) ShowModes(_modeMap, _modeMapId, id);
			else StartMatch(id);
		};
		return card;
	}

	void CloseModes()
	{
		_modeSheet?.QueueFree();
		_modeSheet = null;
		_modeAsk = null;
	}

	void ContinueRun(RunInfo run)
	{
		// The yard loads the run on the picked map, and "Play again" after it takes the same map and mode.
		Save.Mode = run.Mode.Id;
		Save.Map = run.Map;
		CloseModes();
		Battle.ResumeRequested = true;
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Yard.tscn");
	}

	void StartMatch(string modeId)
	{
		Save.Mode = modeId;
		Save.Map = _modeMapId;
		GameData.SelectMode(modeId);
		CloseModes();
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Yard.tscn");
	}
}
