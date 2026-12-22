using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The hero in a match: its tile in the shop strip (which becomes the ability button once placed),
/// levels, auras, hero pop credit and the card.
/// </summary>
public partial class Battle
{
	/// <summary>This player's hero, and the mods it was brought with. Locked in once the match starts.</summary>
	HeroDef _heroDef { get => Me.HeroDef!; set => Me.HeroDef = value; }
	List<ModDef> _heroMods { get => Me.Mods; set => Me.Mods = value; }
	/// <summary>Seconds left of a Full Moon and of a Royal Decree, and how much faster the Decree makes the yard.</summary>
	float _moonLeft, _decreeLeft, _decreeBoost;
	/// <summary>This player's hero once placed.</summary>
	Hero? _hero { get => Me.Hero; set => Me.Hero = value; }
	/// <summary>The seats whose abilities a Full Moon and a Royal Decree are.</summary>
	int _moonSeat, _decreeSeat;
	/// <summary>
	/// The bug or hero whose attack is being worked out right now. Shots, patches and delayed effects
	/// remember it, so pops can be credited and hazy Mirages hit by the right bugs.
	/// </summary>
	Tower? _by;
	/// <summary>Hero pops already written to the save.</summary>
	int _banked { get => Me.Banked; set => Me.Banked = value; }
	/// <summary>Dev shots and sims leave the save alone.</summary>
	bool _noSave;
	/// <summary>The ability has been tapped and waits for a spot in the garden.</summary>
	bool _targeting;
	/// <summary>The bug picked to be moved, while the ability waits for its new spot.</summary>
	int _moveBug = -1;
	/// <summary>Seconds left of Last Orders, what each beer adds and whose round it is.</summary>
	float _ordersLeft, _ordersBeer;
	int _ordersSeat;
	/// <summary>Seconds left of Dot's Guardian Ward, in which a leak costs no lives.</summary>
	float _wardLeft;
	public float WardLeft => _wardLeft;

	Panel _heroTile = null!;
	TextureRect _heroIcon = null!;
	Label _heroTitle = null!, _heroFoot = null!;
	ColorRect _heroShade = null!;
	StyleBoxFlat _heroBox = null!;
	Label? _heroLevelLine, _heroStatsLine, _heroPopsLine;

	/// <summary>Bugs Luna's glow speeds up and strengthens: the beams and the zones.</summary>
	static bool GlowBoosted(Tower t) => t.Def.Id is "firefly" or "lanternbug" or "spittlebug" or "snail";

	/// <summary>The first lane's length, for the dev checks.</summary>
	public float TrackLength => _map.Lanes[0].Length;
	public bool AnyBubbles => _bubbles.Count > 0;

	int HeroCost => HeroCostOf(Me);

	/// <summary>Full Moon: the whole yard is lit and every Mirage held solid.</summary>
	public void FullMoon(float seconds)
	{
		(_moonLeft, _moonSeat) = (seconds, _by?.SeatNo ?? 0);
		Ground.Ring(new Vector2(MapData.Width / 2f, MapData.Height / 2f), MapData.Width * 0.6f, new Color("eaf6ff"), 0.9f, 30f);
	}

	/// <summary>Royal Decree: every bug in the yard works faster for a while.</summary>
	public void Decree(float boost, float seconds)
	{
		(_decreeBoost, _decreeLeft, _decreeSeat) = (boost, seconds, _by?.SeatNo ?? 0);
		foreach (var t in _towers) Air.Sparkles(t.Position, 8, new Color("ffd45e"));
	}

	/// <summary>Guardian Ward: nothing that leaks costs a life for a while.</summary>
	public void Ward(float seconds) => _wardLeft = Mathf.Max(_wardLeft, seconds);

	/// <summary>Mend: gives lives back, up to what the run started with.</summary>
	public void Mend(int lives) => _lives = Math.Min(Math.Max(_lives, GameData.Economy.StartLives), _lives + lives);

