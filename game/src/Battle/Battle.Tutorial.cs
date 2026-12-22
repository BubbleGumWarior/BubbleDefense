using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The guided first game. It walks the steps in data/tutorial.json: a popup pauses the yard,
/// a place step asks for one bug on a marked spot, and a round step sends a fixed list of bubbles.
/// </summary>
public partial class Battle
{
	/// <summary>Set before changing to the yard to play the tutorial instead of a normal game.</summary>
	public static bool TutorialRequested;

	/// <summary>How far from the marked spot a tutorial bug may be dropped.</summary>
	const float SpotReach = 110f;
	const float CardTextWidth = 720f;

	sealed class Step
	{
		/// <summary>"popup", "place", "round" or "end".</summary>
		public string Type { get; set; } = "popup";
		public string Title { get; set; } = "";
		public string Body { get; set; } = "";
		public string Button { get; set; } = "Next";
		public string Art { get; set; } = "";
		public string Highlight { get; set; } = "";
		public string Bug { get; set; } = "";
		public float[] Spot { get; set; } = { 0f, 0f };
		public string Hint { get; set; } = "";
		/// <summary>The hint while a round is running.</summary>
		public string Running { get; set; } = "";
		/// <summary>Bubbles in order: D or F for Drifter or Froth, then layers, M in front for Mirage.</summary>
		public string Bubbles { get; set; } = "";
		public float Gap { get; set; } = 1f;
		/// <summary>Coins are topped up to at least this.</summary>
		public int Coins { get; set; }
		public bool FreeShop { get; set; }
	}

	sealed class StepFile { public List<Step> Steps { get; set; } = new(); }

	static readonly Step LeakStep = new()
	{
		Title = "One got through!",
		Body = "That cost a life for every layer it still had. No harm done here. A bug near the path's end can catch stragglers.",
		Button = "Got it",
	};

	static readonly Step SkipStep = new()
	{
		Title = "Skip the tutorial?",
		Body = "You can play it again any time from Settings.",
	};

	bool _tutorial, _roundRunning, _leakSeen, _leakPopup, _skipPopup;
	List<Step> _steps = new();
	int _step;
	/// <summary>Seconds until the next step, so a placement or last pop can be seen. Below zero when not waiting.</summary>
	float _advanceIn = -1f;
	readonly List<Bubble> _queue = new();

	ColorRect _dim = null!;
	PanelContainer? _popup;
	PanelContainer _hintBox = null!;
	Label _hintLabel = null!;
	Painter _marker = null!;

	Step Now => _steps[Mathf.Min(_step, _steps.Count - 1)];
	/// <summary>A popup is up: the yard holds still.</summary>
	bool Paused => _tutorial && _dim.Visible;
	bool Waiting => _advanceIn >= 0f;
	bool CanStartRound => Now.Type == "round" && !_roundRunning && !Waiting && !Paused;
	Vector2 SpotOf(Step s) => new(s.Spot[0], s.Spot[1]);

	void StartTutorial()
	{
		_tutorial = true;
		_steps = GameData.Read<StepFile>("res://data/tutorial.json").Steps;
		_coins = 0;
		_backBtn.Text = "Skip";
		_sky.Visible = false;

		_hintBox = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		_hintBox.AddThemeStyleboxOverride("panel", Box(new Color(0.094f, 0.133f, 0.055f, 0.92f), new Color("ffd23f"), 4, 999, 34f));
		_hintLabel = Words("", 30, Cream);
		_hintBox.AddChild(_hintLabel);
		_hud.AddChild(_hintBox);

		_dim = new ColorRect { Color = new Color(0.04f, 0.08f, 0.03f, 0.55f), MouseFilter = MouseFilterEnum.Stop, Visible = false };
		_dim.SetAnchorsPreset(LayoutPreset.FullRect);
		_hud.AddChild(_dim);
		_hud.AddChild(_marker = new Painter(DrawMarker));

		GoTo(0);
	}

	void GoTo(int step)
	{
		_step = step;
		_advanceIn = -1f;
		var s = Now;
		if (s.Coins > 0) _coins = Mathf.Max(_coins, s.Coins);
		// A place step must always be affordable.
		if (s.Type == "place") _coins = Mathf.Max(_coins, GameData.Towers.First(t => t.Id == s.Bug).Cost);
		if (s.Type == "end") Save.TutorialDone = true;
		Render();
	}

	void SkipTutorial()
	{
		Save.TutorialDone = true;
		Leave();
	}

	/// <summary>Back: during the tutorial it asks first, so one slip does not throw it away.</summary>
	void TryLeave()
	{
		if (_net != null) { AskLeave(); return; }
		if (!_tutorial || Now.Type == "end") { Leave(); return; }
		_skipPopup = true;
		Render();
	}

	// ------------------------------------------------------------ rules the yard asks about

	bool TutorialAllows(TowerDef def) => !_tutorial || Now.FreeShop || (Now.Type == "place" && Now.Bug == def.Id && !Waiting);

