using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The playable yard: one map, free placement, the bugs, rounds, and layered bubbles (Drifter, Froth,
/// Warden, Gloop, Skimmer, Mender and the Mirage trait).
/// What the bugs do to bubbles is in Battle.Combat.cs, day and night in Battle.Night.cs.
/// </summary>
public partial class Battle : Control
{
	const float BubbleSpeed = 105f, StripWidth = 260f, DragLift = 110f;
	const int SpreadHits = 2;

	static readonly Color Ink = new("3a2a14");
	static readonly Color Cream = new("fff6e4");

	MapData _map = null!;
	Node2D _world = null!, _towerLayer = null!;
	Painter _zoneTint = null!, _puddleLayer = null!, _bubbleLayer = null!, _rangeLayer = null!, _overlay = null!;
	public Fx Ground { get; private set; } = null!;
	public Fx Air { get; private set; } = null!;
	public float Time { get; private set; }

	readonly List<Tower> _towers = new();
	readonly List<Bubble> _bubbles = new();
	/// <summary>Bubbles a Froth just split into. Held back so the list never changes while it is walked.</summary>
	readonly List<Bubble> _born = new();
	/// <summary>Bug types that have used their tier 6 this run.</summary>
	readonly Dictionary<string, int> _capstones = new();
	readonly List<(Button button, Tower tower, int path)> _buys = new();

	int _coins { get => Me.Coins; set => Me.Coins = value; }
	int _lives, _pops, _wave, _toSpawn, _overruns;
	float _spawnTimer;
	/// <summary>The last round has been cleared.</summary>
	bool _won;

	TowerDef? _dragDef;
	Tower? _ghost, _selected;
	Vector2 _dragStart;
	string? _why;

	Font _font = null!;
	FontVariation _bold = null!;
	Control _hud = null!, _strip = null!;
	PanelContainer _stats = null!, _why_box = null!, _sky = null!;
	PanelContainer? _card;
	/// <summary>The pop count on the open bug card.</summary>
	Label? _cardPops;
	Label _statsLabel = null!, _whyLabel = null!, _skyLabel = null!;
	Button _waveBtn = null!, _backBtn = null!;
	readonly List<(Control tile, TowerDef def)> _tiles = new();
	float _messageLeft;

	// ------------------------------------------------------------ setup

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_font = GD.Load<Font>("res://assets/fonts/Fredoka.ttf");
		_bold = new FontVariation { BaseFont = _font, VariationEmbolden = 0.35f };
		Theme = new Theme { DefaultFont = _font };
		Quality.Load();

		var args = OS.GetCmdlineUserArgs();
		bool resume = ResumeRequested;
		ResumeRequested = false;
		// A co-op game brings its own map, mode, players and build area.
		var net = !TutorialRequested && !SyncRequested && Session.Current is { Phase: Phase.Playing } session ? session : null;
		// The mode picked on the home screen. The tutorial and dev runs play Medium unless --mode says otherwise.
		bool devRun = args.Any(a => a == "--demo" || a.StartsWith("--shot") || a.StartsWith("--sim") || a.StartsWith("--hero"));
		// The tutorial and the bug checks are tuned to their own yard. --map=reed-crossing picks one for a dev run.
		bool check = args.Any(a => a is "--sim=resume" or "--sim=mods" or "--sim=unlocks" or "--sim=towers" or "--sim=heroes" or "--sim=bench" or "--sim=power" or "--sim=build" or "--sim=tutorial");
		string map = args.FirstOrDefault(a => a.StartsWith("--map="))?.Substring(6)
			?? (TutorialRequested || check ? "practice-yard" : devRun ? "meadow-loop" : Save.Map);
		if (net != null) map = net.Setup.Map;
		// Carrying on a saved run takes its map, mode and hero. `--resume=map` does the same for a dev shot.
		string? resumeMap = args.FirstOrDefault(a => a.StartsWith("--resume="))?.Substring(9) ?? (resume ? Save.Map : null);
		var run = resumeMap == null || net != null || TutorialRequested ? null : RunStore.Read(resumeMap);
		if (run != null) map = resumeMap!;
		_mapId = map;
		_map = MapData.Load($"res://data/maps/{map}.json");
		GameData.SelectMode(net?.Setup.Mode ?? run?.GetValue("run", "mode").AsString() ?? args.FirstOrDefault(a => a.StartsWith("--mode="))?.Substring(7) ?? (TutorialRequested || devRun ? GameData.DefaultMode : Save.Mode));
		_lives = GameData.Economy.StartLives;
		if (net != null)
		{
			SeatPlayers(net);
			// Test copies on one computer (--profile) leave the save alone.
			_noSave = Net.Arg("--profile") != null;
		}
		else
		{
			_coins = GameData.Economy.StartCoins;
			_heroDef = GameData.HeroById(run?.GetValue("hero", "id").AsString() ?? args.FirstOrDefault(a => a.StartsWith("--hero="))?.Substring(7) ?? Save.EquippedHero);
			// Dev runs take their mods from --mods only, so they do not change with the save.
			var mods = run?.GetValue("hero", "mods", "").AsString().Split(',') ?? args.FirstOrDefault(a => a.StartsWith("--mods="))?.Substring(7).Split(',')
				?? (args.Any(a => a.StartsWith("--sim") || a.StartsWith("--hero")) ? Array.Empty<string>() : Save.EquippedMods(_heroDef.Id));
			_heroMods = GameData.ModsFor(_heroDef, mods);
			_noSave = args.Any(a => a == "--demo" || a.StartsWith("--shot") || a.StartsWith("--sim") || a.StartsWith("--hero"));
		}
		_lifetime = Save.TotalPops;
		_world = new Node2D();
		AddChild(_world);
		_world.AddChild(BuildMap());
		_world.AddChild(_zoneTint = new Painter(DrawZoneTint));
		_world.AddChild(_puddleLayer = new Painter(DrawPuddles));
		_world.AddChild(Ground = new Fx());
		_world.AddChild(BuildDarkness());
		_world.AddChild(_rangeLayer = new Painter(DrawRanges));
		BuildBubbleLayers();
		_world.AddChild(_towerLayer = new Node2D());
		_world.AddChild(_overlay = new Painter(c => { foreach (var t in _towers) t.DrawOverlay(c); DrawGlooped(c); DrawWounds(c); DrawMoving(c); DrawShots(c); DrawUnlocks(c); DrawOwners(c); }));
		_world.AddChild(Air = new Fx());
		Ground.Wrap = Air.Wrap = Credited;

		BuildHud();
		// The scripted players never have the buttons: they take up ground.
		BuildSpeedButtons(net != null ? net.Setup.TimePack && net.IsHost : (Save.TimePack || args.Contains("--timepack")) && !args.Any(a => a.StartsWith("--sim")));
		if (net != null) BuildCoopHud();
		Resized += Relayout;
		Relayout();
		if (run != null) RestoreRun(run);
		if (net != null)
		{
			// A phone that sleeps drops out of the game.
			DisplayServer.ScreenSetKeepOn(true);
			StartBot();
			return;
		}
		if (TutorialRequested)
		{
			TutorialRequested = false;
			StartTutorial();
		}
		if (SyncRequested)
		{
			SyncRequested = false;
			RunSyncTest(quit: false);
			return;
		}
		DevHooks();
	}

	void Relayout()
	{
		float W = Size.X, H = Size.Y;
		float s = Mathf.Min(W / MapData.Width, H / MapData.Height);
		_world.Scale = new Vector2(s, s);
		_world.Position = new Vector2((W - MapData.Width * s) / 2f, (H - MapData.Height * s) / 2f);
		CoverScreen();
		LayoutHud();
	}

	/// <summary>Map x where the bug shop starts: nothing can be built under it.</summary>
	float PlayRight => Mathf.Min(MapData.Width, ((Size.X - StripWidth) - _world.Position.X) / _world.Scale.X);

	// ------------------------------------------------------------ per frame

	public override void _Process(double delta)
	{
		float dt = Mathf.Min((float)delta, 0.05f);
		if (_net != null) PlayTurns((float)delta);
		else if (Paused)
		{
			Time += dt;
			// Bugs keep breathing. Shots only finish when there is nothing left for them to hit.
			foreach (var t in _towers) t.Animate(dt);
			if (_bubbles.Count == 0)
			{
				UpdateShots(dt);
				Ground.Update(dt);
				Air.Update(dt);
			}
		}
		// Reading the guide stops a solo game. Nothing can be done in the garden meanwhile.
		else if (_held || _guide != null || _lost) Hold(dt);
		else
		{
			// 2x is two ordinary steps, so fast play follows exactly the same rules. So is each frame at
			// 30 a second, which keeps a match the same as at 60.
			int parts = Quality.Fps == 30 ? Mathf.Clamp(Mathf.RoundToInt(dt * 60f), 1, 3) : 1;
			for (int step = 0; step < (_fast ? 2 : 1) * parts; step++)
			{
				Time += dt / parts;
				Simulate(dt / parts);
			}
		}
		UpdateSky(dt);
		UpdateLanes();
		WatchScreen();

		_zoneTint.QueueRedraw();
		_puddleLayer.QueueRedraw();
		_bossLayer.QueueRedraw();
		_bubbleLayer.QueueRedraw();
		_rangeLayer.QueueRedraw();
		_overlay.QueueRedraw();
		UpdateHud(dt);
		if (_net != null) UpdateCoopHud();
		if (_tutorial) UpdateTutorial(dt);
	}

	void Simulate(float dt)
	{
		UpdateWave(dt);
		UpdateBubbles(dt);
		UpdateBosses(dt);
		UpdatePuddles(dt);
		UpdateBuffs();
		UpdateLight();
		UpdateHero(dt);
		foreach (var t in _towers)
		{
			_by = t;
			t.Update(dt, this);
		}
		_by = null;
		UpdateShots(dt);
		UpdateUnlocks(dt);
		_ghost?.Animate(dt);
		for (int i = _towers.Count - 1; i >= 0; i--)
			if (_towers[i].Gone) RemoveBug(i);
		Ground.Update(dt);
		Air.Update(dt);
		AddBorn();
		UpdateRoundEnd();
		AutoContinue();
	}

	void RemoveBug(int i)
	{
		if (_towers[i] == _selected) Select(null);
		_towers[i].QueueFree();
		_towers.RemoveAt(i);
	}

	void UpdateWave(float dt)
	{
		if (_toSpawn <= 0 && _bossPending == null) return;
		_spawnTimer -= dt;
		if (_spawnTimer > 0f) return;
		// The boss walks in once enough of its escort has come.
		if (_bossPending != null && _toSpawn <= _bossAtLeft)
		{
			SpawnBoss(_bossPending);
			_bossPending = null;
			_spawnTimer = 1.5f;
			return;
		}
		_spawnTimer = _tutorial ? Now.Gap : SpawnGap();
		var b = _tutorial ? _queue[_queue.Count - _toSpawn] : NextBubble(_waveSize - _toSpawn);
		Send(b, _waveSize - _toSpawn);
		_toSpawn--;
	}

	static int WaveSize(int wave) => GameData.Waves.SizeOf(wave);

	static int WardenLayers(int wave) => GameData.Waves.WardenLayers(wave);

	/// <summary>Wardens arrive here (a day round, after the first nights) and get a layer more every eight rounds.</summary>
	const int WardenFrom = 31;

	/// <summary>
	/// Placeholder wave mix: layers climb with the wave, Froth joins at wave 2 and Mirage at wave 3.
	/// From wave 31, every eighth bubble is a Warden (never a Froth or Mirage).
	/// </summary>
	static Bubble WaveBubble(int wave, int i)
	{
		if (wave >= WardenFrom && GameData.Waves.IsWarden(wave, i))
			return new Bubble { Kind = BubbleKind.Warden, Layers = WardenLayers(wave) };
		int layers = GameData.Waves.LayersAt(wave, i);
		if (GameData.Waves.SpecialAt(wave, i) is { } special)
			return new Bubble { Kind = special.BubbleKind, Layers = Mathf.Max(1, Mathf.RoundToInt(layers * special.LayersMul)), Mirage = wave >= 3 && i % 6 == 3 };
		bool froth = wave >= 2 && i % 5 == 4;
		return new Bubble
		{
			Kind = froth ? BubbleKind.Froth : BubbleKind.Drifter,
			Layers = froth ? Mathf.Max(2, layers) : layers,
			Mirage = wave >= 3 && i % 6 == 3,
		};
	}

	void UpdateBubbles(float dt)
	{
		foreach (var p in _puddles) p.Busy = 0;
		foreach (var b in _bubbles)
		{
			if (b.Dead) continue;
			float status = b.TickStatus(dt);
			var (patch, popRate, wearer) = Soak(b, dt, out bool wet);
			if (_moonLeft > 0f) { wet = true; b.Mark(0.2f, _moonSeat); }
			b.TickPhase(dt, wet);
			b.GlowMark = b.GlowTime > 0f ? _moonDust : 0f;
			UpdateSpecial(b, dt, status);
			// Numbing Venom: poisoned bubbles drag their feet.
			float numb = b.VenomBy?.Buff("numb") ?? 0f;
			// Numbed or softened, it is under Vex's debuff: what it loses counts for the hero.
			if (b.VenomBy is { } vex && (numb > 0f || vex.Buff("soften") > 0f)) b.Mark(0.2f, vex.SeatNo);
			b.Velocity = BubbleSpeed * b.SpeedMul * status * patch * (1f - numb);
			b.Dist += b.Velocity * dt;
			b.Pos = b.Lane.At(b.Dist);
			if (b.BurnTime > 0f)
			{
				if (b.BurnDps > popRate) wearer = b.BurnBy;
				popRate = Mathf.Max(popRate, b.BurnDps);
				if (b.BurnSpread > 0f && !b.Spread)
					{
					// A fire jumps once, to a few neighbours, and the ones it catches do not pass it on.
					var near = InRange(b.Pos, b.BurnSpread).Where(o => o != b && o.BurnTime <= 0f).Take(SpreadHits).ToList();
					foreach (var other in near)
					{
						other.Spread = true;
						other.Burn(b.BurnDps, b.BurnTime, 0f, b.BurnBy);
						// A fire that jumps takes its glow with it.
						other.Glow(b.GlowTime);
					}
					b.Spread = near.Count > 0;
				}
			}
			b.Flash = Mathf.Max(0f, b.Flash - dt * 5f);
			// An Assassin Bug's wounds bleed layers away.
			if (b.Wounds > 0 && !b.Hazy)
			{
				_by = b.WoundBy;
				Pop(b, b.BleedRate * dt, new Color("e0242c"), quiet: true);
			}
			b.TickWounds(dt);
			if (popRate > 0f && !b.Dead)
			{
				_by = wearer;
				Pop(b, popRate * dt, Colors.White, quiet: true);
			}
			if (b.Poisoned && !b.Dead && !b.Hazy)
			{
				// Night Venom: a poisoned bubble can be seen in the dark. Numbing Venom gives that up.
				if (numb <= 0f) b.Glow(0.2f);
				_by = b.VenomBy;
				Pop(b, b.VenomRate * dt, new Color("b6e618"), quiet: true);
			}
			_by = null;
			if (!b.Dead && b.Dist >= b.Lane.Length)
			{
				b.Dead = true;
				Sound.Play(Sfx.LifeLost);
				// A boss that reaches the end ends the run, whatever lives are left.
				if (b.IsBoss) { _lives = 0; _leakedBoss = b.Boss!.Name; }
				// Dot's ward stops a leak costing anything, and her charm takes lives off each one.
				else if (_wardLeft <= 0f) _lives -= Math.Max(0, b.LayersInside - LeakRelief);
				// The tutorial cannot be lost.
				if (_tutorial) _lives = Math.Max(1, _lives);
				TutorialLeak();
			}
		}
		_bubbles.RemoveAll(b => b.Dead);
		AddBorn();
		if (_lives <= 0) Lose();
	}

	/// <summary>An overrun ends the run: bugs, coins and rounds all go back to the start.</summary>
	void Restart()
	{
		BankHeroPops();
		foreach (var seat in _seats)
			if (seat != null) (seat.Hero, seat.Banked, seat.Ready) = (null, 0, false);
		_targeting = false;
		_moonLeft = _decreeLeft = _ordersLeft = _wardLeft = 0f;
		Select(null);
		foreach (var t in _towers) t.QueueFree();
		_towers.Clear();
		_bubbles.Clear();
		_born.Clear();
		_turns.Clear();
		_openCount = 0;
		_shots.Clear();
		_met.Clear();
		_moonDust = 0f;
		ClearUnlocks();
		// Shots still in the air must not land in the new game.
		Air.Clear();
		Ground.Clear();
		_puddles.Clear();
		_capstones.Clear();
		_roundLive = false;
		_won = false;
		SetHeld(false);
		CloseEnd();
		_toSpawn = _wave = _pops = _bankedPops = 0;
		_bossPending = null;
		_bossName = null;
		_bossSeen = false;
		_lightMul = 1f;
		_bank = _income = 0f;
		ShareStartCoins();
		_lives = GameData.Economy.StartLives;
		_overruns++;
		// The run is over. The one that starts now is saved like any other.
		if (Saves) RunStore.Delete(_mapId);
		_leakedBoss = null;
	}

	void SendWave()
	{
		// The point a resume comes back to.
		SaveRun(sending: true);
		foreach (var seat in _seats)
			if (seat != null) seat.Ready = false;
		_wave++;
		PrepareWave();
		Sound.Play(Sfx.RoundStart);
	}

	void AddBorn()
	{
		foreach (var b in _born) b.Pos = b.Lane.At(b.Dist);
		_bubbles.AddRange(_born);
		_born.Clear();
	}

	// ------------------------------------------------------------ used by the bugs

	/// <summary>Bubbles a bug can reach. Hazy Mirages only show to zone bugs, which can lay foam ahead of them.</summary>
	public IEnumerable<Bubble> InRange(Vector2 at, float range, float minRange = 0f, bool hazyToo = false)
		=> _bubbles.Where(b =>
		{
			if (b.Dead || (b.Hazy && !hazyToo && !Hittable(b))) return false;
			float d = b.Pos.DistanceTo(at);
			return d <= range + (b.IsBoss ? b.BossRadius : Bubble.Radius * 0.5f) && d >= minRange;
		});

	/// <summary>A point on the first lane, for the dev checks, which play on a single track.</summary>
	public Vector2 PointAlong(float dist) => _map.Lanes[0].At(dist);
	/// <summary>Where a bubble will be in a little while, for lobbed shots.</summary>
	public Vector2 PointAhead(Bubble b, float seconds) => b.Lane.At(b.Dist + b.Velocity * seconds);

	// ------------------------------------------------------------ drawing

	void DrawZoneTint(CanvasItem c)
	{
		if (_dragDef == null) return;
		float a = 0.2f + 0.08f * Mathf.Sin(Time * 6f);
		// Ponds show as open water to a bug that can stand on them.
		foreach (var z in _map.Zones) c.DrawColoredPolygon(z.Poly, _dragDef.Swims && z.Kind == "pond" ? new Color(0.75f, 0.95f, 1f, a + 0.15f) : new Color(1f, 0.23f, 0.16f, a));
		foreach (var lane in _map.Lanes) c.DrawPolyline(lane.Curve.GetBakedPoints(), new Color(1f, 0.23f, 0.16f, a), _map.TrackWidth, true);
	}

	void DrawRanges(CanvasItem c)
	{
		var t = _ghost ?? _selected ?? (_targeting ? Bug(_moveBug) ?? _hero : null);
		if (t == null) return;
		// A hunter's range is the whole track, which says nothing: show what it is after instead.
		if (t.Hunts && _ghost == null)
		{
			if (t.Prey is { Dead: false } prey) c.DrawDashedLine(t.Position, prey.Pos, new Color(1f, 0.4f, 0.35f, 0.9f), 5f, 16f);
			return;
		}
		var color = _ghost == null ? Colors.White : _why == null ? new Color("6dff6d") : new Color("ff5a4a");
		float range = t is Hero h ? h.Reach : t.Range;
		if (range > 0f) c.DrawCircle(t.Position, range, new Color(color, 0.12f));
		for (int i = 0; i < 40 && range > 0f; i++)
			c.DrawArc(t.Position, range, Mathf.Tau * i / 40f, Mathf.Tau * (i + 0.55f) / 40f, 6, new Color(color, 0.85f), 4f, true);
		c.DrawArc(t.Position, t.Def.Footprint, 0, Mathf.Tau, 48, color, 5f, true);
		if (t.Def.MinRange > 0f) c.DrawArc(t.Position, t.Def.MinRange, 0, Mathf.Tau, 48, new Color(color, 0.5f), 3f, true);
	}

	// ------------------------------------------------------------ placement

	Vector2 ToMap(Vector2 screen) => (screen - _world.Position) / _world.Scale.X;

	/// <summary>Why a bug cannot stand here, or null. The map's rules, plus the buttons drawn over it.</summary>
	public string? SpotProblem(Vector2 at, float r, Tower? self = null, bool swims = false)
	{
		// Co-op and the phone check: the answer must not depend on this screen's shape.
		if (_area is { } area)
		{
			bool Covered(float[] x) => new Rect2(x[0], x[1], x[2], x[3]).Grow(r * 0.6f).HasPoint(at);
			if (area.Blocked.Any(Covered)) return "Under someone's buttons";
			if (_bossName != null && area.BossBars.Any(Covered)) return "Under the boss bar";
			return _map.Blocked(at, r, area.Right, _towers.Where(t => t != self), swims);
		}
		foreach (var control in new Control[] { _stats, _waveBtn, _autoBtn, _sky, _pauseBtn, _fastBtn })
		{
			if (!control.Visible) continue;
			var rect = new Rect2(ToMap(control.Position), control.Size / _world.Scale.X);
			if (rect.Grow(r * 0.6f).HasPoint(at)) return "Under the buttons";
		}
		if (BossBarBlocks(at, r)) return "Under the boss bar";
		return _map.Blocked(at, r, PlayRight, _towers.Where(t => t != self), swims) ?? TutorialSpotProblem(at);
	}

	void StartDrag(TowerDef def, Vector2 screen)
	{
		if (_dragDef != null) return;
		if (!Open(def)) { Message($"Pop {def.UnlockPops - _lifetime:N0} more layers to unlock the {def.Name}"); return; }
		if (!TutorialAllows(def)) { Message("Not that one yet"); return; }
		if (_coins < CostOf(def)) { Message($"Not enough coins for {def.Name}"); return; }
		Select(null);
		_targeting = false;
		_dragDef = def;
		_dragStart = screen;
		_ghost = Build(def, Me);
		_ghost.IsGhost = true;
		_ghost.Modulate = new Color(1, 1, 1, 0.88f);
		_towerLayer.AddChild(_ghost);
		MoveDrag(screen);
	}

	void MoveDrag(Vector2 screen)
	{
		if (_ghost == null || _dragDef == null) return;
		_ghost.Position = ToMap(screen - new Vector2(0, DragLift));
		_ghost.Wet = _dragDef.Swims && _map.OnWater(_ghost.Position);
		_why = SpotProblem(_ghost.Position, _dragDef.Footprint, swims: _dragDef.Swims);
	}

	void EndDrag(Vector2 screen)
	{
		if (_dragDef == null || _ghost == null) return;
		MoveDrag(screen);
		var def = _dragDef;
		bool overShop = screen.X > Size.X - StripWidth;
		var spot = _ghost.Position;
		string? why = _why;
		CancelDrag();
		// Put back in the shop. A plain tap there opens the guide: see ShopRelease.
		if (overShop) return;
		if (why != null) { Refuse(why); return; }
		Do(new Act { T = "place", S = def is HeroDef ? "hero" : def.Id, X = spot.X, Y = spot.Y });
	}

	void CancelDrag()
	{
		_ghost?.QueueFree();
		_ghost = null;
		_dragDef = null;
		_why = null;
	}

	static Tower Build(TowerDef def, Seat seat) => def is HeroDef hero ? new Hero(hero, seat.Mods) : new Tower(def);

	Tower Place(TowerDef def, Vector2 at, Seat? seat = null)
	{
		seat ??= Me;
		int cost = CostOf(def, seat);
		seat.Coins -= cost;
		var t = Build(def, seat);
		(t.Position, t.Spent, t.Id, t.SeatNo) = (at, cost, ++_nextId, seat.Index);
		if (t is Hero placed) seat.Hero = placed;
		_towers.Add(t);
		_towerLayer.AddChild(t);
		t.DropIn();
		Air.Ring(at, def.Footprint * 2.2f, Colors.White, 0.45f, 6f);
		return t;
	}

	void SellSelected()
	{
		if (_selected == null) return;
		int id = _selected.Id;
		Select(null);
		Do(new Act { T = "sell", I = id });
	}

	void Sell(Tower t, Seat seat)
	{
		int back = t.SellValue;
		if (_selected == t) Select(null);
		seat.Coins += back;
		t.Sell();
		Air.Coins(t.Position);
		if (seat == Me) Sound.Play(Sfx.BugSell);
		if (seat == Me) Message($"Sold for {back} coins");
	}

	public override void _Input(InputEvent e)
	{
		// A finger that wandered was dragging, even if it comes back to where it started.
		if (_tapped != null && e is InputEventMouseMotion moved && moved.Position.DistanceTo(_tappedAt) >= TapSlop)
		{
			_tapped = null;
			// Dragging a bug that cannot be had. A plain tap on it only opens its guide, so that is not refused.
			if (_dragDef == null) Sound.Play(Sfx.NotAllowed);
		}
		if (_dragDef == null) return;
		if (e is InputEventMouseMotion m) MoveDrag(m.Position);
		else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } up) EndDrag(up.Position);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (_dragDef != null || e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mb) return;
		var at = ToMap(mb.Position);
		if (_targeting) { AimAbility(at); return; }
		Select(_towers.Where(t => t.Position.DistanceTo(at) < t.Def.Footprint * 1.4f).OrderBy(t => t.Position.DistanceTo(at)).FirstOrDefault());
	}

	public override void _Notification(int what)
	{
		// Android may close a paused app without warning.
		if (what == NotificationApplicationPaused) BankHeroPops();
		if (what == NotificationApplicationResumed && _atlas != null) Rebake();
		// 1007 = NOTIFICATION_WM_GO_BACK_REQUEST (Android Back button / gesture)
		if (what != 1007) return;
		if (CloseGuide()) return;
		if (_net != null && CloseCoopPopup()) return;
		if (_dragDef != null) CancelDrag();
		else if (_targeting) { _targeting = false; _messageLeft = 0f; }
		else if (_skipPopup) { _skipPopup = false; Render(); }
		else if (_selected != null) Select(null);
		else TryLeave();
	}

	void Leave()
	{
		BankHeroPops();
		if (Saves && !_won && RunStore.Info(_mapId) is { } saved) Home.ArrivalNote = $"Game saved. Continue from round {saved.Round} on the Solo map.";
		// While disconnected the seat is kept, so "Rejoin your match" still works.
		_net?.Close(leaving: _net.Offline == false);
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Home.tscn");
	}

	// ------------------------------------------------------------ HUD

	static StyleBoxFlat Box(Color bg, Color border, int borderWidth, int radius, float margin = 0f)
	{
		var sb = new StyleBoxFlat { BgColor = bg, BorderColor = border };
		sb.SetBorderWidthAll(borderWidth);
		sb.SetCornerRadiusAll(radius);
		sb.ContentMarginLeft = sb.ContentMarginRight = margin;
		sb.ContentMarginTop = sb.ContentMarginBottom = margin * 0.5f;
		return sb;
	}

	Label Words(string text, int size, Color color)
	{
		var l = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
		l.AddThemeFontOverride("font", _bold);
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeColorOverride("font_color", color);
		return l;
	}

	Button TextButton(string text, int size, Color bg, Color fg, Vector2 min)
	{
		var b = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = min };
		b.AddThemeFontOverride("font", _bold);
		b.AddThemeFontSizeOverride("font_size", size);
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(n, fg);
		var sb = Box(bg, bg.Darkened(0.35f), 3, 18, 18f);
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) b.AddThemeStyleboxOverride(n, sb);
		return b;
	}

	void BuildHud()
	{
		_hud = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_hud.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_hud);

		var dark = new Color(0.094f, 0.133f, 0.055f, 0.85f);
		_stats = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		_stats.AddThemeStyleboxOverride("panel", Box(dark, new Color("e6c277"), 3, 999, 26f));
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 26);
		_stats.AddChild(row);
		var back = new Button { Text = "Back", Flat = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(96, 62) };
		back.AddThemeFontOverride("font", _bold);
		back.AddThemeFontSizeOverride("font_size", 30);
		foreach (var n in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) back.AddThemeColorOverride(n, new Color("ffd97a"));
		var empty = new StyleBoxEmpty();
		foreach (var n in new[] { "normal", "hover", "pressed", "focus" }) back.AddThemeStyleboxOverride(n, empty);
		back.Pressed += TryLeave;
		row.AddChild(back);
		_backBtn = back;
		_statsLabel = Words("", 28, Cream);
		row.AddChild(_statsLabel);
		_hud.AddChild(_stats);

		_waveBtn = TextButton("Send round 1", 30, new Color("ffc83d"), new Color("3a2606"), new Vector2(250, 80));
		_waveBtn.Pressed += () =>
		{
			if (_tutorial) { StartTutorialRound(); return; }
			if (RoundRunning || _won) return;
			if (_net != null) Do(new Act { T = "ready", V = Me.Ready ? 0 : 1 });
			else SendWave();
		};
		_hud.AddChild(_waveBtn);
		BuildAutoButton();
		BuildBossBar();

		_sky = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
		_sky.AddThemeStyleboxOverride("panel", Box(dark, new Color("e6c277"), 3, 999, 22f));
		_skyLabel = Words("", 24, Cream);
		_sky.AddChild(_skyLabel);
		_hud.AddChild(_sky);

		_why_box = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		_why_box.AddThemeStyleboxOverride("panel", Box(new Color(0.23f, 0.14f, 0.06f, 0.94f), new Color("e6c277"), 3, 999, 30f));
		_whyLabel = Words("", 28, new Color("fff6d8"));
		_why_box.AddChild(_whyLabel);
		_hud.AddChild(_why_box);

		var panel = new Panel { MouseFilter = MouseFilterEnum.Stop };
		panel.AddThemeStyleboxOverride("panel", Box(new Color("efe0b6"), new Color("8a6a3a"), 4, 18));
		_strip = panel;
		_hud.AddChild(_strip);
		foreach (var def in GameData.Towers)
		{
			var tile = new Panel { MouseFilter = MouseFilterEnum.Stop, TooltipText = "" };
			tile.AddThemeStyleboxOverride("panel", Box(new Color("fff8e6"), new Color("b99a62"), 3, 16));
			var icon = new TextureRect { Texture = GameData.Icon(def.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
			var cost = Words(CostOf(def).ToString(), 24, Ink);
			tile.AddChild(icon);
			tile.AddChild(cost);
			// Two-word names ("Bombardier Beetle") take a line per word to fit the tile.
			var title = Words(def.Name.Replace(' ', '\n'), 19, Ink);
			title.AddThemeConstantOverride("line_spacing", -5);
			title.VerticalAlignment = VerticalAlignment.Bottom;
			tile.AddChild(title);
			var d = def;
			tile.GuiInput += e =>
			{
				if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) return;
				if (mb.Pressed) ShopPress(d, mb.GlobalPosition);
				else ShopRelease(mb.GlobalPosition);
			};
			_strip.AddChild(tile);
			_tiles.Add((tile, def));
		}
		BuildHeroTile();
	}

	void LayoutHud()
	{
		float W = Size.X, H = Size.Y;
		_stats.Position = new Vector2(20, 14);
		_waveBtn.Position = new Vector2(24, H - 104);
		_waveBtn.Size = new Vector2(250, 80);
		LayoutSpeedButtons();
		LayoutAutoButton(H);
		LayoutBossBar();
		_sky.Position = new Vector2(24, H - 160);
		_sky.Size = new Vector2(470, 48);
		_strip.Position = new Vector2(W - StripWidth, 6);
		_strip.Size = new Vector2(StripWidth - 6, H - 12);

		// Bugs still locked stay out of sight, except the next one to earn. Past twelve tiles the shop takes three columns.
		var shown = new List<(Control tile, TowerDef def)>();
		foreach (var entry in _tiles)
		{
			entry.tile.Visible = ShopShows(entry.def);
			if (entry.tile.Visible) shown.Add(entry);
		}
		int cols = shown.Count + 1 > 12 ? 3 : 2;
		// The hero's tile takes the place after the last bug.
		int rows = (shown.Count + cols) / cols;
		float tw = (_strip.Size.X - 8f * (cols + 1)) / cols, th = (_strip.Size.Y - 8f * (rows + 1)) / rows;
		bool narrow = cols > 2;
		for (int i = 0; i < shown.Count; i++)
		{
			var tile = shown[i].tile;
			tile.Position = new Vector2(8f + (i % cols) * (tw + 8f), 8f + (i / cols) * (th + 8f));
			tile.Size = new Vector2(tw, th);
			// Top to bottom: picture, name, price. Names sit just above the price; a two-line
			// name may run into the blank margin at the bottom of the picture.
			float nameH = narrow ? 36f : 44f, costH = narrow ? 24f : 28f;
			var icon = tile.GetChild<TextureRect>(0);
			icon.Position = new Vector2(0, 0);
			icon.Size = new Vector2(tw, th - costH - (narrow ? 26f : 34f));
			var title = tile.GetChild<Label>(2);
			title.AddThemeFontSizeOverride("font_size", !narrow ? 19 : shown[i].def.Name.Split(' ').Max(w => w.Length) > 9 ? 12 : 14);
			title.Position = new Vector2(2, th - nameH - costH - 4f);
			title.Size = new Vector2(tw - 4, nameH);
			var cost = tile.GetChild<Label>(1);
			cost.AddThemeFontSizeOverride("font_size", narrow ? 19 : 24);
			cost.Position = new Vector2(0, th - costH - 3f);
			cost.Size = new Vector2(tw, costH);
		}
		int last = shown.Count;
		LayoutHeroTile(new Vector2(8f + (last % cols) * (tw + 8f), 8f + (last / cols) * (th + 8f)), new Vector2(tw, th));
		if (_selected != null) Select(_selected);
	}

	/// <summary>Says why something cannot be done, with the sound for it.</summary>
	void Refuse(string why)
	{
		Sound.Play(Sfx.NotAllowed);
		Message(why);
	}

	void Message(string text)
	{
		_whyLabel.Text = text;
		_messageLeft = 1.6f;
	}

	void UpdateHud(float dt)
	{
		_statsLabel.Text = $"Lives {_lives}    Coins {_coins}    Pops {_pops}";
		bool busy = _tutorial ? !CanStartRound : RoundRunning || _won;
		_waveBtn.Disabled = busy;
		_waveBtn.Modulate = new Color(1, 1, 1, busy ? 0.55f : 1f);
		bool running = _tutorial ? _roundRunning || Now.Type == "end" : busy;
		_sky.Visible = !_tutorial && _waveBtn.Visible;
		if (_sky.Visible)
		{
			_skyLabel.Text = SkyText();
		}
		_waveBtn.Text = running ? $"Round {_wave}" : $"Send round {_wave + 1}";
		if (_net != null) ShowReady(running);
		UpdateSpeedButtons();
		UpdateAutoButton();
		UpdateBossBar();

		foreach (var (tile, def) in _tiles) tile.Modulate = new Color(1, 1, 1, !Open(def) ? 0.7f : _coins >= CostOf(def) && TutorialAllows(def) ? 1f : 0.45f);
		UpdateLockedTile();
		UpdateHeroHud();

		RefreshCard();
		_messageLeft -= dt;
		if (_dragDef != null && _why != null) _whyLabel.Text = _why;
		bool show = _messageLeft > 0f || (_dragDef != null && _why != null);
		_why_box.Visible = show;
		if (show)
		{
			_why_box.ResetSize();
			_why_box.Position = new Vector2((Size.X - StripWidth - _why_box.Size.X) / 2f, 96);
		}
	}

	/// <summary>The card for a placed bug: its three upgrade paths and the sell button.</summary>
	void Select(Tower? tower)
	{
		_selected = tower;
		_card?.QueueFree();
		_card = null;
		_buys.Clear();
		_heroLevelLine = _heroStatsLine = _heroPopsLine = _cardPops = null;
		if (tower == null) return;

		var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		card.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), new Color("8a6a3a"), 4, 24, 20f));
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 8);
		card.AddChild(col);
		if (tower is Hero hero) FillHeroCard(col, hero);
		else if (Mine(tower)) FillBugCard(col, tower);
		else FillTheirCard(col, tower);

		_card = card;
		_hud.AddChild(card);
		card.ResetSize();
		// Keep the card away from the bug it describes.
		float screenY = _world.Position.Y + tower.Position.Y * _world.Scale.Y;
		float x = Mathf.Max(12f, (Size.X - StripWidth - card.Size.X) / 2f);
		card.Position = new Vector2(x, screenY > Size.Y * 0.5f ? 96f : Size.Y - card.Size.Y - 14f);
		RefreshCard();
	}

	void FillBugCard(VBoxContainer col, Tower tower)
	{
		var head = new HBoxContainer();
		head.AddThemeConstantOverride("separation", 20);
		col.AddChild(head);
		var name = Words(tower.Def.Name, 28, Ink);
		name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		name.HorizontalAlignment = HorizontalAlignment.Left;
		head.AddChild(name);
		head.AddChild(_cardPops = Words(CardPops(tower), 22, Ink));
		head.AddChild(Words($"Upgrade points left: {GameData.Rules.Points - tower.PointsUsed}", 22, Ink));
		if (tower.Targets)
		{
			var aim = TextButton($"Target: {tower.Aiming}", 22, new Color("fff8e0"), Ink, new Vector2(230, 52));
			aim.Pressed += () => Do(new Act { T = "target", I = tower.Id, V = (int)tower.NextAim });
			head.AddChild(aim);
		}
		var sell = TextButton($"Sell {tower.SellValue}", 22, new Color("e8825a"), new Color("2b1006"), new Vector2(150, 52));
		sell.Pressed += SellSelected;
		// Selling the only defender would strand the tutorial.
		sell.Disabled = _tutorial;
		if (_tutorial) sell.Modulate = new Color(1, 1, 1, 0.45f);
		head.AddChild(sell);

		if (tower.Beer > 0f)
		{
			var mug = Words($"Holding a beer: +{tower.Beer:0} layer{(tower.Beer > 1f ? "s" : "")} on every hit its shots land{(tower.KeptBeer > 0f ? ", for good" : "")}", 20, Ink);
			mug.HorizontalAlignment = HorizontalAlignment.Left;
			col.AddChild(mug);
		}
		if (tower.PierceText is { } reach)
		{
			var line = Words(reach, 20, Ink);
			line.HorizontalAlignment = HorizontalAlignment.Left;
			col.AddChild(line);
		}
		if (tower.TierBoost > 1f && tower.CanPop)
		{
			var boost = Words($"High tiers: every hit strips {Mathf.RoundToInt((tower.TierBoost - 1f) * 100f)}% more", 20, Ink);
			boost.HorizontalAlignment = HorizontalAlignment.Left;
			col.AddChild(boost);
		}
		var night = Words(tower.NightText, 20, Ink);
		night.HorizontalAlignment = HorizontalAlignment.Left;
		col.AddChild(night);
		for (int i = 0; i < tower.Def.Paths.Count; i++) col.AddChild(PathRow(tower, i));
	}

	/// <summary>One path: its name, six pips, what it has so far and the next upgrade to buy.</summary>
	Control PathRow(Tower tower, int path)
	{
		var def = tower.Def.Paths[path];
		int tier = tower.Tiers[path];
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 16);

		var left = new VBoxContainer { CustomMinimumSize = new Vector2(330, 0), Alignment = BoxContainer.AlignmentMode.Center };
		left.AddThemeConstantOverride("separation", 4);
		var title = Words(tier == 0 ? def.Name : $"{def.Name}: {def.Tiers[tier - 1].Name}", 20, Ink);
		title.HorizontalAlignment = HorizontalAlignment.Left;
		left.AddChild(title);
		var pips = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var lit = new Color(path switch { 0 => "e8701a", 1 => "2a90c8", _ => "4f8a2c" });
		for (int t = 0; t < def.Tiers.Count; t++)
		{
			var pip = new Panel { CustomMinimumSize = new Vector2(34, 14), MouseFilter = MouseFilterEnum.Ignore };
			pip.AddThemeStyleboxOverride("panel", Box(t < tier ? lit : new Color("e2d4a8"), new Color("8a6a3a"), 2, 6));
			pips.AddChild(pip);
		}
		left.AddChild(pips);
		row.AddChild(left);

		var next = tower.NextUpgrade(path);
		int more = next != null && tower.HitsAreas ? Mathf.RoundToInt(next.Mods.GetValueOrDefault("pierce")) : 0;
		// What buying this tier adds to every hit, when it raises the bug's highest tier.
		float gain = next == null || !tower.CanPop ? 0f : Math.Max(0f, Tower.BoostAt(tower.Def, tier + 1) - tower.TierBoost);
		string text = next == null ? "Fully upgraded"
			: $"{next.Name}  ·  {tower.PriceOf(path):N0}{(gain > 0f ? $"  ·  hits +{Mathf.RoundToInt(gain * 100f)}%" : "")}\n{next.Desc}{(more > 0 ? $"  (+{more} pierce)" : "")}";
		var buy = TextButton(text, 19, new Color("fff8e0"), Ink, new Vector2(590, 72));
		buy.Pressed += () =>
		{
			if (BuyProblem(tower, path) is { } why) Refuse(why);
			else Do(new Act { T = "upgrade", I = tower.Id, V = path, X = tower.Tiers[path] });
		};
		row.AddChild(buy);
		if (next != null) _buys.Add((buy, tower, path));
		return row;
	}

	/// <summary>Why the next upgrade in a path cannot be bought, or null.</summary>
	string? BuyProblem(Tower tower, int path, Seat? seat = null)
	{
		if (tower.NextUpgrade(path) == null) return "Fully upgraded";
		if (tower.PointsUsed >= GameData.Rules.Points) return "No upgrade points left on this bug";
		if (tower.Tiers[path] == tower.Def.Paths[path].Tiers.Count - 1 && _capstones.GetValueOrDefault(tower.Def.Id) >= GameData.Rules.CapstonesPerBug)
			return $"Only one tier 6 {tower.Def.Name} each run";
		if ((seat ?? Me).Coins < tower.PriceOf(path)) return "Not enough coins";
		return null;
	}

	void Buy(Tower tower, int path, Seat? seat = null)
	{
		seat ??= Me;
		var why = BuyProblem(tower, path, seat);
		if (why != null) { if (seat == Me) Refuse(why); return; }
		int price = tower.PriceOf(path);
		seat.Coins -= price;
		tower.Spent += price;
		if (tower.Tiers[path] == tower.Def.Paths[path].Tiers.Count - 1)
			_capstones[tower.Def.Id] = _capstones.GetValueOrDefault(tower.Def.Id) + 1;
		tower.Upgrade(path, this);
		if (seat == Me) Sound.Play(Sfx.BugUpgrade);
		// Hunter is bought to hunt Menders, so it starts straight away. The card can switch it back.
		if (tower.Def.Paths[path].Tiers[tower.Tiers[path] - 1].Mods.ContainsKey("menderMode")) tower.Aiming = TargetMode.Mender;
		// Rebuilt next frame: this runs inside the pressed button's own signal.
		Callable.From(() => { if (_selected == tower) Select(tower); }).CallDeferred();
	}

	static string CardPops(Tower tower) => $"Pops: {tower.PopCount:N0}";

	/// <summary>
	/// Keeps the open card's pop count current, and dims the upgrades that cannot be bought right now.
	/// They still answer a tap with the reason.
	/// </summary>
	void RefreshCard()
	{
		if (_cardPops != null && _selected != null) _cardPops.Text = CardPops(_selected);
		foreach (var (button, tower, path) in _buys)
			button.Modulate = new Color(1, 1, 1, BuyProblem(tower, path) == null ? 1f : 0.5f);
	}

	// ------------------------------------------------------------ dev hooks

	/// <summary>
	/// Dev only. `godot --path game res://scenes/Yard.tscn -- --demo --shot=out.png [--wait=6]`
	/// places every bug and sends a wave; `--parts=bee` lays out every tier of that bug's three paths
	/// and some mixes; `--drag` shows the ghost; `--bubbles` lays out every layer count of every bubble
	/// look, solid and hazy. With `--demo`: `--wave=N` picks the wave, `--tiers=6,3,0` upgrades every
	/// bug (rotated from bug to bug), `--card` opens the first bug's upgrades (`--card=beetle` a named one). `--coins=N` sets coins.
	/// `--timepack` shows pause and 2x without buying them; `--fast` and `--pause` switch them on, `--auto` switches auto-continue on. `--boss=mother` drops a boss on the track (`--at`, `--hp`), `--rounds=N` sets the length of the game, `--mode=hard` picks a mode. With `--demo`, `--challenge=rush|fog|parade` makes the round that challenge, and `--guide=bee` (or a hero) opens its guide.
	/// </summary>
	async void DevHooks()
	{
		var args = OS.GetCmdlineUserArgs();
		string? Arg(string key) => args.FirstOrDefault(a => a.StartsWith(key + "="))?.Substring(key.Length + 1);
		bool Has(string key) => args.Contains(key);
		var shot = Arg("--shot");
		if (int.TryParse(Arg("--coins"), out var coins)) _coins = coins;
		if (int.TryParse(Arg("--lives"), out var lives)) _lives = lives;
		// The game is 80 rounds for now: this lets the demo look at what comes later.
		if (int.TryParse(Arg("--rounds"), out var rounds)) GameData.Economy.Rounds = rounds;
		var parts = Arg("--parts");
		if (Arg("--sim") == "sync") { RunSyncTest(quit: true, Arg("--out")); return; }
		if (Arg("--sim") is { } sim) { RunSim(sim, Arg); return; }
		if (shot == null && !Has("--demo") && parts == null && !Has("--bubbles")) return;

		await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
		if (parts != null) ShowPartSheet(parts);
		if (Has("--bubbles")) ShowBubbleSheet();
		if (Has("--demo"))
		{
			_coins = 100000;
			Vector2[] near = { new(250, 480), new(560, 380), new(700, 380), new(500, 130), new(960, 560), new(360, 130), new(700, 500), new(1180, 560), new(1440, 340), new(330, 640), new(860, 180), new(1100, 260) };
			// The launch ten, or the bugs named in --bugs=weevil,tumblebug.
			var demoBugs = Arg("--bugs")?.Split(',').Select(id => GameData.Towers.First(t => t.Id == id)).ToList() ?? GameData.Towers.Where(t => t.UnlockPops <= 0).ToList();
			for (int i = 0; i < demoBugs.Count; i++)
			{
				var def = demoBugs[i];
				// A swimmer is shown on the water, where the map has some.
				var want = (def.Swims ? _map.Zones.Find(z => z.Kind == "pond")?.Center : null) ?? near[i % near.Length];
				var spot = NearestSpot(want, def.Footprint, def.Swims);
				var t = Place(def, spot);
				var tiers = Arg("--tiers")?.Split(',').Select(int.Parse).ToArray() ?? new[] { 0, 0, 0 };
				t.SetTiers(tiers[(3 - i % 3) % 3], tiers[(4 - i % 3) % 3], tiers[(5 - i % 3) % 3]);
			}
			_wave = int.TryParse(Arg("--wave"), out var wave) ? wave : 3;
			_toSpawn = 30;
			if (Arg("--challenge") is { } challenge)
			{
				// `--challenge=fog` makes this round that challenge, whatever the round number.
				_forceChallenge = challenge;
				PrepareWave();
			}
			if (Has("--hero") || Arg("--hero") != null)
			{
				var hero = (Hero)Place(_heroDef, NearestSpot(new Vector2(820, 330), _heroDef.Footprint));
				if (int.TryParse(Arg("--level"), out var level)) hero.SetLevel(level);
				if (Has("--card")) Select(hero);
				if (double.TryParse(Arg("--cast"), System.Globalization.CultureInfo.InvariantCulture, out var after))
					GetTree().CreateTimer(after).Timeout += () => { _by = hero; var why = hero.Cast(this, new Vector2(520, 420)); _by = null; GD.Print($"cast: {why ?? "ok"}"); };
			}
			if (Has("--card") && _hero == null) Select(_towers[0]);
			if (Arg("--card") is { } card) Select(_towers.First(t => t.Def.Id == card));
		}
		// `--guide=bee` or `--guide=honey` opens that bug's or hero's guide.
		if (Arg("--guide") is { } about) OpenGuide(GameData.Towers.FirstOrDefault(t => t.Id == about) ?? (TowerDef)GameData.HeroById(about)!, Me);
		// `--drag` shows a beetle being placed; `--drag=waterstrider` any bug, over a pond if it swims.
		if (Has("--drag") || Arg("--drag") != null)
		{
			var def = Arg("--drag") is { } dragged ? GameData.Towers.First(t => t.Id == dragged) : GameData.Towers[1];
			_dragDef = def;
			_ghost = new Tower(def) { IsGhost = true };
			_towerLayer.AddChild(_ghost);
			_ghost.Position = (def.Swims ? _map.Zones.Find(z => z.Kind == "pond")?.Center : null) ?? new Vector2(640, 235);
			_ghost.Wet = def.Swims && _map.OnWater(_ghost.Position);
			_why = SpotProblem(_ghost.Position, def.Footprint, swims: def.Swims);
		}
		if (Arg("--boss") is { } bossId)
		{
			// `--boss=mother --at=900 --hp=0.4` drops a boss on the track at that distance and share of its layers.
			var def = GameData.Bosses.First(b => b.Id == bossId);
			SpawnBoss(def);
			var boss = _bubbles[^1];
			boss.Dist = float.TryParse(Arg("--at"), System.Globalization.CultureInfo.InvariantCulture, out var at) ? at : 700f;
			if (float.TryParse(Arg("--hp"), System.Globalization.CultureInfo.InvariantCulture, out var hp)) boss.Layers = Mathf.Max(1, (int)(boss.BossMax * hp));
			boss.Pos = boss.Lane.At(boss.Dist);
			_toSpawn = 0;
		}
		// `--demo --end=win` or `--end=lose` shows that screen, with made up pops.
		if (Arg("--end") is { } end)
		{
			for (int i = 0; i < _towers.Count; i++) _towers[i].PopCount = 9000 / (i + 1);
			_pops = _towers.Sum(t => t.PopCount) + 1200;
			_toSpawn = 0;
			if (end == "win") { _wave = GameData.Economy.Rounds; Win(); }
			else Lose();
		}
		if (Has("--fast")) _fast = true;
		if (Has("--auto")) { _auto = true; Paint(_autoBtn, true); }
		if (Has("--pause")) SetHeld(true);
		if (shot == null) return;
		double wait = double.TryParse(Arg("--wait"), System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : 2.0;
		await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GD.Print($"pops={_pops} lives={_lives} towers={_towers.Count}");
		GetTree().Quit();
	}

	/// <summary>One row per path, tiers 0 to 6, then a row of crosspaths.</summary>
	void ShowPartSheet(string id)
	{
		var def = GameData.Towers.First(t => t.Id == id);
		_strip.Visible = _stats.Visible = _waveBtn.Visible = _autoBtn.Visible = _pauseBtn.Visible = _fastBtn.Visible = false;
		_world.AddChild(new Painter(c => c.DrawRect(new Rect2(-200, -100, MapData.Width + 400, MapData.Height + 200), new Color("8fb45a"))));
		var sheet = new Node2D();
		_world.AddChild(sheet);
		float scale = 190f / (def.Footprint * 3.3f);
		void Show(int col, int row, int a, int b, int c)
		{
			var at = new Vector2(150 + col * 260, 110 + row * 205);
			var t = new Tower(def) { Position = at, IsGhost = true, Scale = Vector2.One * scale };
			sheet.AddChild(t);
			t.SetTiers(a, b, c);
			var label = Words($"{a}-{b}-{c}", 22, Ink);
			label.Position = at + new Vector2(62, 62);
			sheet.AddChild(label);
		}
		for (int tier = 0; tier <= 6; tier++)
		{
			Show(tier, 0, tier, 0, 0);
			Show(tier, 1, 0, tier, 0);
			Show(tier, 2, 0, 0, tier);
		}
		int[][] mixes = { new[] { 1, 1, 1 }, new[] { 6, 3, 0 }, new[] { 0, 6, 3 }, new[] { 3, 0, 6 }, new[] { 4, 4, 1 }, new[] { 3, 3, 3 }, new[] { 2, 2, 5 } };
		for (int i = 0; i < mixes.Length; i++) Show(i, 3, mixes[i][0], mixes[i][1], mixes[i][2]);
	}

	/// <summary>Still bubbles drawn over the map, one row per look and one column per layer count.</summary>
	void ShowBubbleSheet()
	{
		var sheet = new List<Bubble>();
		void Row(int row, BubbleKind kind, bool mirage, bool hazy, int[] levels)
		{
			for (int col = 0; col < levels.Length; col++)
			{
				var b = new Bubble { Kind = kind, Layers = levels[col], Mirage = mirage, Pos = new Vector2(720 + col * 60, 160 + row * 60) };
				if (hazy) b.TickPhase(2.3f, wet: false);
				sheet.Add(b);
			}
		}
		for (int band = 0; band < 4; band++)
			Row(band, BubbleKind.Drifter, false, false, Enumerable.Range(band * 5 + 1, 5).ToArray());
		Row(4, BubbleKind.Froth, false, false, new[] { 2, 5, 9, 14, 20 });
		Row(5, BubbleKind.Drifter, true, false, new[] { 3, 5, 9, 14, 20 });
		Row(6, BubbleKind.Froth, true, false, new[] { 3, 5, 9, 14, 20 });
		Row(7, BubbleKind.Drifter, true, true, new[] { 3, 5, 9, 14, 20 });
		Row(8, BubbleKind.Warden, false, false, new[] { 2, 4, 6, 9, 12 });
		Row(9, BubbleKind.Gloop, false, false, new[] { 3, 5, 9, 14, 20 });
		Row(10, BubbleKind.Skimmer, false, false, new[] { 3, 5, 9, 14, 20 });
		Row(11, BubbleKind.Mender, false, false, new[] { 2, 4, 7, 9, 12 });
		Row(12, BubbleKind.Gloop, true, false, new[] { 3, 5, 9, 14, 20 });
		Row(13, BubbleKind.Skimmer, true, false, new[] { 3, 5, 9, 14, 20 });
		// Stamped from the atlas, as the yard draws them.
		_world.AddChild(new Painter(c => c.DrawRect(new Rect2(680, 125, 320, 850), new Color("c9a267"))));
		_world.AddChild(_atlas.Layer(c => { foreach (var b in sheet) b.Stamp(c, _atlas); }));
	}

	Vector2 NearestSpot(Vector2 want, float r, bool swims = false)
	{
		for (float d = 0; d < 700; d += 12)
			for (int a = 0; a < 24; a++)
			{
				var p = want + Vector2.FromAngle(Mathf.Tau * a / 24f) * d;
				if (SpotProblem(p, r, swims: swims) == null) return p;
			}
		return want;
	}
}