	/// <summary>Lives each leaking bubble costs less, from the best Lucky Charm on the field.</summary>
	int LeakRelief
	{
		get
		{
			int best = 0;
			foreach (var seat in _seats)
				if (seat?.Hero is { Flying: false } hero) best = Math.Max(best, hero.Charm);
			return best;
		}
	}

	/// <summary>Last Orders: every bug in the yard holds a beer for a while.</summary>
	public void LastOrders(float seconds, float beer)
	{
		(_ordersLeft, _ordersBeer, _ordersSeat) = (seconds, beer, _by?.SeatNo ?? 0);
		foreach (var t in _towers) Air.Sparkles(t.Position, 8, new Color("f2a81e"));
	}

	public Tower? BugById(int id) => Bug(id);

	/// <summary>The bugs a barman pours for: those beside him holding a beer, or all of them for Last Orders.</summary>
	public List<Tower> Drinkers(Hero hero, bool everywhere = false) => _towers
		.Where(t => t != hero && !t.Selling && (everywhere || t.Beer > 0f && t.Position.DistanceTo(hero.Position) <= hero.Aura)).ToList();

	/// <summary>Speeds a bug up. A Firefly's beam has no attacks to speed up, so it strips more instead.</summary>
	static void Hurry(Tower t, float more)
	{
		t.RateBuff *= more;
		if (t.Def.Id == "firefly") t.DamageBuff *= more;
	}

	// ------------------------------------------------------------ rules

	/// <summary>Carries the current attacker into an effect that lands later.</summary>
	Action Credited(Action act)
	{
		var by = _by;
		return () =>
		{
			var was = _by;
			_by = by;
			act();
			_by = was;
		};
	}

	bool Hittable(Bubble b) => !b.Hazy || _by?.SeesHazy == true;

	/// <summary>Counts layers for the hero: its own, a buffed bug's, or off a bubble it has debuffed.</summary>
	void CreditHero(Bubble b, int popped)
	{
		foreach (var seat in _seats)
		{
			if (seat?.Hero is not { } hero) continue;
			int bit = 1 << seat.Index;
			if (_by == hero || (_by?.BoostedBy & bit) > 0 || b.HeroTime > 0f && (b.HeroMask & bit) != 0) hero.HeroPops += popped;
			// Every hero learns from every pop, the team's as much as their own.
			if (hero.Gain(popped * GameData.HeroRules.XpPerPop)) LevelledUp(hero);
		}
	}

	void UpdateHero(float dt)
	{
		_moonLeft = Mathf.Max(0f, _moonLeft - dt);
		_decreeLeft = Mathf.Max(0f, _decreeLeft - dt);
		_ordersLeft = Mathf.Max(0f, _ordersLeft - dt);
		_wardLeft = Mathf.Max(0f, _wardLeft - dt);
		if (!RoundRunning) return;
		foreach (var seat in _seats)
		{
			if (seat?.Hero is not { } hero) continue;
			hero.Cool(dt);
			hero.Age(dt);
			if (hero.Gain(dt * GameData.HeroRules.XpPerSecond)) LevelledUp(hero);
		}
	}

	void LevelledUp(Hero hero)
	{
		Air.Ring(hero.Position, hero.Def.Footprint * 2.6f, new Color("ffd23f"), 0.6f, 10f);
		Air.Sparkles(hero.Position, 12, new Color("ffd23f"));
		if (Mine(hero) && hero.HasAbility && hero.Level == GameData.HeroRules.AbilityLevel)
			Message($"{hero.Info.Name} can now use {hero.AbilityName}");
	}