	string? TutorialSpotProblem(Vector2 at)
		=> _tutorial && Now.Type == "place" && at.DistanceTo(SpotOf(Now)) > SpotReach ? "Drop it in the glowing circle" : null;

	void TutorialPlaced()
	{
		if (_tutorial && Now.Type == "place") _advanceIn = 0.7f;
	}

	void StartTutorialRound()
	{
		if (!CanStartRound) return;
		_queue.Clear();
		_queue.AddRange(Now.Bubbles.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(ParseBubble));
		_wave++;
		_toSpawn = _queue.Count;
		_spawnTimer = 0f;
		_roundRunning = true;
		Sound.Play(Sfx.RoundStart);
	}

	static Bubble ParseBubble(string token)
	{
		bool mirage = token[0] == 'M';
		if (mirage) token = token.Substring(1);
		return new Bubble
		{
			Kind = token[0] == 'F' ? BubbleKind.Froth : BubbleKind.Drifter,
			Layers = int.Parse(token.Substring(1)),
			Mirage = mirage,
		};
	}

	void TutorialLeak()
	{
		if (!_tutorial || _leakSeen) return;
		_leakSeen = _leakPopup = true;
	}

	// ------------------------------------------------------------ per frame

	void UpdateTutorial(float dt)
	{
		if (_leakPopup && !_dim.Visible) Render();
		if (!Paused)
		{
			if (_roundRunning && _toSpawn == 0 && _bubbles.Count == 0 && _born.Count == 0)
			{
				_roundRunning = false;
				_advanceIn = 0.9f;
			}
			else if (Waiting && (_advanceIn -= dt) <= 0f) GoTo(_step + 1);
		}

		string hint = _roundRunning ? Now.Running : Now.Hint;
		_hintBox.Visible = !Paused && !Waiting && _selected == null && hint != "" && Now.Type is "place" or "round";
		if (_hintBox.Visible)
		{
			_hintLabel.Text = hint;
			_hintBox.ResetSize();
			_hintBox.Position = new Vector2((Size.X - StripWidth - _hintBox.Size.X) / 2f, Size.Y - _hintBox.Size.Y - 18f);
		}
		if (_popup != null)
		{
			_popup.ResetSize();
			_popup.Position = new Vector2((Size.X - StripWidth - _popup.Size.X) / 2f, (Size.Y - _popup.Size.Y) / 2f);
		}
		_marker.QueueRedraw();
	}

	/// <summary>Pulsing outlines on whatever the player should look at or touch next.</summary>
	void DrawMarker(CanvasItem c)
	{
		float pulse = 0.5f + 0.5f * Mathf.Sin(Time * 5f);
		var gold = new Color("ffd23f");
		var outer = Box(Colors.Transparent, Ink, 11, 24);
		var inner = Box(Colors.Transparent, gold, 6, 22);
		outer.DrawCenter = inner.DrawCenter = false;
		void Frame(Rect2 rect)
		{
			var r = rect.Grow(5f + 6f * pulse);
			c.DrawStyleBox(outer, r.Grow(2.5f));
			c.DrawStyleBox(inner, r);
		}

		if (Paused)
		{
			if (!_skipPopup && !_leakPopup && Now.Highlight == "stats") Frame(new Rect2(_stats.Position, _stats.Size));
			return;
		}
		if (Waiting || _roundRunning) return;
		if (Now.Type == "round") Frame(new Rect2(_waveBtn.Position, _waveBtn.Size));
		if (Now.Type != "place") return;

		var (tile, def) = _tiles.First(t => t.def.Id == Now.Bug);
		if (_dragDef == null) Frame(new Rect2(_strip.Position + tile.Position, tile.Size));
		var at = _world.Position + SpotOf(Now) * _world.Scale.X;
		float radius = (def.Footprint + 10f + 8f * pulse) * _world.Scale.X;
		c.DrawCircle(at, radius, new Color(gold, 0.25f));
		c.DrawArc(at, radius, 0, Mathf.Tau, 48, Ink, 11f, true);
		c.DrawArc(at, radius, 0, Mathf.Tau, 48, gold, 6f, true);
		if (_dragDef != null) return;
		var tip = at - new Vector2(0, radius + 12f + 10f * pulse);
		var arrow = new[] { tip, tip + new Vector2(-24, -34), tip + new Vector2(24, -34) };
		c.DrawColoredPolygon(arrow, gold);
		c.DrawPolyline(new[] { arrow[0], arrow[1], arrow[2], arrow[0] }, Ink, 4f, true);
	}

	// ------------------------------------------------------------ popups

