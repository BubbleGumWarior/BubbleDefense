using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The Co-op door: host or join a game on the same Wi-Fi, and the lobby where players pick heroes before
/// the match. The network side is in Net/Session.cs.
/// </summary>
public partial class Home
{
	Control? _coopSheet;
	/// <summary>"join", "wait" or "lobby".</summary>
	string _coopView = "";
	string _coopShown = "", _typed = "";
	Session? _session;
	Browser? _browser;
	VBoxContainer? _gameList;
	double _coopNow, _coopClock;

	/// <summary>This player's heroes, the equipped one first: the host picks from these if that one is taken.</summary>
	static string Owned() => string.Join(',', Save.OwnedHeroes.OrderBy(h => h != Save.EquippedHero));

	// ------------------------------------------------------------ the panel behind the door

	void BuildCoopPanel(float pu, float L, float cw)
	{
		var label = Text("Your name", 25f * pu, Ink, true, HorizontalAlignment.Left, VerticalAlignment.Center);
		label.Position = new Vector2(L, 192f * pu);
		label.Size = new Vector2(170f * pu, 62f * pu);
		_panel!.AddChild(label);
		var name = Field(CoopStore.Name, "Name", 26f * pu);
		name.MaxLength = 12;
		name.Position = new Vector2(L + 180f * pu, 192f * pu);
		name.Size = new Vector2(330f * pu, 62f * pu);
		name.TextChanged += text => CoopStore.Name = text;
		_panel.AddChild(name);

		float half = (cw - 21f * pu) / 2f, right = L + half + 21f * pu;
		ActionButton("Host a game", new Vector2(L, 266f * pu), half, 28f, pu, false, HostGame);
		ActionButton("Join a game", new Vector2(right, 266f * pu), half, 28f, pu, false, () => ShowCoop("join"));

		bool rejoin = CoopStore.Game != "", resume = CoopStore.Hosting;
		if (rejoin) ActionButton("Rejoin your match", new Vector2(L, 344f * pu), half, 26f, pu, false, RejoinGame);
		if (resume) ActionButton("Resume hosting", new Vector2(right, 344f * pu), half, 26f, pu, false, ResumeGame);
		if (!rejoin && !resume)
		{
			var note = Text("Everyone needs the same Wi-Fi, or one phone's hotspot, and the same version of the game.", 22f * pu, InkSoft, false, HorizontalAlignment.Center);
			note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			note.Position = new Vector2(L, 346f * pu);
			note.Size = new Vector2(cw, 70f * pu);
			_panel.AddChild(note);
		}
		// Two phones showing the same codes compute the same match.
		ActionButton("Phone check: compare two phones", new Vector2(L + cw / 2f - 230f * pu, 422f * pu), 460f * pu, 21f, pu, false, PlaySync);
	}