	/// <summary>Luna's glow, Monarch's perch, Honey's Hive Mind and the Queen's Decree, on top of the Crickets' buffs.</summary>
	void ApplyHeroAuras()
	{
		foreach (var t in _towers)
			(t.DamageBuff, t.SeesHazy, t.Beer, t.Tip, t.BoostedBy) = (1f, false, t.KeptBeer, t.KeptTip, t.KeptBeer > 0f ? 1 << t.KeptSeat : 0);
		bool any = false;
		foreach (var seat in _seats) any |= seat?.Hero != null;
		if (!any) return;
		if (_decreeLeft > 0f)
			foreach (var t in _towers)
			{
				Hurry(t, 1f + _decreeBoost);
				if (t != _seats[_decreeSeat]?.Hero) t.BoostedBy |= 1 << _decreeSeat;
			}
		foreach (var seat in _seats)
			if (seat?.Hero is { Flying: false } hero && hero.Aura > 0f) ApplyAura(hero);
		if (_ordersLeft > 0f)
			foreach (var t in _towers.Where(t => t != _seats[_ordersSeat]?.Hero))
			{
				t.Beer = Mathf.Max(t.Beer, _ordersBeer);
				t.BoostedBy |= 1 << _ordersSeat;
			}
	}

	void ApplyAura(Hero hero)
	{
		int bit = 1 << hero.SeatNo;
		foreach (var t in _towers)
		{
			if (t.Position.DistanceTo(hero.Position) > hero.Aura) continue;
			switch (hero.Def.Id)
			{
				case "luna":
					t.SeesHazy = true;
					if (t == hero) break;
					float boost = hero.Buff("boost"), shared = hero.Buff("sharedGlow");
					if (shared > 0f) Hurry(t, 1f + boost * shared);
					else if (GlowBoosted(t))
					{
						t.RateBuff *= 1f + boost;
						t.DamageBuff *= 1f + boost;
					}
					t.BoostedBy |= bit;
					break;
				case "honey":
					if (t.Def.Id != "bee") break;
					t.RateBuff *= 1f + hero.Buff("hiveRate");
					t.BoostedBy |= bit;
					break;
				case "brewster":
					if (t == hero) break;
					float beer = hero.Buff("beer"), tip = hero.Buff("tipPay");
					t.Beer = Mathf.Max(t.Beer, beer);
					t.Tip = Mathf.Max(t.Tip, tip);
					t.BoostedBy |= bit;
					// At the top level a beer never wears off, wherever the bug goes next.
					if (hero.Buff("keepBeer") <= 0f) break;
					(t.KeptBeer, t.KeptTip, t.KeptSeat) = (Mathf.Max(t.KeptBeer, beer), Mathf.Max(t.KeptTip, tip), hero.SeatNo);
					break;
				case "monarch":
					if (t == hero) break;
					var (rate, range) = hero.PerchBoost;
					if (rate <= 0f) break;
					t.RateBuff *= 1f + rate;
					t.RangeBuff *= 1f + range;
					t.BoostedBy |= bit;
					break;
			}
		}
	}

	/// <summary>Poisons a bubble for good: it keeps losing layers until it is gone.</summary>
	public void Envenom(Bubble b, Tower by)
	{
		b.VenomBy = by;
	}

	/// <summary>Venom Leap: the poison of a bubble that is gone moves to the nearest clean one.</summary>
	void VenomLeap(Bubble from)
	{
		if (from.VenomBy is not { } vex || vex.Buff("leap") <= 0f) return;
		from.VenomBy = null;
		var next = _bubbles.Concat(_born).Where(b => !b.Dead && b != from && !b.Poisoned && b.Pos.DistanceTo(from.Pos) <= vex.Buff("leap"))
			.OrderBy(b => b.Pos.DistanceSquaredTo(from.Pos)).FirstOrDefault();
		if (next == null) return;
		Envenom(next, vex);
		Vector2 a = from.Pos, z = next.Pos;
		Air.Add(0.25f, (c, p) =>
		{
			var at = a.Lerp(z, p) + new Vector2(0, -Mathf.Sin(p * Mathf.Pi) * 36f);
			c.DrawCircle(at, 7f, new Color("4c7a06"));
			c.DrawCircle(at, 5f, new Color("d4ff3a"));
		});
	}