	/// <summary>Shows the popup the current state calls for, or none.</summary>
	void Render()
	{
		_popup?.QueueFree();
		_popup = null;
		var s = _skipPopup ? SkipStep : _leakPopup ? LeakStep : Now.Type is "popup" or "end" ? Now : null;
		_dim.Visible = s != null;
		if (s == null) return;
		Select(null);
		CancelDrag();

		var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		card.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), new Color("8a6a3a"), 5, 28, 36f));
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 16);
		card.AddChild(col);
		col.AddChild(Words(s.Title, 46, Ink));
		if (s.Art != "") col.AddChild(Illustration(s.Art));
		var body = new Label { Text = s.Body, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(CardTextWidth, 0), HorizontalAlignment = HorizontalAlignment.Center };
		body.AddThemeFontSizeOverride("font_size", 30);
		body.AddThemeColorOverride("font_color", Ink);
		col.AddChild(body);

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 28);
		col.AddChild(row);
		void Button(string text, bool primary, System.Action act)
		{
			var b = TextButton(text, primary ? 32 : 26, new Color(primary ? "ffc83d" : "efe0b6"), new Color("3a2606"), new Vector2(primary ? 260 : 220, 84));
			b.Pressed += act;
			row.AddChild(b);
		}

		if (_skipPopup)
		{
			Button("Skip tutorial", false, SkipTutorial);
			Button("Keep going", true, () => { _skipPopup = false; Render(); });
		}
		else if (_leakPopup) Button(s.Button, true, () => { _leakPopup = false; Render(); });
		else if (s.Type == "end")
		{
			Button("Go to the garden", false, Leave);
			Button("Play Meadow Loop", true, () =>
			{
				// After a replay there may be a game waiting on that map: carry it on rather than overwrite it.
				ResumeRequested = RunStore.Has(Save.Map);
				GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
			});
		}
		else
		{
			Button("Skip tutorial", false, TryLeave);
			Button(s.Button, true, () => GoTo(_step + 1));
		}

		_popup = card;
		_dim.AddChild(card);
	}

	/// <summary>The picture on a popup: live bubbles drawn large, or bug art.</summary>
	Control Illustration(string art)
	{
		var box = new Control { CustomMinimumSize = new Vector2(CardTextWidth, art == "team" ? 250 : 160), MouseFilter = MouseFilterEnum.Ignore };
		float mid = CardTextWidth / 2f;
		var bubbles = new List<(Bubble bubble, Vector2 at)>();
		void Show(float x, int layers, BubbleKind kind = BubbleKind.Drifter, bool mirage = false, bool hazy = false)
		{
			var b = new Bubble { Kind = kind, Layers = layers, Mirage = mirage };
			if (hazy) b.TickPhase(2.3f, wet: false);
			bubbles.Add((b, new Vector2(x, 62f)));
		}
		void Caption(string text, float x, float y, float width)
		{
			var l = Words(text, 24, Ink);
			l.Position = new Vector2(x - width / 2f, y);
			l.Size = new Vector2(width, 32);
			box.AddChild(l);
		}
		void Bug(string id, float x, float y, float size)
		{
			box.AddChild(new TextureRect { Texture = GameData.Icon(id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Position = new Vector2(x - size / 2f, y), Size = new Vector2(size, size), MouseFilter = MouseFilterEnum.Ignore });
		}

		switch (art)
		{
			case "drifter":
				Show(mid, 1);
				break;
			case "layers":
				for (int i = 0; i < 5; i++)
				{
					Show(mid + (i - 2) * 130f, i + 1);
					Caption((i + 1).ToString(), mid + (i - 2) * 130f, 118f, 80f);
				}
				break;
			case "froth":
				Show(150f, 3, BubbleKind.Froth);
				for (int i = 0; i < Bubble.FrothChildren; i++) Show(420f + i * 100f, 2);
				Caption("Froth, 3 layers", 150f, 118f, 240f);
				Caption("3 Drifters, 2 layers each", 520f, 118f, 340f);
				break;
			case "mirage":
				Show(mid - 120f, 3, mirage: true);
				Show(mid + 120f, 3, mirage: true, hazy: true);
				Caption("Solid", mid - 120f, 118f, 160f);
				Caption("Hazy", mid + 120f, 118f, 160f);
				break;
			case "team":
				(string id, string does)[] team =
				{
					("dragonfly", "Dragonfly slows"), ("firefly", "Firefly beams"), ("mosquito", "Mosquito snipes"),
					("mantis", "Mantis sweeps"), ("snail", "Snail leaves slime"), ("cricket", "Cricket boosts"),
				};
				for (int i = 0; i < team.Length; i++)
				{
					float x = mid + (i % 3 - 1) * 240f, y = i / 3 * 125f;
					Bug(team[i].id, x, y, 90f);
					Caption(team[i].does, x, y + 88f, 230f);
				}
				break;
			default:
				Bug(art, mid, 0f, 160f);
				break;
		}

		box.AddChild(new Painter(c =>
		{
			foreach (var (bubble, at) in bubbles)
			{
				c.DrawSetTransform(at, 0f, Vector2.One * 3.2f);
				bubble.Draw(c);
			}
			c.DrawSetTransform(Vector2.Zero);
			if (art != "froth") return;
			c.DrawLine(new Vector2(235, 62), new Vector2(330, 62), Ink, 9f, true);
			c.DrawColoredPolygon(new[] { new Vector2(358, 62), new Vector2(322, 40), new Vector2(322, 84) }, Ink);
		}));
		return box;
	}
}
