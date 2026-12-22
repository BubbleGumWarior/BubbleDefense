using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Home hub: one garden scene whose objects are the doors (ants' map, bar, bud, bee).
/// The stage is authored in the 1870x841 image space and scaled to fit the screen.
/// Sub-screens open on a twig-framed paper panel.
/// </summary>
public partial class Home : Control
{
	const float ImgW = 1870f, ImgH = 841f;
	const float PanelAspect = 1207f / 660f;

	static readonly Color Ink = new("3a2a14");
	static readonly Color InkSoft = new("6a5232");
	static readonly Color Cream = new("fff6e4");
	static readonly Color Gold = new("ffc83d");

	record TileDef(string Name, string Sub, string Badge, string Art, bool Locked, string? Map = null, string? Hero = null);
	record CardDef(string Name, string Note);
	record ScreenDef(string Title, string Intro, TileDef[]? Tiles, CardDef[]? Cards, string? Action);
	/// <param name="At">Where the hero is in the painting, as a share of its width and height.</param>
	record BannerDef(string File, string Name, string Sub, Vector2 At);

	// One painting per hero, so a new hero never means repainting a group shot. Only the files that
	// exist in assets/art/banners are shown, in this order.
	static readonly BannerDef[] Banners =
	{
		new("honey", "Honey", "Worker Bee \u00b7 Common", new(0.72f, 0.43f)),
		new("stag", "Captain Stag", "Stag Beetle \u00b7 Rare", new(0.70f, 0.45f)),
		new("luna", "Luna", "Moth \u00b7 Epic", new(0.70f, 0.45f)),
		new("vex", "Vex", "Scorpion \u00b7 Epic", new(0.715f, 0.46f)),
		new("brewster", "Brewster", "Rhino Beetle \u00b7 Rare", new(0.70f, 0.45f)),
		new("queen", "Queen Bee", "Queen \u00b7 Legendary", new(0.73f, 0.48f)),
		new("monarch", "Monarch", "Butterfly \u00b7 Legendary", new(0.70f, 0.47f)),
		new("silk", "Silk", "Garden Spider \u00b7 Rare", new(0.62f, 0.48f)),
		new("rolo", "Rolo", "Dung Beetle \u00b7 Rare", new(0.70f, 0.42f)),
		new("dot", "Dot", "Ladybug \u00b7 Epic", new(0.66f, 0.46f)),
	};
	int _bannerIndex, _tileScroll;

	Font _font = null!;
	FontVariation _bold = null!;
	Control _stage = null!, _world = null!, _hud = null!, _screenLayer = null!;
	TextureRect? _panel;
	Button _gearBtn = null!, _nectarBtn = null!, _dailyBtn = null!;
	Label _nectarLabel = null!, _plusLabel = null!, _dailyLabel = null!;
	TextureRect _dropIcon = null!, _gearIcon = null!;
	Panel _plusDot = null!, _dailyDot = null!;
	Panel _unlockPill = null!, _unlockFill = null!;
	Label _unlockTitle = null!, _unlockCount = null!;
	TowerDef? _nextBug;
	PanelContainer _toastPanel = null!;
	Label _toastLabel = null!;
	Tween? _toastTween;
	readonly List<(Button btn, Label lbl, Vector2 center, float topY)> _tags = new();

	string? _openScreen;
	Vector2 _openOrigin;
	float _cq = 10f;
	// Static so they survive leaving for a match and coming back (there is no save data yet).
	static int _nectar = 1240;
	static bool _claimed;
	bool _reduceMotion;

	static readonly Dictionary<string, ScreenDef> Screens = new()
	{
		["maps"] = new("Maps", "Swipe to browse every map. Tap one to choose a mode and a hero.", new[]
		{
			new TileDef("Meadow Loop", "Lawn \u00b7 winding track", "Play now", "6fae3a", false, "meadow-loop"),
			new TileDef("Dandelion Dash", "Lawn \u00b7 winding track", "Play now", "6fae3a", false, "dandelion-dash"),
			new TileDef("Sprinkler Bend", "Lawn \u00b7 winding track", "Play now", "6fae3a", false, "sprinkler-bend"),
			new TileDef("Hedgerow Maze", "Hedge \u00b7 long track", "Play now", "3f8a55", false, "hedgerow-maze"),
			new TileDef("Thorn Spiral", "Hedge \u00b7 long track", "Play now", "3f8a55", false, "thorn-spiral"),
			new TileDef("Lily Pad Run", "Pond \u00b7 2 tracks", "Play now", "3f9a96", false, "lily-pad-run"),
			new TileDef("Reed Crossing", "Pond \u00b7 3 tracks", "Play now", "3f9a96", false, "reed-crossing"),
			new TileDef("Rotten Row", "Compost \u00b7 6 tracks", "Play now", "8a6a3e", false, "rotten-row"),
		}, null, null),
		// Its buttons are built in Home.Coop.cs. The design is in docs/MULTIPLAYER.md.
		["coop"] = new("Co-op", "Up to four players in one garden, on the same Wi-Fi.", null, null, null),
		// Its tiles and intro are built from the hero data and the save.
		["heroes"] = new("Heroes", "", null, null, null),
		// Reached from Heroes: the equipped hero's mods.
		["mods"] = new("Mods", "", null, null, null),
		["bar"] = new("Bar", "Insects drink nectar shots here. Each drink is a Nectar pack.", null, new[]
		{
			new CardDef("Single shot", "[Nectar amount] \u00b7 [price]"),
			new CardDef("Flight of three", "[Nectar amount] \u00b7 [price]"),
			new CardDef("Bottle", "[Nectar amount] \u00b7 [price]"),
			new CardDef("Barrel", "[Nectar amount] \u00b7 [price]"),
			new CardDef("Keg", "[Nectar amount] \u00b7 [price]"),
			new CardDef("Remove ads", "[price] \u00b7 one time"),
			new CardDef("Free shot", "Watch a short ad, get a little Nectar"),
		}, "Get all heroes\nFree in the demo"),
		["bloom"] = new("Bloom", "Open the bud to meet a new hero. Price, odds and pity are always shown here.", null, new[]
		{
			new CardDef("Pull once", "100 Nectar"),
			new CardDef("Pull ten", "900 Nectar"),
			new CardDef("Pity", "Epic or better in 38 pulls \u00b7 Legendary in 138 pulls (demo)"),
			new CardDef("Rates", "Common 70% \u00b7 Rare 26% \u00b7 Epic 3% \u00b7 Legendary 1% (placeholder)"),
		}, null),
		["settings"] = new("Settings", "The plain gear, always in the same corner.", null, new[]
		{
			new CardDef("Sound and music", "Volume and mute"),
			new CardDef("Vibration", "On or off"),
			new CardDef("Language", "English"),
			new CardDef("Odds and rates", "Same table as Bloom"),
			new CardDef("Privacy and ads", "Choices and policies"),
			new CardDef("Restore purchases", "Remove ads and Nectar history"),
		}, "Replay tutorial"),
		["daily"] = new("Daily reward", "A small thank you for coming back. Closes with one tap.", null, new[]
		{
			new CardDef("Today", "50 Nectar (demo value)"),
		}, "Claim 50 Nectar"),
	};

	/// <summary>A line to show on arriving, such as that the match just left was saved.</summary>
	public static string? ArrivalNote;

	/// <summary>`--synctest` runs the phone check once, not again on the way back.</summary>
	static bool _syncArgUsed;

	void PlaySync()
	{
		Battle.SyncRequested = true;
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Yard.tscn");
	}

	public override void _Ready()
	{
		if (!_syncArgUsed && OS.GetCmdlineUserArgs().Contains("--synctest"))
		{
			_syncArgUsed = true;
			PlaySync();
			return;
		}
		// A first launch goes straight into the tutorial. Dev hooks (any user argument) stay on Home.
		if (!Save.TutorialDone && OS.GetCmdlineUserArgs().Length == 0)
		{
			PlayTutorial();
			return;
		}

		_font = GD.Load<Font>("res://assets/fonts/Fredoka.ttf");
		_bold = new FontVariation { BaseFont = _font, VariationEmbolden = 0.35f };
		Theme = new Theme { DefaultFont = _font };
		SetProcessUnhandledInput(false);
		Quality.Load();

		BuildStage();
		BuildHud();
		_screenLayer = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		_screenLayer.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_screenLayer);
		BuildToast();

		Resized += Relayout;
		Relayout();
		if (ArrivalNote is { } note)
		{
			ArrivalNote = null;
			// The toast is placed by the screen's size, which is known next frame.
			Callable.From(() => Toast(note)).CallDeferred();
		}
		CoopTestHook();
		DevScreenshotHook();
	}

	/// <summary>
	/// Dev only: `godot --path game -- --open=maps --shot=out.png` opens a screen, saves a screenshot and quits.
	/// Each `--tap=x,y` taps the screen there first, in order.
	/// </summary>
	void DevScreenshotHook()
	{
		string? shot = null, open = null;
		var taps = new List<Vector2>();
		foreach (var a in OS.GetCmdlineUserArgs())
		{
			if (a.StartsWith("--shot=")) shot = a.Substring(7);
			else if (a.StartsWith("--open=")) open = a.Substring(7);
			else if (a.StartsWith("--tap=")) taps.Add(new Vector2(a.Substring(6).Split(',')[0].ToFloat(), a.Substring(6).Split(',')[1].ToFloat()));
		}
		if (shot == null) return;
		var timer = GetTree().CreateTimer(0.4f);
		timer.Timeout += async () =>
		{
			if (open != null && Screens.ContainsKey(open)) Open(open, Size / 2f);
			async System.Threading.Tasks.Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
			await Wait(0.6);
			foreach (var at in taps)
				foreach (bool down in new[] { true, false })
				{
					GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at }, true);
					await Wait(0.3);
				}
			await Wait(0.6);
			GetViewport().GetTexture().GetImage().SavePng(shot);
			GetTree().Quit();
		};
	}

	void PlayTutorial()
	{
		Battle.TutorialRequested = true;
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Yard.tscn");
	}

	public override void _Notification(int what)
	{
		// 1007 = NOTIFICATION_WM_GO_BACK_REQUEST (Android Back button / gesture)
		if (what == 1007)
		{
			if (_coopSheet != null) CloseCoop();
			else if (_modeSheet != null) BackFromModes();
			else if (_openScreen == "mods") SwitchScreen("heroes");
			else if (_openScreen != null) CloseScreen();
			else GetTree().Quit();
		}
	}

	// ---------------------------------------------------------------- stage

	void BuildStage()
	{
		_stage = new Control { Size = new Vector2(ImgW, ImgH), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_stage);

		_world = new Control { Size = new Vector2(ImgW, ImgH), MouseFilter = MouseFilterEnum.Ignore };
		_stage.AddChild(_world);

		var bg = new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/art/home.jpg"),
			Size = new Vector2(ImgW, ImgH),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		_world.AddChild(bg);

		// Lantern flicker and bud glow
		var lantern = Glow(new Vector2(0.43f * ImgW, 0.303f * ImgH), 243f, new Color(1f, 0.77f, 0.38f, 0.75f));
		var bud = Glow(new Vector2(0.572f * ImgW, 0.71f * ImgH), 224f, new Color(1f, 0.67f, 0.51f, 0.7f));
		_world.AddChild(lantern);
		_world.AddChild(bud);
		AddMotes();

		if (!_reduceMotion)
		{
			var fl = CreateTween().SetLoops();
			fl.TweenProperty(lantern, "modulate:a", 0.85f, 0.6f).From(0.5f);
			fl.TweenProperty(lantern, "modulate:a", 0.45f, 0.8f);
			fl.TweenProperty(lantern, "modulate:a", 0.9f, 0.8f);
			fl.TweenProperty(lantern, "modulate:a", 0.5f, 0.9f);

			bud.PivotOffset = bud.Size / 2f;
			var g1 = CreateTween().SetLoops();
			g1.TweenProperty(bud, "modulate:a", 0.8f, 1.8f).From(0.35f).SetTrans(Tween.TransitionType.Sine);
			g1.TweenProperty(bud, "modulate:a", 0.35f, 1.8f).SetTrans(Tween.TransitionType.Sine);
			var g2 = CreateTween().SetLoops();
			g2.TweenProperty(bud, "scale", new Vector2(1.08f, 1.08f), 1.8f).From(new Vector2(0.92f, 0.92f)).SetTrans(Tween.TransitionType.Sine);
			g2.TweenProperty(bud, "scale", new Vector2(0.92f, 0.92f), 1.8f).SetTrans(Tween.TransitionType.Sine);
		}

		// Doors (hotspots). Later children sit on top, so Maps goes last.
		AddHotspot("Bar. Opens the shop.", new Rect2(0.30f * ImgW, 0.10f * ImgH, 0.31f * ImgW, 0.42f * ImgH), "bar");
		AddHotspot("Bloom. Opens the hero pull.", new Rect2(0.515f * ImgW, 0.60f * ImgH, 0.12f * ImgW, 0.32f * ImgH), "bloom");
		AddHotspot("Heroes. Opens hero selection.", new Rect2(0.66f * ImgW, 0.25f * ImgH, 0.34f * ImgW, 0.58f * ImgH), "heroes");
		// The ants' map is two doors: the pair on the left is Co-op, the ant on its own is Solo.
		AddHotspot("Co-op. Host or join a game.", new Rect2(0f, 0.37f * ImgH, 0.24f * ImgW, 0.57f * ImgH), "coop");
		AddHotspot("Solo. Opens every map.", new Rect2(0.24f * ImgW, 0.37f * ImgH, 0.21f * ImgW, 0.57f * ImgH), "maps");

		// Name tags: always visible
		AddTag("Co-op", new Vector2(0.143f * ImgW, 0.305f * ImgH), "coop");
		AddTag("Solo", new Vector2(0.31f * ImgW, 0.305f * ImgH), "maps");
		AddTag("Bar", new Vector2(0.45f * ImgW, 0.12f * ImgH), "bar");
		AddTag("Bloom", new Vector2(0.572f * ImgW, 0.905f * ImgH), "bloom");
		AddTag("Heroes", new Vector2(0.8775f * ImgW, 0.641f * ImgH), "heroes");
	}

	static TextureRect Glow(Vector2 center, float size, Color c)
	{
		return new TextureRect
		{
			Texture = RadialTexture(c, 0.68f),
			Position = center - new Vector2(size, size) / 2f,
			Size = new Vector2(size, size),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore,
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
		};
	}

	static Texture2D RadialTexture(Color c, float stop)
	{
		var clear = new Color(c.R, c.G, c.B, 0f);
		var g = new Gradient { Offsets = new[] { 0f, stop, 1f }, Colors = new[] { c, clear, clear } };
		return new GradientTexture2D
		{
			Gradient = g,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new Vector2(0.5f, 0.5f),
			FillTo = new Vector2(1f, 0.5f),
			Width = 128,
			Height = 128,
		};
	}

	void AddMotes()
	{
		var tex = RadialTexture(new Color(1f, 0.95f, 0.77f, 1f), 0.7f);
		var mat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		for (int i = 0; i < 16; i++)
		{
			float size = 9f + GD.Randf() * 17f;
			var m = new TextureRect
			{
				Texture = tex,
				Size = new Vector2(size, size),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				MouseFilter = MouseFilterEnum.Ignore,
				Material = mat,
				Modulate = new Color(1, 1, 1, 0),
			};
			var start = new Vector2((0.04f + GD.Randf() * 0.9f) * ImgW, (0.30f + GD.Randf() * 0.62f) * ImgH);
			m.Position = start;
			_world.AddChild(m);
			if (_reduceMotion) continue;
			float dur = 9f + GD.Randf() * 9f;
			var tp = CreateTween().SetLoops();
			tp.TweenProperty(m, "position", start + new Vector2(75f, -130f), dur).From(start);
			var ta = CreateTween().SetLoops();
			ta.TweenProperty(m, "modulate:a", 0.95f, dur * 0.3f).From(0f);
			ta.TweenProperty(m, "modulate:a", 0.7f, dur * 0.4f);
			ta.TweenProperty(m, "modulate:a", 0f, dur * 0.3f);
			// stagger the start so motes are not in step
			tp.Pause();
			ta.Pause();
			GetTree().CreateTimer(GD.Randf() * 6f).Timeout += () => { tp.Play(); ta.Play(); };
		}
	}

	void AddHotspot(string a11y, Rect2 rect, string screen)
	{
		var b = new Button
		{
			Flat = true,
			Position = rect.Position,
			Size = rect.Size,
			PivotOffset = rect.Size / 2f,
			FocusMode = FocusModeEnum.None,
		};
		var empty = new StyleBoxEmpty();
		foreach (var n in new[] { "normal", "hover", "pressed", "focus", "disabled" }) b.AddThemeStyleboxOverride(n, empty);

		var halo = new TextureRect
		{
			Texture = RadialTexture(new Color(1f, 0.93f, 0.67f, 0.55f), 0.9f),
			Size = rect.Size,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore,
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			Modulate = new Color(1, 1, 1, 0),
		};
		b.AddChild(halo);

		void Press()
		{
			var t = CreateTween().SetParallel(true);
			t.TweenProperty(halo, "modulate:a", 1f, 0.1f);
			t.TweenProperty(b, "scale", new Vector2(0.985f, 0.985f), 0.1f);
		}
		void Release()
		{
			var t = CreateTween().SetParallel(true);
			t.TweenProperty(halo, "modulate:a", 0f, 0.3f);
			t.TweenProperty(b, "scale", Vector2.One, 0.2f);
		}
		b.ButtonDown += Press;
		b.ButtonUp += Release;
		b.MouseEntered += () => halo.Modulate = new Color(1, 1, 1, 0.6f);
		b.MouseExited += Release;
		b.Pressed += () => Open(screen, _stage.GetGlobalTransform() * rect.GetCenter());
		_stage.AddChild(b);
	}

	void AddTag(string text, Vector2 center, string screen)
	{
		const int fs = 26;
		var b = new Button
		{
			Text = "",
			FocusMode = FocusModeEnum.None,
		};
		var sb = new StyleBoxFlat
		{
			BgColor = new Color("84521f"),
			BorderColor = new Color("5a3510"),
			ShadowColor = new Color(0.16f, 0.09f, 0.03f, 0.6f),
			ShadowOffset = new Vector2(0, 6),
			ShadowSize = 6,
		};
		sb.SetBorderWidthAll(2);
		sb.SetCornerRadiusAll(15);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) b.AddThemeStyleboxOverride(n, sb);

		var lbl = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
		lbl.AddThemeFontOverride("font", _bold);
		lbl.AddThemeFontSizeOverride("font_size", fs);
		lbl.AddThemeColorOverride("font_color", new Color("fffaf0"));
		var sz = _bold.GetStringSize(text, HorizontalAlignment.Left, -1, fs);
		var size = new Vector2(Mathf.Ceil(sz.X) + 68f, Mathf.Ceil(sz.Y) + 30f);
		b.Size = size;
		b.CustomMinimumSize = size;
		lbl.Size = size;
		b.AddChild(lbl);
		b.PivotOffset = size / 2f;
		b.Position = new Vector2(center.X - size.X / 2f, center.Y);
		b.ButtonDown += () => CreateTween().TweenProperty(b, "scale", new Vector2(0.95f, 0.95f), 0.1f);
		b.ButtonUp += () => CreateTween().TweenProperty(b, "scale", Vector2.One, 0.15f);
		b.Pressed += () => Open(screen, _stage.GetGlobalTransform() * (b.Position + size / 2f));
		_stage.AddChild(b);
	}

	// ---------------------------------------------------------------- HUD

	void BuildHud()
	{
		_hud = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_hud.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_hud);

		// Settings gear
		_gearBtn = PillButton(new Color("e6c277"), 3f);
		_gearIcon = new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/ui/gear.svg"),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		_gearBtn.AddChild(_gearIcon);
		_gearBtn.Pressed += () => Open("settings", _gearBtn.GetGlobalRect().GetCenter());
		_hud.AddChild(_gearBtn);

		// Nectar pill
		_nectarBtn = PillButton(new Color("ffcf5a"), 3f);
		_dropIcon = new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/ui/drop.svg"),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		_nectarLabel = new Label { MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
		_nectarLabel.AddThemeFontOverride("font", _bold);
		_nectarLabel.AddThemeColorOverride("font_color", Cream);
		_plusDot = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		var dotBox = new StyleBoxFlat { BgColor = Gold };
		dotBox.SetCornerRadiusAll(999);
		_plusDot.AddThemeStyleboxOverride("panel", dotBox);
		_plusLabel = new Label { Text = "+", MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
		_plusLabel.AddThemeFontOverride("font", _bold);
		_plusLabel.AddThemeColorOverride("font_color", new Color("3a2606"));
		_plusDot.AddChild(_plusLabel);
		_nectarBtn.AddChild(_dropIcon);
		_nectarBtn.AddChild(_nectarLabel);
		_nectarBtn.AddChild(_plusDot);
		_nectarBtn.Pressed += () => Open("bar", _nectarBtn.GetGlobalRect().GetCenter());
		_hud.AddChild(_nectarBtn);

		// Daily reward pill
		_dailyBtn = PillButton(new Color("9fe06b"), 3f);
		_dailyDot = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		var dd = new StyleBoxFlat { BgColor = new Color("9fe06b") };
		dd.SetCornerRadiusAll(999);
		_dailyDot.AddThemeStyleboxOverride("panel", dd);
		_dailyLabel = new Label { Text = "Daily reward", MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
		_dailyLabel.AddThemeFontOverride("font", _bold);
		_dailyLabel.AddThemeColorOverride("font_color", Cream);
		_dailyBtn.AddChild(_dailyDot);
		_dailyBtn.AddChild(_dailyLabel);
		_dailyBtn.Pressed += () => Open("daily", _dailyBtn.GetGlobalRect().GetCenter());
		_hud.AddChild(_dailyBtn);

		// The next bug to earn, with how far along it is. Pops are shared by every bug in every game.
		long pops = Save.TotalPops;
		_nextBug = GameData.Towers.Where(t => t.UnlockPops > pops).OrderBy(t => t.UnlockPops).FirstOrDefault();
		_unlockPill = new Panel { MouseFilter = MouseFilterEnum.Ignore, Visible = _nextBug != null };
		var ub = new StyleBoxFlat { BgColor = new Color(0.094f, 0.133f, 0.055f, 0.82f), BorderColor = new Color("9fe06b") };
		ub.SetBorderWidthAll(3);
		ub.SetCornerRadiusAll(26);
		_unlockPill.AddThemeStyleboxOverride("panel", ub);
		_unlockTitle = new Label { Text = _nextBug == null ? "" : $"Next bug: {_nextBug.Name}", MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
		_unlockTitle.AddThemeFontOverride("font", _bold);
		_unlockTitle.AddThemeColorOverride("font_color", Cream);
		_unlockCount = new Label { Text = _nextBug == null ? "" : $"{pops:N0} / {_nextBug.UnlockPops:N0} pops", MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
		_unlockCount.AddThemeFontOverride("font", _font);
		_unlockCount.AddThemeColorOverride("font_color", new Color("cfe8b0"));
		var track = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.18f) };
		track.SetCornerRadiusAll(999);
		var fill = new StyleBoxFlat { BgColor = new Color("9fe06b") };
		fill.SetCornerRadiusAll(999);
		var bar = new Panel { MouseFilter = MouseFilterEnum.Ignore, Name = "Bar" };
		bar.AddThemeStyleboxOverride("panel", track);
		_unlockFill = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		_unlockFill.AddThemeStyleboxOverride("panel", fill);
		bar.AddChild(_unlockFill);
		_unlockPill.AddChild(_unlockTitle);
		_unlockPill.AddChild(_unlockCount);
		_unlockPill.AddChild(bar);
		_hud.AddChild(_unlockPill);
	}

	Button PillButton(Color border, float bw)
	{
		var b = new Button { FocusMode = FocusModeEnum.None };
		var sb = new StyleBoxFlat { BgColor = new Color(0.094f, 0.133f, 0.055f, 0.82f), BorderColor = border };
		sb.SetBorderWidthAll((int)bw);
		sb.SetCornerRadiusAll(999);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) b.AddThemeStyleboxOverride(n, sb);
		b.ButtonDown += () => { b.PivotOffset = b.Size / 2f; CreateTween().TweenProperty(b, "scale", new Vector2(0.95f, 0.95f), 0.1f); };
		b.ButtonUp += () => CreateTween().TweenProperty(b, "scale", Vector2.One, 0.15f);
		return b;
	}

	void LayoutHud()
	{
		float W = Size.X, H = Size.Y, cq = _cq;
		float top = 0.022f * H + 0.4f * cq, margin = 2.4f * cq, gap = 1.6f * cq;

		float g = 5.6f * cq;
		_gearBtn.Position = new Vector2(W - margin - g, top);
		_gearBtn.Size = new Vector2(g, g);
		_gearIcon.Position = new Vector2(g * 0.2f, g * 0.2f);
		_gearIcon.Size = new Vector2(g * 0.6f, g * 0.6f);

		int nfs = Mathf.RoundToInt(2.0f * cq);
		_nectarLabel.Text = _nectar.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
		_nectarLabel.AddThemeFontSizeOverride("font_size", nfs);
		float ph = 5.2f * cq;
		float amtW = _bold.GetStringSize(_nectarLabel.Text, HorizontalAlignment.Left, -1, nfs).X;
		float dot = 3.4f * cq, icon = 2.6f * cq, pad = 1.2f * cq, ig = 0.9f * cq;
		float nw = pad + icon + ig + amtW + ig + dot + 0.9f * cq;
		_nectarBtn.Size = new Vector2(nw, ph);
		_nectarBtn.Position = new Vector2(_gearBtn.Position.X - gap - nw, top + (g - ph) / 2f);
		_dropIcon.Position = new Vector2(pad, (ph - icon) / 2f);
		_dropIcon.Size = new Vector2(icon, icon);
		_nectarLabel.Position = new Vector2(pad + icon + ig, 0);
		_nectarLabel.Size = new Vector2(amtW + 2f, ph);
		_plusDot.Position = new Vector2(nw - 0.9f * cq - dot, (ph - dot) / 2f);
		_plusDot.Size = new Vector2(dot, dot);
		_plusLabel.Size = new Vector2(dot, dot);
		_plusLabel.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(2.5f * cq));

		_dailyBtn.Visible = !_claimed;
		int dfs = Mathf.RoundToInt(1.8f * cq);
		_dailyLabel.AddThemeFontSizeOverride("font_size", dfs);
		float dtw = _bold.GetStringSize("Daily reward", HorizontalAlignment.Left, -1, dfs).X;
		float dd = 1.2f * cq, dw = 1.8f * cq + dd + 0.8f * cq + dtw + 1.8f * cq;
		_dailyBtn.Size = new Vector2(dw, ph);
		_dailyBtn.Position = new Vector2(_nectarBtn.Position.X - gap - dw, top + (g - ph) / 2f);
		_dailyDot.Position = new Vector2(1.8f * cq, (ph - dd) / 2f);
		_dailyDot.Size = new Vector2(dd, dd);
		_dailyLabel.Position = new Vector2(1.8f * cq + dd + 0.8f * cq, 0);
		_dailyLabel.Size = new Vector2(dtw + 2f, ph);

		if (_nextBug != null)
		{
			int ufs = Mathf.RoundToInt(1.8f * cq), cfs = Mathf.RoundToInt(1.5f * cq);
			_unlockTitle.AddThemeFontSizeOverride("font_size", ufs);
			_unlockCount.AddThemeFontSizeOverride("font_size", cfs);
			float tw = Mathf.Max(_bold.GetStringSize(_unlockTitle.Text, HorizontalAlignment.Left, -1, ufs).X, _font.GetStringSize(_unlockCount.Text, HorizontalAlignment.Left, -1, cfs).X);
			float px = 1.6f * cq, uh = 8.6f * cq, uw = tw + 2f * px;
			_unlockPill.Size = new Vector2(uw, uh);
			_unlockPill.Position = new Vector2(margin, top);
			_unlockTitle.Position = new Vector2(px, 0.5f * cq);
			_unlockTitle.Size = new Vector2(tw + 2f, 3.0f * cq);
			_unlockCount.Position = new Vector2(px, 3.3f * cq);
			_unlockCount.Size = new Vector2(tw + 2f, 2.4f * cq);
			var bar = _unlockPill.GetNode<Panel>("Bar");
			bar.Position = new Vector2(px, 6.2f * cq);
			bar.Size = new Vector2(tw, 1.0f * cq);
			float share = Mathf.Clamp(Save.TotalPops / (float)_nextBug.UnlockPops, 0f, 1f);
			_unlockFill.Position = Vector2.Zero;
			_unlockFill.Size = new Vector2(Mathf.Max(1.0f * cq, tw * share), 1.0f * cq);
		}
	}

	// ---------------------------------------------------------------- layout

	void Relayout()
	{
		float W = Size.X, H = Size.Y;
		float s = (W / H < 2.1f) ? W / ImgW : Mathf.Max(W / ImgW, H / ImgH);
		_stage.Scale = new Vector2(s, s);
		_stage.Position = new Vector2((W - ImgW * s) / 2f, (H - ImgH * s) / 2f);
		_cq = Mathf.Min(W, 2.2236f * H) / 100f;
		LayoutHud();
		LayoutToast();
		// The on-screen keyboard shrinks the window; rebuilding now would free the focused field and close the keyboard.
		// The keyboard closing resizes again, and that rebuild catches up.
		if (GetViewport().GuiGetFocusOwner() is LineEdit) return;
		if (_openScreen != null) BuildScreen(_openScreen, animate: false);
		if (_modeSheet != null) ShowModes(_modeMap, _modeMapId, _modeAsk);
		if (_coopSheet != null) ShowCoop(_coopView);
	}

	// ---------------------------------------------------------------- screens

	void Open(string id, Vector2 origin)
	{
		if (_openScreen != null) return;
		_openScreen = id;
		_openOrigin = origin;
		BuildScreen(id, animate: true);
	}

	void CloseScreen()
	{
		if (_openScreen == null) return;
		_openScreen = null;
		var layer = _screenLayer;
		if (_reduceMotion || _panel == null)
		{
			ClearScreen();
			return;
		}
		var t = CreateTween().SetParallel(true);
		t.TweenProperty(layer, "modulate:a", 0f, 0.15f);
		t.TweenProperty(_panel, "scale", new Vector2(0.9f, 0.9f), 0.15f);
		t.Chain().TweenCallback(Callable.From(() => { if (_openScreen == null) ClearScreen(); }));
	}

	void ClearScreen()
	{
		foreach (var c in _screenLayer.GetChildren()) c.QueueFree();
		_panel = null;
		_screenLayer.Visible = false;
		_screenLayer.Modulate = Colors.White;
	}

	Label Text(string text, float px, Color color, bool bold = false, HorizontalAlignment ha = HorizontalAlignment.Left, VerticalAlignment va = VerticalAlignment.Top)
	{
		var l = new Label { Text = text, HorizontalAlignment = ha, VerticalAlignment = va, MouseFilter = MouseFilterEnum.Ignore };
		if (bold) l.AddThemeFontOverride("font", _bold);
		l.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(px));
		l.AddThemeColorOverride("font_color", color);
		return l;
	}

	void BuildScreen(string id, bool animate)
	{
		var def = Screens[id];
		foreach (var c in _screenLayer.GetChildren()) c.Free();
		_screenLayer.Visible = true;
		_screenLayer.Modulate = Colors.White;

		float W = Size.X, H = Size.Y;
		var dim = new ColorRect { Color = new Color(0.04f, 0.08f, 0.03f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) CloseScreen(); };
		_screenLayer.AddChild(dim);

		float ph = 0.94f * H, pw = ph * PanelAspect;
		if (pw > 0.96f * W) { pw = 0.96f * W; ph = pw / PanelAspect; }
		float pu = pw / 1000f;

		_panel = new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/art/paper-panel.png"),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			Size = new Vector2(pw, ph),
			Position = new Vector2((W - pw) / 2f, (H - ph) / 2f),
			MouseFilter = MouseFilterEnum.Stop,
		};
		_screenLayer.AddChild(_panel);
		_panel.PivotOffset = (_openOrigin - _panel.Position).Clamp(Vector2.Zero, _panel.Size);

		float L = 99f * pu, cw = 802f * pu;

		// Header: Back as plain text, title at the far right
		var back = new Button { Text = "Back", Flat = true, FocusMode = FocusModeEnum.None, Position = new Vector2(L, 68f * pu), Size = new Vector2(170f * pu, 78f * pu), Alignment = HorizontalAlignment.Left };
		back.AddThemeFontOverride("font", _bold);
		back.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(31f * pu));
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) back.AddThemeColorOverride(n, new Color("5a3a16"));
		var empty = new StyleBoxEmpty();
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) back.AddThemeStyleboxOverride(n, empty);
		back.Pressed += () => { if (_openScreen == "mods") SwitchScreen("heroes"); else CloseScreen(); };
		_panel.AddChild(back);

		var hero = GameData.HeroById(Save.EquippedHero);
		var title = Text(id == "mods" ? $"{hero.Name}'s mods" : def.Title, 47f * pu, Ink, true, HorizontalAlignment.Right, VerticalAlignment.Center);
		title.Position = new Vector2(L + cw - 520f * pu, 68f * pu);
		title.Size = new Vector2(520f * pu, 78f * pu);
		_panel.AddChild(title);

		if (id == "heroes")
		{
			int on = GameData.ModsFor(hero, Save.EquippedMods(hero.Id)).Count;
			string state = Save.ModsUnlocked(hero.Id) ? $"{on} of {hero.Mods.Count} on" : "locked";
			_panel.AddChild(GoldButton($"Mods for {hero.Name}  ·  {state}", new Vector2(L + 190f * pu, 78f * pu), new Vector2(380f * pu, 58f * pu), 21f * pu, pu,
				() => SwitchScreen("mods")));
		}

		// Bloom shows the hero banner art; it falls back to plain cards while there is none.
		var banners = new List<BannerDef>();
		if (id == "bloom")
			foreach (var b in Banners)
				if (ResourceLoader.Exists(BannerPath(b.File))) banners.Add(b);

		if (banners.Count > 0) BuildBanner(banners, def.Cards!, pu, L, cw);
		else
		{
			var intro = Text(id == "heroes" ? HeroIntro() : id == "mods" ? ModIntro() : def.Intro, 25f * pu, new Color("5a4426"));
			intro.Position = new Vector2(L, 150f * pu);
			intro.Size = new Vector2(cw, 40f * pu);
			_panel.AddChild(intro);

			float cy = 198f * pu, chh = 283f * pu;
			var tiles = id == "heroes" ? HeroTiles() : def.Tiles;
			if (id == "coop") BuildCoopPanel(pu, L, cw);
			else if (id == "mods") BuildMods(hero, pu, L, cw, cy, chh);
			else if (tiles != null) BuildTiles(tiles, pu, L, cw, cy, chh);
			else BuildCards(def, pu, L, cw, cy, chh);
		}

		if (animate && !_reduceMotion)
		{
			_panel.Scale = new Vector2(0.72f, 0.72f);
			_screenLayer.Modulate = new Color(1, 1, 1, 0);
			var t = CreateTween().SetParallel(true).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.TweenProperty(_panel, "scale", Vector2.One, 0.28f);
			t.TweenProperty(_screenLayer, "modulate:a", 1f, 0.2f);
		}
	}

	/// <summary>Moves between Heroes and Mods. Deferred: rebuilding frees the button that is still handling the tap.</summary>
	void SwitchScreen(string id) => Callable.From(() =>
	{
		if (_openScreen == null) return;
		_openScreen = id;
		BuildScreen(id, animate: false);
	}).CallDeferred();

	static string ModIntro()
	{
		var hero = GameData.HeroById(Save.EquippedHero);
		if (!Save.ModsUnlocked(hero.Id))
			return $"Mods unlock at {GameData.HeroRules.ModUnlockPops:N0} hero pops. {hero.Name} has {Save.HeroPops(hero.Id):N0}.";
		int cost = GameData.HeroCost(hero, GameData.ModsFor(hero, Save.EquippedMods(hero.Id)));
		return $"Deploy cost {(cost == hero.Cost ? cost.ToString() : $"{hero.Cost} → {cost}")}. Tap a mod to switch it on or off.";
	}

	/// <summary>One card a slot: what the mod changes, what it gives up, and whether it is on.</summary>
	void BuildMods(HeroDef hero, float pu, float L, float cw, float cy, float chh)
	{
		bool open = Save.ModsUnlocked(hero.Id);
		var on = GameData.ModsFor(hero, Save.EquippedMods(hero.Id));
		float gap = 16f * pu, w = (cw - gap * (hero.Mods.Count - 1)) / hero.Mods.Count, px = 14f * pu;
		for (int i = 0; i < hero.Mods.Count; i++)
		{
			var mod = hero.Mods[i];
			bool picked = on.Contains(mod);
			var card = new Button { FocusMode = FocusModeEnum.None, Position = new Vector2(L + i * (w + gap), cy), Size = new Vector2(w, chh), PivotOffset = new Vector2(w, chh) / 2f };
			var sb = new StyleBoxFlat { BgColor = new Color(picked ? "eef7d4" : "fff8e6"), BorderColor = new Color(picked ? "4f8a2c" : "8a6a3a"), ShadowColor = new Color("b99a62"), ShadowOffset = new Vector2(0, 4f * pu), ShadowSize = 0 };
			sb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt((picked ? 5f : 2.4f) * pu)));
			sb.SetCornerRadiusAll(Mathf.RoundToInt(18f * pu));
			foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) card.AddThemeStyleboxOverride(n, sb);
			_panel!.AddChild(card);

			void Line(string words, float y, float h, float size, Color color, bool bold = false)
			{
				var l = Text(words, size * pu, color, bold);
				l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				l.Position = new Vector2(px, y * pu);
				l.Size = new Vector2(w - 2f * px, h * pu);
				card.AddChild(l);
			}
			Line(mod.SlotName, 12f, 24f, 18f, InkSoft, true);
			Line(mod.Name, 36f, 32f, 24f, Ink, true);
			Line(mod.Text, 74f, 92f, 18f, Ink);
			Line($"You give up: {char.ToLower(mod.GiveUp[0])}{mod.GiveUp.Substring(1)}", 170f, 66f, 16f, InkSoft);

			var badge = new Panel { Position = new Vector2(px, chh - 40f * pu), Size = new Vector2(w - 2f * px, 28f * pu), MouseFilter = MouseFilterEnum.Ignore };
			var bsb = new StyleBoxFlat { BgColor = picked ? new Color("4f8a2c") : new Color("e4d4aa") };
			bsb.SetCornerRadiusAll(999);
			badge.AddThemeStyleboxOverride("panel", bsb);
			string price = $"cost +{Mathf.RoundToInt(mod.Weight * GameData.HeroRules.ModCost * 100f)}%";
			var bl = Text(!open ? "Locked" : picked ? $"On  ·  {price}" : $"Off  ·  {price}", 17f * pu, picked ? new Color("fff8e6") : InkSoft, true, HorizontalAlignment.Center, VerticalAlignment.Center);
			bl.Size = badge.Size;
			badge.AddChild(bl);
			card.AddChild(badge);
			if (!open) card.Modulate = new Color(1, 1, 1, 0.66f);

			card.Pressed += () =>
			{
				if (!Save.ModsUnlocked(hero.Id)) { Toast($"{hero.Name} needs {GameData.HeroRules.ModUnlockPops:N0} hero pops for mods."); return; }
				Save.ToggleMod(hero, mod);
				SwitchScreen("mods");
			};
		}
	}

	static string HeroIntro()
	{
		var hero = GameData.HeroById(Save.EquippedHero);
		var swapped = GameData.ModsFor(hero, Save.EquippedMods(hero.Id)).Find(m => m.Slot == "ability");
		string skill = swapped?.Name ?? (hero.Ability != "" ? hero.Ability : hero.Passive);
		return $"{hero.Name} is equipped: {skill}, {Save.HeroPops(hero.Id):N0} hero pops. Tap another to swap.";
	}

	static TileDef[] HeroTiles()
	{
		var owned = Save.OwnedHeroes;
		string equipped = Save.EquippedHero;
		return GameData.Heroes.Select(h => new TileDef(h.Name, $"{h.Kind} \u00b7 {h.Rarity}",
			h.Id == equipped ? "Equipped" : owned.Contains(h.Id) ? "Tap to equip" : "Not pulled",
			h.Color, !owned.Contains(h.Id), Hero: h.Id)).ToArray();
	}

	void TapHero(TileDef tile, int scrolled)
	{
		if (tile.Locked) { Toast($"{tile.Name} is not yours yet. The Bar has them all."); return; }
		// A second tap on the hero already equipped goes to its mods.
		if (tile.Hero == Save.EquippedHero) { SwitchScreen("mods"); return; }
		Save.EquippedHero = tile.Hero!;
		_tileScroll = scrolled;
		// Deferred: rebuilding frees the tile that is still handling this tap.
		Callable.From(() => { if (_openScreen == "heroes") BuildScreen("heroes", animate: false); }).CallDeferred();
		Toast($"{tile.Name} joins your next match");
	}

	/// <summary>Demo: every hero for free. This will be a priced purchase.</summary>
	void UnlockAllHeroes()
	{
		Save.Own(GameData.Heroes.Select(h => h.Id));
		Callable.From(() => { if (_openScreen == "bar") BuildScreen("bar", animate: false); }).CallDeferred();
		Toast("Every hero is yours. Pick one under Heroes.");
	}

	/// <summary>Demo: pause and 2x speed for free. This will be a priced purchase.</summary>
	void UnlockTimePack()
	{
		Save.TimePack = true;
		Callable.From(() => { if (_openScreen == "bar") BuildScreen("bar", animate: false); }).CallDeferred();
		Toast("Pause and 2x speed are now in your matches.");
	}

	static string BannerPath(string file) => $"res://assets/art/banners/{file}.webp";

	/// <summary>
	/// The pull screen: the banner painting fills the paper, and price, rates and pity sit on its calm
	/// left side. With more than one painting, arrows flip between them.
	/// </summary>
	void BuildBanner(List<BannerDef> banners, CardDef[] info, float pu, float L, float cw)
	{
		_bannerIndex = Mathf.PosMod(_bannerIndex, banners.Count);
		var banner = banners[_bannerIndex];
		var size = new Vector2(cw, 334f * pu);
		var frame = new Control { Position = new Vector2(L, 148f * pu), Size = size, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		_panel!.AddChild(frame);

		TextureRect Fill(Texture2D tex) => new()
		{
			Texture = tex,
			// ExpandMode first: until it is set, the texture's own size is the minimum.
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Size = size,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		frame.AddChild(Fill(GD.Load<Texture2D>(BannerPath(banner.File))));

		// Shade behind the text, fading out before the hero.
		var shade = new Color(0.06f, 0.1f, 0.03f, 0.86f);
		var scrim = Fill(new GradientTexture2D
		{
			Gradient = new Gradient { Offsets = new[] { 0f, 0.38f, 0.62f }, Colors = new[] { shade, new Color(shade, 0.7f), new Color(shade, 0f) } },
			Width = 256,
			Height = 4,
		});
		scrim.StretchMode = TextureRect.StretchModeEnum.Scale;
		frame.AddChild(scrim);

		float x = 22f * pu, w = 328f * pu;
		void Line(string text, float y, float h, float px, Color color, bool bold = false)
		{
			var l = Text(text, px * pu, color, bold);
			l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			l.Position = new Vector2(x, y * pu);
			l.Size = new Vector2(w, h * pu);
			frame.AddChild(l);
		}
		Line(banner.Name, 16f, 52f, 40f, Cream, true);
		Line(banner.Sub, 68f, 28f, 21f, Gold, true);
		Line($"Rates: {info[3].Note}", 108f, 62f, 19f, Cream);
		Line($"Pity: {info[2].Note}", 176f, 62f, 19f, Cream);

		float bw = (w - 10f * pu) / 2f;
		for (int i = 0; i < 2; i++)
			frame.AddChild(GoldButton($"{info[i].Name}\n{info[i].Note}", new Vector2(x + i * (bw + 10f * pu), 250f * pu), new Vector2(bw, 70f * pu), 21f * pu, pu,
				() => Toast("Pulling a hero comes next.")));

		var border = new Panel { Size = size, MouseFilter = MouseFilterEnum.Ignore };
		var bsb = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("6b4a26") };
		bsb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt(3f * pu)));
		bsb.SetCornerRadiusAll(Mathf.RoundToInt(5f * pu));
		border.AddThemeStyleboxOverride("panel", bsb);
		frame.AddChild(border);

		if (banners.Count < 2) return;
		float ad = 62f * pu;
		for (int i = 0; i < 2; i++)
		{
			int step = i == 0 ? -1 : 1;
			var arrow = ArrowButton(new Vector2(cw - (2 - i) * (ad + 10f * pu), size.Y - ad - 12f * pu), ad, i == 1);
			// Deferred: rebuilding frees the button that is still handling this press.
			arrow.Pressed += () => Callable.From(() =>
			{
				_bannerIndex += step;
				if (_openScreen != null) BuildScreen(_openScreen, animate: false);
			}).CallDeferred();
			frame.AddChild(arrow);
		}
	}

	Button GoldButton(string text, Vector2 pos, Vector2 size, float fontSize, float pu, Action pressed)
	{
		var b = new Button { Text = text, FocusMode = FocusModeEnum.None, Position = pos, Size = size, PivotOffset = size / 2f };
		b.AddThemeFontOverride("font", _bold);
		b.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(fontSize));
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(n, new Color("3a2606"));
		var sb = new StyleBoxFlat { BgColor = Gold, ShadowColor = new Color("946510"), ShadowOffset = new Vector2(0, 5f * pu), ShadowSize = 0 };
		sb.SetCornerRadiusAll(Mathf.RoundToInt(18f * pu));
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) b.AddThemeStyleboxOverride(n, sb);
		b.Pressed += pressed;
		return b;
	}

	void BuildTiles(TileDef[] tiles, float pu, float L, float cw, float cy, float chh)
	{
		var scroll = new ScrollContainer
		{
			Position = new Vector2(L, cy),
			Size = new Vector2(cw, chh),
			HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever,
			VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
			FollowFocus = false,
		};
		_panel!.AddChild(scroll);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", Mathf.RoundToInt(21f * pu));
		scroll.AddChild(row);

		// Map tiles are wider so the layout in the preview is readable.
		float tw = (tiles[0].Map != null ? 300f : 222f) * pu, th = chh - 14f * pu;
		foreach (var t in tiles)
		{
			// A Panel with Pass filter (not a Button) so touch drags bubble up to the ScrollContainer.
			var tile = new Panel { MouseFilter = MouseFilterEnum.Pass, CustomMinimumSize = new Vector2(tw, th), Size = new Vector2(tw, th), PivotOffset = new Vector2(tw, th) / 2f, ClipContents = true };
			var sb = new StyleBoxFlat { BgColor = new Color("fff8e6"), BorderColor = new Color("8a6a3a"), ShadowColor = new Color("b99a62"), ShadowOffset = new Vector2(0, 4f * pu), ShadowSize = 0 };
			sb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt(2.4f * pu)));
			sb.SetCornerRadiusAll(Mathf.RoundToInt(20f * pu));
			tile.AddThemeStyleboxOverride("panel", sb);

			// Hero tiles give a little more room to the picture.
			float ah = th * (t.Hero != null ? 0.6f : 0.56f);
			var art = new Panel { Position = new Vector2(0, 0), Size = new Vector2(tw, ah), MouseFilter = MouseFilterEnum.Ignore };
			var asb = new StyleBoxFlat { BgColor = new Color(t.Art) };
			asb.CornerRadiusTopLeft = asb.CornerRadiusTopRight = Mathf.RoundToInt(18f * pu);
			art.AddThemeStyleboxOverride("panel", asb);
			tile.AddChild(art);
			if (t.Map != null) tile.AddChild(MapPreview(t.Map, tw, ah, pu));
			else if (t.Hero != null) tile.AddChild(HeroPicture(t.Hero, tw, ah, pu));
			else
			{
				var initial = Text(t.Name.Substring(0, 1), 95f * pu, new Color(1f, 0.97f, 0.9f, 0.55f), true, HorizontalAlignment.Center, VerticalAlignment.Center);
				initial.Position = Vector2.Zero;
				initial.Size = new Vector2(tw, ah);
				tile.AddChild(initial);
			}

			float px = 14f * pu;
			var name = Text(t.Name, 25f * pu, Ink, true);
			name.Position = new Vector2(px, ah + 8f * pu);
			name.Size = new Vector2(tw - 2f * px, 32f * pu);
			name.ClipText = true;
			tile.AddChild(name);
			var sub = Text(t.Sub, 18.5f * pu, InkSoft);
			sub.Position = new Vector2(px, ah + 40f * pu);
			sub.Size = new Vector2(tw - 2f * px, 26f * pu);
			sub.ClipText = true;
			tile.AddChild(sub);

			var badge = new Panel { Position = new Vector2(px, th - 40f * pu), Size = new Vector2(tw - 2f * px, 28f * pu), MouseFilter = MouseFilterEnum.Ignore };
			// A map with a match waiting says so, in words as well as color.
			var run = t.Map != null ? RunStore.Info(t.Map) : null;
			var bsb = new StyleBoxFlat { BgColor = run != null ? Gold : t.Locked ? new Color("e4d4aa") : new Color("6b9a3c") };
			bsb.SetCornerRadiusAll(999);
			badge.AddThemeStyleboxOverride("panel", bsb);
			var bl = Text(run != null ? $"Continue · {run.Mode.Name} · round {run.Round}" : t.Badge, (run != null ? 16f : 17f) * pu,
				run != null ? Ink : t.Locked ? InkSoft : new Color("fff8e6"), true, HorizontalAlignment.Center, VerticalAlignment.Center);
			bl.Size = badge.Size;
			badge.AddChild(bl);
			tile.AddChild(badge);

			if (t.Locked) tile.Modulate = new Color(1, 1, 1, 0.66f);
			string what = _openScreen == "maps" ? "the map details screen" : "the hero and mods screen";
			Vector2 downPos = Vector2.Zero;
			int downScroll = 0;
			tile.GuiInput += e =>
			{
				if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) return;
				if (mb.Pressed)
				{
					downPos = mb.GlobalPosition;
					downScroll = scroll.ScrollHorizontal;
					CreateTween().TweenProperty(tile, "scale", new Vector2(0.97f, 0.97f), 0.08f);
				}
				else
				{
					CreateTween().TweenProperty(tile, "scale", Vector2.One, 0.12f);
					// A tap, not a drag: the finger barely moved and the row did not scroll.
					if ((mb.GlobalPosition - downPos).Length() < 24f && scroll.ScrollHorizontal == downScroll)
					{
						Sound.Tap();
						if (t.Hero != null) TapHero(t, downScroll);
						else if (t.Map != null) OpenModes(t.Name, t.Map, downScroll);
						else Toast($"{t.Name}: {what} comes next.");
					}
				}
			};
			row.AddChild(tile);
		}
		if (RunStore.Dropped)
		{
			RunStore.Dropped = false;
			Callable.From(() => Toast("A saved game could not be loaded, so it was removed.")).CallDeferred();
		}

		// Stay where the player was after equipping a hero. Deferred until the row has a width.
		if (_tileScroll > 0)
		{
			int to = _tileScroll;
			Callable.From(() => scroll.ScrollHorizontal = to).CallDeferred();
		}
		_tileScroll = 0;

		// Arrow buttons (desktop and accessibility); touch users just swipe.
		float ad = 46f * pu;
		float ay = cy + chh / 2f - ad / 2f;
		MakeArrow(new Vector2(L - 58f * pu, ay), ad, false, scroll, tw + 21f * pu);
		MakeArrow(new Vector2(L + cw + 12f * pu, ay), ad, true, scroll, tw + 21f * pu);
	}

	/// <summary>
	/// A hero tile's picture: the half of their banner painting that they are in. A hero with no painting
	/// yet shows their match sprite.
	/// </summary>
	static Control HeroPicture(string hero, float tw, float ah, float pu)
	{
		float m = 7f * pu;
		var screen = new Control { Position = new Vector2(m, m), Size = new Vector2(tw - 2f * m, ah - m), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		Texture2D picture = GameData.HeroIcon(hero);
		var stretch = TextureRect.StretchModeEnum.KeepAspectCentered;
		var banner = Array.Find(Banners, b => b.File == hero);
		if (banner != null && ResourceLoader.Exists(BannerPath(hero)))
		{
			var painting = GD.Load<Texture2D>(BannerPath(hero));
			var full = painting.GetSize();
			// A touch over half the width, so the widest wings still fit; the height follows the tile's shape.
			var crop = new Vector2(full.X * 0.52f, full.X * 0.52f * screen.Size.Y / screen.Size.X);
			if (crop.Y > full.Y) crop *= full.Y / crop.Y;
			var corner = (banner.At * full - crop / 2f).Clamp(Vector2.Zero, full - crop);
			picture = new AtlasTexture { Atlas = painting, Region = new Rect2(corner, crop), FilterClip = true };
			stretch = TextureRect.StretchModeEnum.KeepAspectCovered;
		}
		screen.AddChild(new TextureRect
		{
			Texture = picture,
			// ExpandMode first: until it is set, the texture's own size is the minimum.
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Size = screen.Size,
			StretchMode = stretch,
			MouseFilter = MouseFilterEnum.Ignore,
		});
		var frame = new Panel { Size = screen.Size, MouseFilter = MouseFilterEnum.Ignore };
		var fsb = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("6b4a26") };
		fsb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt(2.4f * pu)));
		fsb.SetCornerRadiusAll(Mathf.RoundToInt(4f * pu));
		frame.AddThemeStyleboxOverride("panel", fsb);
		screen.AddChild(frame);
		return screen;
	}

	/// <summary>The little screen on a map tile: the real map, drawn by the match renderer and scaled down.</summary>
	static Control MapPreview(string map, float tw, float ah, float pu)
	{
		float m = 7f * pu;
		var screen = new Control { Position = new Vector2(m, m), Size = new Vector2(tw - 2f * m, ah - m), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		float k = screen.Size.X / MapData.Width;
		screen.AddChild(new MapView(MapData.Load($"res://data/maps/{map}.json"))
		{
			Scale = new Vector2(k, k),
			Position = new Vector2(0, (screen.Size.Y - MapData.Height * k) / 2f),
		});
		var frame = new Panel { Size = screen.Size, MouseFilter = MouseFilterEnum.Ignore };
		var fsb = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("6b4a26") };
		fsb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt(2.4f * pu)));
		fsb.SetCornerRadiusAll(Mathf.RoundToInt(4f * pu));
		frame.AddThemeStyleboxOverride("panel", fsb);
		screen.AddChild(frame);
		return screen;
	}

	void MakeArrow(Vector2 pos, float d, bool right, ScrollContainer scroll, float step)
	{
		var b = ArrowButton(pos, d, right);
		b.Pressed += () =>
		{
			float target = scroll.ScrollHorizontal + (right ? 2f : -2f) * step;
			var t = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.TweenProperty(scroll, "scroll_horizontal", (int)target, _reduceMotion ? 0.001f : 0.35f);
		};
		_panel!.AddChild(b);
	}

	Button ArrowButton(Vector2 pos, float d, bool right)
	{
		var b = new Button { Position = pos, Size = new Vector2(d, d), FocusMode = FocusModeEnum.None, PivotOffset = new Vector2(d, d) / 2f };
		var sb = new StyleBoxFlat { BgColor = new Color("6b4a26"), ShadowColor = new Color("3f2a12"), ShadowOffset = new Vector2(0, d * 0.07f), ShadowSize = 0 };
		sb.SetCornerRadiusAll(999);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) b.AddThemeStyleboxOverride(n, sb);
		var icon = new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/ui/chevron.svg"),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Position = new Vector2(d * 0.2f, d * 0.2f),
			Size = new Vector2(d * 0.6f, d * 0.6f),
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			FlipH = right,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		b.AddChild(icon);
		return b;
	}

	void BuildCards(ScreenDef def, float pu, float L, float cw, float cy, float chh)
	{
		bool hasAction = def.Action != null;
		float areaH = hasAction ? chh - 90f * pu : chh;
		var scroll = new ScrollContainer
		{
			Position = new Vector2(L, cy),
			Size = new Vector2(cw, areaH),
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
			VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
		};
		_panel!.AddChild(scroll);
		var grid = new GridContainer { Columns = 2 };
		grid.AddThemeConstantOverride("h_separation", Mathf.RoundToInt(21f * pu));
		grid.AddThemeConstantOverride("v_separation", Mathf.RoundToInt(16f * pu));
		scroll.AddChild(grid);
		float cardW = (cw - 21f * pu) / 2f;
		if (_openScreen == "settings") AddGraphicsCards(grid, pu, cardW);
		foreach (var c in def.Cards!)
		{
			var card = new PanelContainer { CustomMinimumSize = new Vector2(cardW, 0) };
			var sb = new StyleBoxFlat { BgColor = new Color("fff8e6"), BorderColor = new Color("8a6a3a") };
			sb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt(2.4f * pu)));
			sb.SetCornerRadiusAll(Mathf.RoundToInt(16f * pu));
			sb.ContentMarginLeft = sb.ContentMarginRight = 18f * pu;
			sb.ContentMarginTop = sb.ContentMarginBottom = 12f * pu;
			card.AddThemeStyleboxOverride("panel", sb);
			var v = new VBoxContainer();
			v.MouseFilter = MouseFilterEnum.Ignore;
			var n = Text(c.Name, 26f * pu, Ink, true);
			var note = Text(c.Note, 21f * pu, InkSoft);
			note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			note.CustomMinimumSize = new Vector2(cardW - 36f * pu, 0);
			v.AddChild(n);
			v.AddChild(note);
			card.AddChild(v);
			grid.AddChild(card);
		}

		if (!hasAction) return;
		float y = cy + areaH + 14f * pu;
		if (_openScreen == "bar")
		{
			// The Bar sells two packs outright, side by side.
			float half = (cw - 21f * pu) / 2f;
			bool allOwned = Save.OwnedHeroes.Count >= GameData.Heroes.Count;
			ActionButton(allOwned ? "All heroes unlocked" : def.Action!, new Vector2(L, y), half, 23f, pu, allOwned, UnlockAllHeroes);
			bool timeOwned = Save.TimePack;
			ActionButton(timeOwned ? "Time manipulation unlocked" : "Time manipulation pack\nPause and 2x \u00b7 free in the demo",
				new Vector2(L + half + 21f * pu, y), half, 23f, pu, timeOwned, UnlockTimePack);
			return;
		}
		bool replay = _openScreen == "settings";
		ActionButton(def.Action!, new Vector2(L, y), 360f * pu, 26f, pu, false, () =>
		{
			if (replay) { PlayTutorial(); return; }
			_nectar += 50;
			_claimed = true;
			CloseScreen();
			LayoutHud();
			Toast("50 Nectar added");
		});
	}

	/// <summary>The big gold button under a screen's cards. Dimmed and dead once it has been bought.</summary>
	void ActionButton(string text, Vector2 at, float width, float fontPx, float pu, bool done, Action pressed)
	{
		var b = GoldButton(text, at, new Vector2(width, 70f * pu), fontPx * pu, pu, pressed);
		b.Disabled = done;
		if (done) b.Modulate = new Color(1, 1, 1, 0.6f);
		b.AddThemeColorOverride("font_disabled_color", new Color("3a2606"));
		b.AddThemeStyleboxOverride("disabled", b.GetThemeStylebox("normal"));
		_panel!.AddChild(b);
	}

	// ---------------------------------------------------------------- toast

	void BuildToast()
	{
		_toastPanel = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100 };
		var sb = new StyleBoxFlat { BgColor = Cream, ShadowColor = new Color(0, 0, 0, 0.4f), ShadowSize = 10, ShadowOffset = new Vector2(0, 6) };
		sb.SetCornerRadiusAll(18);
		sb.ContentMarginLeft = sb.ContentMarginRight = 30;
		sb.ContentMarginTop = sb.ContentMarginBottom = 16;
		_toastPanel.AddThemeStyleboxOverride("panel", sb);
		_toastLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
		_toastLabel.AddThemeFontOverride("font", _bold);
		_toastLabel.AddThemeColorOverride("font_color", new Color("2b1d0a"));
		_toastPanel.AddChild(_toastLabel);
		AddChild(_toastPanel);
	}

	void LayoutToast()
	{
		_toastLabel.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(1.8f * _cq));
	}

	void Toast(string msg)
	{
		_toastLabel.Text = msg;
		_toastPanel.Visible = true;
		_toastPanel.ResetSize();
		_toastPanel.Position = new Vector2((Size.X - _toastPanel.Size.X) / 2f, Size.Y * 0.93f - _toastPanel.Size.Y);
		_toastPanel.Modulate = Colors.White;
		_toastTween?.Kill();
		_toastTween = CreateTween();
		_toastTween.TweenInterval(2.4f);
		_toastTween.TweenProperty(_toastPanel, "modulate:a", 0f, 0.3f);
		_toastTween.TweenCallback(Callable.From(() => _toastPanel.Visible = false));
	}
}