	void BankHeroPops()
	{
		BankPops();
		if (_noSave || _hero == null) return;
		string key = $"hero{_overruns}";
		if (_net != null) _banked = Math.Max(_banked, CoopStore.Banked(key));
		if (_hero.HeroPops <= _banked) return;
		Save.AddHeroPops(_hero.Def.Id, _hero.HeroPops - _banked);
		_banked = _hero.HeroPops;
		if (_net != null) CoopStore.SetBanked(key, _banked);
		SaveBanked();
	}

	// ------------------------------------------------------------ ability

	void UseAbility()
	{
		var hero = _hero!;
		if (_targeting) { _targeting = false; _messageLeft = 0f; return; }
		_moveBug = -1;
		if (!hero.HasAbility) { Select(hero); return; }
		if (_held) { Refuse("Resume to use abilities"); return; }
		if (!hero.Unlocked) { Refuse($"{hero.AbilityName} unlocks at level {GameData.HeroRules.AbilityLevel}"); return; }
		if (hero.CooldownLeft > 0f) { Refuse($"{hero.AbilityName} in {Mathf.CeilToInt(hero.CooldownLeft)} s of play"); return; }
		if (!hero.CanCast) return;
		if (hero.NeedsSpot)
		{
			Select(null);
			_targeting = true;
			Message(hero.Def.Id switch { "luna" => "Tap where the moonlight should fall", "honey" => "Tap where the honey should go", "brewster" => "Tap the bug to move", "silk" => "Tap where the web should go", "rolo" => "Tap where the rocks should fall", _ => "Tap a free spot to fly to" });
			return;
		}
		Cast(hero.Position);
	}

	/// <summary>Uses the ability at a spot; keeps waiting for another tap when that one will not do.</summary>
	void Cast(Vector2 spot) => Do(new Act { T = "cast", X = spot.X, Y = spot.Y, I = _moveBug });

	/// <summary>A tap on the garden while the ability waits. New Seat takes two: the bug, then its new spot.</summary>
	void AimAbility(Vector2 at)
	{
		if (_hero is not { NeedsBug: true }) { Cast(at); return; }
		var tapped = _towers.Where(t => t is not Hero && !t.Selling && Mine(t) && t.Position.DistanceTo(at) < t.Def.Footprint * 1.4f)
			.OrderBy(t => t.Position.DistanceTo(at)).FirstOrDefault();
		if (tapped != null)
		{
			_moveBug = tapped.Id;
			Message($"Now tap where the {tapped.Def.Name} should sit");
		}
		else if (Bug(_moveBug) == null) Refuse("Tap one of your bugs");
		else Cast(at);
	}

	/// <summary>Rings the bug waiting to be moved.</summary>
	void DrawMoving(CanvasItem c)
	{
		if (!_targeting || Bug(_moveBug) is not { } bug) return;
		float r = bug.Def.Footprint * 1.35f + Mathf.Sin(Time * 6f) * 4f;
		c.DrawArc(bug.Position, r, 0, Mathf.Tau, 48, new Color("3a2410"), 9f, true);
		c.DrawArc(bug.Position, r, 0, Mathf.Tau, 48, new Color("ffd23f"), 5f, true);
	}

	/// <summary>Blood drops round each wounded bubble, one for each wound up to eight.</summary>
	void DrawWounds(CanvasItem c)
	{
		foreach (var b in _bubbles)
		{
			if (b.Wounds == 0 || b.Dead) continue;
			float r = (b.IsBoss ? b.BossRadius : Bubble.DrawRadius(b.Layers)) + 5f;
			for (int i = 0; i < Math.Min(b.Wounds, 8); i++)
			{
				float fall = (Time * 1.4f + i * 0.37f) % 1f;
				var at = b.Pos + DMath.FromAngle(Mathf.Pi * (0.1f + i * 0.8f / 7f)) * r + new Vector2(0, fall * 9f);
				c.DrawCircle(at, 4.2f, new Color(0.3f, 0f, 0f, 1f - fall * 0.6f));
				c.DrawCircle(at, 2.8f, new Color(0.95f, 0.16f, 0.18f, 1f - fall * 0.6f));
			}
		}
	}