	LineEdit Field(string text, string placeholder, float px)
	{
		var field = new LineEdit { Text = text, PlaceholderText = placeholder };
		field.AddThemeFontOverride("font", _bold);
		field.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(px));
		field.AddThemeColorOverride("font_color", Ink);
		field.AddThemeColorOverride("font_placeholder_color", new Color(InkSoft, 0.6f));
		field.AddThemeColorOverride("caret_color", Ink);
		var box = new StyleBoxFlat { BgColor = new Color("fff8e6"), BorderColor = new Color("8a6a3a"), ContentMarginLeft = 16, ContentMarginRight = 16 };
		box.SetBorderWidthAll(3);
		box.SetCornerRadiusAll(14);
		field.AddThemeStyleboxOverride("normal", box);
		return field;
	}

	// ------------------------------------------------------------ starting a session

	void HostGame()
	{
		string hero = Save.EquippedHero;
		_session = Session.Host(this, Save.Map, Save.Mode, Size, hero, Save.EquippedMods(hero), Owned());
		if (_session == null) { Toast("Could not open a game. Is another copy already hosting?"); return; }
		Watch();
		ShowCoop("lobby");
	}

	void JoinGame(string address)
	{
		if (!Net.IsLocal(address)) { Toast("That is not an address on your network."); return; }
		_browser?.Close();
		_browser = null;
		string hero = Save.EquippedHero;
		_session = Session.Join(this, address, Size, hero, Save.EquippedMods(hero), Owned());
		Watch();
		ShowCoop("wait");
	}

	void RejoinGame()
	{
		string hero = Save.EquippedHero;
		_session = Session.Rejoin(this, Size, hero, Save.EquippedMods(hero), Owned());
		if (_session == null) return;
		Watch();
		ShowCoop("wait");
	}

	void ResumeGame()
	{
		_session = Session.Resume(this, Size);
		if (_session == null) { Toast("That match could not be resumed."); return; }
		Watch();
		ShowCoop("wait");
	}

	void Watch()
	{
		_session!.Changed += SessionChanged;
		_session.Started += SessionStarted;
		_session.Ended += SessionEnded;
	}

	void Unwatch()
	{
		if (_session == null) return;
		_session.Changed -= SessionChanged;
		_session.Started -= SessionStarted;
		_session.Ended -= SessionEnded;
	}

	void SessionChanged() => Callable.From(() =>
	{
		if (_session == null || _coopSheet == null) return;
		ShowCoop(_session.Phase == Phase.Lobby ? "lobby" : _coopView);
	}).CallDeferred();

	void SessionStarted()
	{
		Unwatch();
		_session = null;
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Yard.tscn");
	}

	void SessionEnded(string why)
	{
		Unwatch();
		_session = null;
		Callable.From(() =>
		{
			CloseCoop();
			if (_openScreen == "coop") BuildScreen("coop", animate: false);
			Toast(why);
		}).CallDeferred();
	}

	/// <summary>Closes the sheet, leaving whatever game it showed.</summary>
	void CloseCoop()
	{
		Unwatch();
		// Giving up on getting back in keeps the way back for later; walking out of a lobby does not.
		_session?.Close(leaving: _session.Phase == Phase.Lobby);
		_session = null;
		_browser?.Close();
		_browser = null;
		_coopSheet?.QueueFree();
		_coopSheet = null;
		_gameList = null;
		_coopView = _coopShown = "";
	}

	public override void _ExitTree()
	{
		Unwatch();
		_browser?.Close();
	}

	// ------------------------------------------------------------ the sheet

	/// <summary>Everything the sheet shows, so it is only rebuilt when that changes: a rebuild would eat a tap.</summary>
	string CoopState(string view)
	{
		if (view != "lobby" || _session == null) return view + Size;
		var setup = _session.Setup;
		return $"{view}{Size}{setup.Map}{setup.Mode}{_session.MySeat}{_session.Offline}" + string.Join("|", setup.Seats.Select(s => $"{s.Used},{s.Ready},{s.Name},{s.Hero}"));
	}

	void ShowCoop(string view)
	{
		string state = CoopState(view);
		if (_coopSheet != null && state == _coopShown) return;
		_coopSheet?.QueueFree();
		_gameList = null;
		(_coopView, _coopShown) = (view, state);
		float cq = _cq;

		var sheet = new Control { MouseFilter = MouseFilterEnum.Stop, ZIndex = 90 };
		sheet.SetAnchorsPreset(LayoutPreset.FullRect);
		var dim = new ColorRect { Color = new Color(0.04f, 0.07f, 0.02f, 0.72f), MouseFilter = MouseFilterEnum.Stop };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		sheet.AddChild(dim);
		var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
		center.SetAnchorsPreset(LayoutPreset.FullRect);
		sheet.AddChild(center);
		var panel = new PanelContainer { CustomMinimumSize = new Vector2(84f * cq, 0) };
		var box = new StyleBoxFlat { BgColor = new Color("f6ecd2"), BorderColor = new Color("8a6a3a"), ShadowColor = new Color(0, 0, 0, 0.4f), ShadowSize = 12 };
		box.SetBorderWidthAll(Mathf.Max(3, Mathf.RoundToInt(0.3f * cq)));
		box.SetCornerRadiusAll(Mathf.RoundToInt(1.6f * cq));
		box.SetContentMarginAll(1.8f * cq);
		panel.AddThemeStyleboxOverride("panel", box);
		center.AddChild(panel);
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", Mathf.RoundToInt(1.1f * cq));
		panel.AddChild(col);
		AddChild(sheet);
		_coopSheet = sheet;

		if (view == "join") FillJoin(col, cq);
		else if (view == "lobby" && _session != null) FillLobby(col, cq);
		else FillWait(col, cq);
	}

	Button SheetButton(string text, string color, float width, float height, float px, Action pressed)
	{
		var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, height) };
		button.AddThemeFontOverride("font", _bold);
		button.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(px));
		var bg = new Color(color);
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_disabled_color" }) button.AddThemeColorOverride(n, Ink);
		var box = new StyleBoxFlat { BgColor = bg, BorderColor = bg.Darkened(0.35f), ContentMarginLeft = 14, ContentMarginRight = 14 };
		box.SetBorderWidthAll(3);
		box.SetCornerRadiusAll(16);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus", "disabled" }) button.AddThemeStyleboxOverride(n, box);
		button.Pressed += pressed;
		return button;
	}

	static HBoxContainer Line(VBoxContainer col, float gap)
	{
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", Mathf.RoundToInt(gap));
		col.AddChild(row);
		return row;
	}

	void FillWait(VBoxContainer col, float cq)
	{
		col.AddChild(Text(_session is { Offline: true } ? "Looking for your match…" : "Connecting…", 2.8f * cq, Ink, true, HorizontalAlignment.Center));
		col.AddChild(Text("The host must have the game open, on the same Wi-Fi.", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));
		var row = Line(col, 1.5f * cq);
		row.AddChild(SheetButton("Cancel", "efe0b6", 16f * cq, 4.6f * cq, 2f * cq, CloseCoop));
		if (_session is { Offline: true })
			row.AddChild(SheetButton("Give up the match", "e8825a", 20f * cq, 4.6f * cq, 2f * cq, () =>
			{
				CloseCoop();
				CoopStore.Forget();
				if (_openScreen == "coop") BuildScreen("coop", animate: false);
			}));
	}

	// ------------------------------------------------------------ finding a game

	void FillJoin(VBoxContainer col, float cq)
	{
		_browser ??= new Browser();
		col.AddChild(Text("Join a game", 2.8f * cq, Ink, true, HorizontalAlignment.Center));
		col.AddChild(Text(_browser.Listening ? "Games on this Wi-Fi show up here." : "This device cannot listen for games. Type the host's address.", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));
		_gameList = new VBoxContainer { CustomMinimumSize = new Vector2(0, 13f * cq) };
		_gameList.AddThemeConstantOverride("separation", Mathf.RoundToInt(0.8f * cq));
		col.AddChild(_gameList);
		_listShown = "?";
		RefreshGames();

		var row = Line(col, 1.2f * cq);
		row.AddChild(Text("Not listed?", 1.8f * cq, Ink, true));
		var field = Field(_typed, "Host's address, such as 192.168.1.5", 1.8f * cq);
		field.CustomMinimumSize = new Vector2(34f * cq, 4.4f * cq);
		field.TextChanged += text => _typed = text;
		field.TextSubmitted += text => JoinGame(text.Trim());
		row.AddChild(field);
		row.AddChild(SheetButton("Join", "ffc83d", 10f * cq, 4.4f * cq, 2f * cq, () => JoinGame(_typed.Trim())));
		Line(col, 0).AddChild(SheetButton("Back", "efe0b6", 14f * cq, 4.4f * cq, 1.9f * cq, CloseCoop));
	}

	string _listShown = "";

	void RefreshGames()
	{
		if (_gameList == null || _browser == null) return;
		var games = _browser.Games.OrderBy(g => g.Value.Address).ToList();
		string state = string.Join("|", games.Select(g => $"{g.Key},{g.Value.Players},{g.Value.Started},{g.Value.Map},{g.Value.Mode}"));
		if (state == _listShown) return;
		_listShown = state;
		foreach (var child in _gameList.GetChildren()) child.QueueFree();
		float cq = _cq;
		if (games.Count == 0)
			_gameList.AddChild(Text("Looking…", 2f * cq, InkSoft, false, HorizontalAlignment.Center));
		foreach (var (_, game) in games.Take(3))
		{
			var row = Line(_gameList, 1.5f * cq);
			var what = Text($"{game.Name}'s game  ·  {MapName(game.Map)}  ·  {GameData.ModeById(game.Mode).Name}  ·  {game.Players} of {Net.MaxSeats}", 2f * cq, Ink, true);
			what.CustomMinimumSize = new Vector2(52f * cq, 0);
			row.AddChild(what);
			bool open = !game.Started && game.Players < Net.MaxSeats;
			string address = game.Address;
			var join = SheetButton(open ? "Join" : game.Started ? "Playing" : "Full", open ? "ffc83d" : "e4d4aa", 12f * cq, 3.9f * cq, 1.9f * cq, () => JoinGame(address));
			join.Disabled = !open;
			row.AddChild(join);
		}
	}

	static string MapName(string id) => Screens["maps"].Tiles!.FirstOrDefault(t => t.Map == id)?.Name ?? id;

	// ------------------------------------------------------------ the lobby

	void FillLobby(VBoxContainer col, float cq)
	{
		var net = _session!;
		var setup = net.Setup;
		var mine = setup.Seats[net.MySeat];
		col.AddChild(Text(net.IsHost ? "Your game" : $"{setup.Seats[0].Name}'s game", 2.8f * cq, Ink, true, HorizontalAlignment.Center));
		if (net.IsHost)
		{
			var addresses = Net.LocalAddresses();
			col.AddChild(Text(addresses.Count == 0 ? "Not on a network. Turn on Wi-Fi or a hotspot." : $"Others tap Join a game. If it is not listed, they type {addresses[0]}", 1.6f * cq, InkSoft, false, HorizontalAlignment.Center));
		}
		if (net.Offline) col.AddChild(Text("Lost the connection. Reconnecting…", 1.8f * cq, new Color("a03018"), true, HorizontalAlignment.Center));

		// The map and mode: the host steps through them, everyone else reads them.
		var match = Line(col, 1.2f * cq);
		void Choice(string text, Action<int> step)
		{
			if (net.IsHost) match.AddChild(SheetButton("<", "efe0b6", 4.4f * cq, 4.2f * cq, 2.2f * cq, () => step(-1)));
			var label = Text(text, 2.2f * cq, Ink, true, HorizontalAlignment.Center, VerticalAlignment.Center);
			label.CustomMinimumSize = new Vector2(22f * cq, 4.2f * cq);
			match.AddChild(label);
			if (net.IsHost) match.AddChild(SheetButton(">", "efe0b6", 4.4f * cq, 4.2f * cq, 2.2f * cq, () => step(1)));
		}
		Choice(MapName(setup.Map), by => ChangeMatch(by, 0));
		Choice($"{GameData.ModeById(setup.Mode).Name}  ·  {GameData.ModeById(setup.Mode).Rounds} rounds", by => ChangeMatch(0, by));

		var seats = Line(col, 1.2f * cq);
		for (int i = 0; i < Net.MaxSeats; i++) seats.AddChild(SeatCard(setup.Seats[i], i, i == net.MySeat, cq));

		col.AddChild(Text(mine.Hero == "" ? "All your heroes are taken: you play without one." : "Your hero", 1.7f * cq, InkSoft, false, HorizontalAlignment.Center));
		var heroes = Line(col, 0.8f * cq);
		var owned = Save.OwnedHeroes;
		foreach (var hero in GameData.Heroes.Where(h => owned.Contains(h.Id)))
		{
			bool picked = mine.Hero == hero.Id;
			bool taken = !picked && setup.Seats.Any(s => s.Used && s.Hero == hero.Id);
			string id = hero.Id;
			var button = SheetButton(taken ? $"{hero.Name}\ntaken" : hero.Name, picked ? "9ed36a" : "fff8e6", 11.5f * cq, 5.4f * cq, 1.6f * cq,
				() => net.Pick(id, Save.EquippedMods(id), mine.Ready));
			button.Disabled = taken;
			if (taken) button.Modulate = new Color(1, 1, 1, 0.45f);
			heroes.AddChild(button);
		}

		var row = Line(col, 2f * cq);
		row.AddChild(SheetButton("Leave", "efe0b6", 15f * cq, 5f * cq, 2.1f * cq, CloseCoop));
		if (net.IsHost)
		{
			bool alone = setup.Seats.Count(s => s.Used) < 2;
			var start = SheetButton(net.CanStart ? alone ? "Start alone" : "Start" : "Waiting for everyone", "ffc83d", 24f * cq, 5f * cq, 2.3f * cq, net.Start);
			start.Disabled = !net.CanStart;
			if (!net.CanStart) start.Modulate = new Color(1, 1, 1, 0.55f);
			row.AddChild(start);
		}
		else
		{
			string hero = mine.Hero;
			row.AddChild(SheetButton(mine.Ready ? "Ready! Waiting for the host" : "Ready", mine.Ready ? "9ed36a" : "ffc83d", 30f * cq, 5f * cq, 2.3f * cq,
				() => net.Pick(hero, hero == "" ? Array.Empty<string>() : Save.EquippedMods(hero), !mine.Ready)));
		}
	}

	void ChangeMatch(int map, int mode)
	{
		var setup = _session!.Setup;
		var maps = Screens["maps"].Tiles!.Select(t => t.Map!).ToList();
		var modes = GameData.Modes.Select(m => m.Id).ToList();
		string To(List<string> list, string now, int by) => list[(list.IndexOf(now) + by + list.Count) % list.Count];
		_session.Choose(To(maps, setup.Map, map), To(modes, setup.Mode, mode));
	}

	Control SeatCard(SeatInfo seat, int index, bool mine, float cq)
	{
		var color = Net.SeatColors[index];
		var card = new PanelContainer { CustomMinimumSize = new Vector2(18f * cq, 11f * cq) };
		var box = new StyleBoxFlat { BgColor = seat.Used ? new Color("fff8e6") : new Color("ece0bd"), BorderColor = seat.Used ? color : new Color("cbb787") };
		box.SetBorderWidthAll(Mathf.RoundToInt((mine ? 0.55f : 0.35f) * cq));
		box.SetCornerRadiusAll(Mathf.RoundToInt(1.2f * cq));
		box.SetContentMarginAll(0.8f * cq);
		card.AddThemeStyleboxOverride("panel", box);
		var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		card.AddChild(col);
		var mark = new Painter(c => Net.DrawSeat(c, index, new Vector2(8.2f * cq, 1.3f * cq), 1f * cq, seat.Used ? color : new Color("cbb787")));
		var holder = new Control { CustomMinimumSize = new Vector2(0, 2.6f * cq) };
		holder.AddChild(mark);
		col.AddChild(holder);
		col.AddChild(Text(seat.Used ? seat.Name + (mine ? " (you)" : "") : "Open", 1.9f * cq, seat.Used ? Ink : InkSoft, true, HorizontalAlignment.Center));
		if (!seat.Used) return card;
		col.AddChild(Text(seat.Hero == "" ? "No hero" : GameData.HeroById(seat.Hero).Name, 1.6f * cq, InkSoft, false, HorizontalAlignment.Center));
		col.AddChild(Text(index == 0 ? "Host" : seat.Ready ? "Ready" : "Choosing…", 1.6f * cq, seat.Ready ? new Color("3f7a20") : InkSoft, true, HorizontalAlignment.Center));
		return card;
	}

	// ------------------------------------------------------------ every frame, and test runs

	public override void _Process(double delta)
	{
		_coopNow += delta;
		if (_coopView == "join" && _browser != null)
		{
			_browser.Poll(_coopNow);
			if ((_coopClock += delta) > 0.5)
			{
				_coopClock = 0;
				RefreshGames();
			}
		}
		if (_testPlayers > 0) RunCoopTest();
	}

	int _testPlayers;

	/// <summary>
	/// Dev only, for testing with several copies on one computer: `--coop=host --players=3`, `--coop=join
	/// --address=127.0.0.1`, `--coop=rejoin` or `--coop=resume`, each with its own `--profile=name`.
	/// </summary>
	void CoopTestHook()
	{
		if (Net.Arg("--coop") is not { } what) return;
		_testPlayers = int.TryParse(Net.Arg("--players"), out var n) ? n : 1;
		Callable.From(() =>
		{
			if (what == "host")
			{
				HostGame();
				if (_session != null) _session.Choose(Net.Arg("--map") ?? "meadow-loop", Net.Arg("--mode") ?? "medium");
			}
			else if (what == "join") JoinGame(Net.Arg("--address") ?? "127.0.0.1");
			else if (what == "rejoin") RejoinGame();
			else if (what == "resume") ResumeGame();
		}).CallDeferred();
	}

	void RunCoopTest()
	{
		if (_session is not { Phase: Phase.Lobby } net) return;
		var mine = net.Setup.Seats[net.MySeat];
		if (!net.IsHost && !mine.Ready) net.Pick(mine.Hero, Array.Empty<string>(), true);
		if (net.IsHost && net.CanStart && net.Setup.Seats.Count(s => s.Used) >= _testPlayers) net.Start();
	}
}