	// ------------------------------------------------------------ the tile

	void BuildHeroTile()
	{
		_heroTile = new Panel { MouseFilter = MouseFilterEnum.Stop };
		_heroBox = Box(new Color("fff1c2"), new Color("c8901c"), 4, 16);
		_heroTile.AddThemeStyleboxOverride("panel", _heroBox);
		_heroIcon = new TextureRect { Texture = Me.HeroDef == null ? null : GameData.HeroIcon(_heroDef.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
		_heroShade = new ColorRect { Color = new Color(0.1f, 0.08f, 0.04f, 0.45f), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		_heroTitle = Words("", 19, Ink);
		_heroTitle.AddThemeConstantOverride("line_spacing", -5);
		_heroTitle.VerticalAlignment = VerticalAlignment.Bottom;
		_heroFoot = Words("", 20, Ink);
		foreach (var child in new Control[] { _heroIcon, _heroShade, _heroTitle, _heroFoot }) _heroTile.AddChild(child);
		_heroTile.GuiInput += e =>
		{
			if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mb || Me.HeroDef == null) return;
			if (!mb.Pressed) ShopRelease(mb.GlobalPosition);
			else if (_hero == null) ShopPress(_heroDef, mb.GlobalPosition);
			else
			{
				Sound.Tap();
				UseAbility();
			}
		};
		_strip.AddChild(_heroTile);
	}

	void LayoutHeroTile(Vector2 at, Vector2 size)
	{
		_heroTile.Position = at;
		_heroTile.Size = size;
		const float nameH = 44f, footH = 28f;
		_heroIcon.Position = Vector2.Zero;
		_heroIcon.Size = new Vector2(size.X, size.Y - footH - 34f);
		_heroShade.Size = new Vector2(size.X, 0f);
		_heroTitle.Position = new Vector2(2, size.Y - nameH - footH - 4f);
		_heroTitle.Size = new Vector2(size.X - 4, nameH);
		_heroFoot.Position = new Vector2(0, size.Y - footH - 3f);
		_heroFoot.Size = new Vector2(size.X, footH);
	}

	void UpdateHeroHud()
	{
		_heroTile.Visible = !_tutorial && Me.HeroDef != null;
		if (!_heroTile.Visible) return;
		if (_hero == null)
		{
			_heroTitle.Text = _heroDef.Name.Replace(' ', '\n');
			_heroFoot.Text = HeroCost.ToString();
			_heroShade.Visible = false;
			_heroBox.BorderColor = new Color("c8901c");
			_heroTile.Modulate = new Color(1, 1, 1, _coins >= HeroCost ? 1f : 0.45f);
			return;
		}

		var hero = _hero;
		_heroTile.Modulate = Colors.White;
		// The shade drains off the picture as the ability recharges.
		float wait = !hero.HasAbility ? 0f : !hero.Unlocked ? 1f : hero.CooldownLeft / hero.FullCooldown;
		_heroShade.Visible = wait > 0f;
		_heroShade.Size = new Vector2(_heroTile.Size.X, (_heroTile.Size.Y - 66f) * Mathf.Clamp(wait, 0f, 1f));
		_heroTitle.Text = hero.HasAbility ? hero.AbilityName.Replace(' ', '\n') : hero.Info.Name;
		_heroFoot.Text = hero.HasAbility && hero.Unlocked && hero.CooldownLeft > 0f
			? $"Lv {hero.Level} · {Mathf.CeilToInt(hero.CooldownLeft)}s" : $"Lv {hero.Level}";
		// A ready ability pulses; one waiting for a spot turns green.
		bool ready = hero.CanCast;
		_heroBox.BorderColor = _targeting ? new Color("3fae3a") : ready ? new Color("ff8a1a").Lerp(new Color("ffe45a"), 0.5f + 0.5f * Mathf.Sin(Time * 6f)) : new Color("c8901c");
		_heroBox.SetBorderWidthAll(ready || _targeting ? 8 : 4);

		if (_selected == hero && _heroLevelLine != null && _heroStatsLine != null && _heroPopsLine != null)
		{
			_heroLevelLine.Text = LevelText(hero);
			_heroStatsLine.Text = hero.StatsText;
			_heroPopsLine.Text = PopsText(hero);
		}
	}

	// ------------------------------------------------------------ the card

	static string LevelText(Hero hero) => hero.Level >= GameData.HeroRules.MaxLevel
		? $"Level {hero.Level}, the highest"
		: $"Level {hero.Level}  ·  {Mathf.FloorToInt(hero.XpShare * 100f)}% to level {hero.Level + 1}";

	string PopsText(Hero hero)
	{
		if (!Mine(hero)) return $"Hero pops: {hero.HeroPops:N0} this game";
		int saved = _noSave ? 0 : Save.HeroPops(hero.Def.Id);
		return $"Hero pops: {hero.HeroPops:N0} this game, {saved + hero.HeroPops - _banked:N0} in all";
	}

	/// <summary>A hero has no upgrades to buy and cannot be sold: the card says what it does.</summary>
	void FillHeroCard(VBoxContainer col, Hero hero)
	{
		var info = hero.Info;
		Label Line(string text, int size = 20)
		{
			var l = Words(text, size, Ink);
			l.HorizontalAlignment = HorizontalAlignment.Left;
			l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			l.CustomMinimumSize = new Vector2(760, 0);
			col.AddChild(l);
			return l;
		}
		Line($"{(Mine(hero) ? "" : _seats[hero.SeatNo]?.Name + "'s ")}{info.Name}  ·  {info.Kind}  ·  {info.Rarity}", 28);
		_heroLevelLine = Line(LevelText(hero), 22);
		_heroStatsLine = Line(hero.StatsText, 22);
		var attack = hero.ModIn("attack");
		Line(attack == null ? $"Attack: {info.Attack}" : $"Attack mod, {attack.Name}: {attack.Text}");
		if (hero.HasAbility)
		{
			string text = hero.ModIn("ability")?.Text ?? info.AbilityText;
			Line($"{hero.AbilityName}: {text}{(hero.Unlocked ? "" : $" Unlocks at level {GameData.HeroRules.AbilityLevel}.")}");
		}
		// A passive mod takes the place of the hero's own.
		var passive = hero.ModIn("passive");
		ModDef? soften = hero.ModIn("soften"), venom = hero.ModIn("nightVenom");
		if (passive != null) Line($"{passive.Name}: {passive.Text}");
		else if (soften != null || venom != null)
		{
			// Vex's passive is two things, and a mod replaces one of them.
			Line(soften == null ? "Softening Venom: Other bugs' hits take 25% more off poisoned bubbles." : $"{soften.Name}: {soften.Text}");
			Line(venom == null ? "Night Venom: Poisoned bubbles glow in the dark." : $"{venom.Name}: {venom.Text} They no longer glow in the dark.");
		}
		else if (info.Passive != "") Line($"{info.Passive}: {info.PassiveText}");
		Line(hero.NightText);
		_heroPopsLine = Line(PopsText(hero));
		// Once placed, its shop tile is the ability button, so the guide opens from here.
		var guide = TextButton("Full guide", 22, new Color("fff8e0"), Ink, new Vector2(220, 56));
		guide.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		guide.Pressed += () => OpenGuide(hero.Def, _seats[hero.SeatNo] ?? Me, hero);
		col.AddChild(guide);
	}
}
