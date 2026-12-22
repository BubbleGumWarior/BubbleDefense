using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The guide: tap a bug or a hero in the shop to read what it does, how its attack works and what it can
/// become. Dragging the tile still places it. The words are "about" and "shot" in data/towers.json and
/// data/heroes.json; every number is read from the same data and stats the match plays by.
/// </summary>
public partial class Battle
{
	/// <summary>A finger that moves less than this between press and release has tapped.</summary>
	const float TapSlop = 24f;
	const float GuideWidth = 1600f;

	Control? _guide;
	TowerDef? _tapped;
	Vector2 _tappedAt;

	static readonly Color GuideHead = new("8a4a12"), GuideSoft = new("6a5434");

	void ShopPress(TowerDef def, Vector2 at)
	{
		(_tapped, _tappedAt) = (def, at);
		Sound.Tap();
		StartDrag(def, at);
	}

	void ShopRelease(Vector2 at)
	{
		var def = _tapped;
		_tapped = null;
		if (def == null || at.DistanceTo(_tappedAt) >= TapSlop) return;
		// A tutorial step that asks for a bug to be placed wants a drag, not a read.
		if (_tutorial && !Now.FreeShop) Message($"Drag the {def.Name} onto the garden");
		else OpenGuide(def, Me);
	}

	/// <param name="seat">Whose hero it is, for the mods it was brought with.</param>
	/// <param name="placed">The hero in the garden, to show how it stands now.</param>
	void OpenGuide(TowerDef def, Seat seat, Hero? placed = null)
	{
		CloseGuide();
		Select(null);
		_targeting = false;
		_messageLeft = 0f;

		var dim = new ColorRect { Color = new Color(0.04f, 0.06f, 0.02f, 0.72f), MouseFilter = MouseFilterEnum.Stop };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		// A tap beside the page closes it.
		dim.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) CloseGuide(); };

		var page = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		page.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), new Color("8a6a3a"), 4, 24, 22f));
		page.SetAnchorsPreset(LayoutPreset.FullRect);
		float side = Mathf.Max(30f, (Size.X - GuideWidth) / 2f);
		(page.OffsetLeft, page.OffsetRight, page.OffsetTop, page.OffsetBottom) = (side, -side, 18f, -18f);
		dim.AddChild(page);

		var all = Stack(10);
		page.AddChild(all);
		var head = new HBoxContainer();
		head.AddThemeConstantOverride("separation", 18);
		all.AddChild(head);
		head.AddChild(new TextureRect
		{
			Texture = def is HeroDef ? GameData.HeroIcon(def.Id) : GameData.Icon(def.Id),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(88, 88), MouseFilter = MouseFilterEnum.Ignore,
		});
		var names = Stack(2);
		names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		names.Alignment = BoxContainer.AlignmentMode.Center;
		head.AddChild(names);
		names.AddChild(Para(def is HeroDef h ? $"{h.Name}  ·  {h.Kind}  ·  {h.Rarity}" : def.Name, 34));
		names.AddChild(Para(Standing(def, seat, placed), 21, GuideSoft));
		var close = TextButton("Close", 28, new Color("e8825a"), new Color("2b1006"), new Vector2(170, 76));
		close.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		close.Pressed += () => CloseGuide();
		head.AddChild(close);

		var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		all.AddChild(scroll);
		var body = Stack(12);
		body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		scroll.AddChild(body);

		if (def is HeroDef hero) HeroGuide(body, hero, seat, placed);
		else BugGuide(body, def);

		_guide = dim;
		_hud.AddChild(dim);
		if (_net == null) Ground.Held = Air.Held = true;
	}

	/// <summary>Returns whether there was a guide to close.</summary>
	bool CloseGuide()
	{
		if (_guide == null) return false;
		_guide.QueueFree();
		_guide = null;
		Ground.Held = Air.Held = _held;
		return true;
	}

	/// <summary>The line under the name: what it costs, or what stands between the player and it.</summary>
	string Standing(TowerDef def, Seat seat, Hero? placed)
	{
		string live = _net != null ? "  The match carries on while you read." : "";
		if (placed != null) return $"In the garden at level {placed.Level}.{live}";
		if (def is not HeroDef && !Open(def)) return $"Locked: opens at {def.UnlockPops:N0} lifetime pops, and you have {_lifetime:N0}.{live}";
		int cost = def is HeroDef h ? GameData.Priced(GameData.HeroCost(h, seat.Mods)) : CostOf(def, seat);
		string short_ = seat.Coins < cost ? $" You need {cost - seat.Coins} more." : "";
		return $"{cost} coins.{short_} Drag its tile onto the garden to place it.{live}";
	}

	// ------------------------------------------------------------ pieces

	static VBoxContainer Stack(int gap)
	{
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", gap);
		return box;
	}

	/// <summary>Text that wraps to the width it is given. It lets touches through, so the page can be dragged.</summary>
	Label Para(string text, int size, Color? color = null)
	{
		var l = Words(text, size, color ?? Ink);
		l.HorizontalAlignment = HorizontalAlignment.Left;
		l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		return l;
	}

	/// <summary>A pale box holding a few lines.</summary>
	static VBoxContainer Entry(Container into, bool lit = false)
	{
		var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		panel.AddThemeStyleboxOverride("panel", Box(new Color(lit ? "e4f2c4" : "fff8e6"), new Color(lit ? "6a9a2a" : "c9ac72"), lit ? 3 : 2, 12, 12f));
		var lines = Stack(2);
		panel.AddChild(lines);
		into.AddChild(panel);
		return lines;
	}

	static HBoxContainer Columns(Container into)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 14);
		into.AddChild(row);
		return row;
	}

	static VBoxContainer Column(HBoxContainer row)
	{
		var col = Stack(8);
		col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		row.AddChild(col);
		return col;
	}

	void Facts(Container into, params (string name, string value)[] facts)
	{
		var flow = new HFlowContainer();
		flow.AddThemeConstantOverride("h_separation", 10);
		flow.AddThemeConstantOverride("v_separation", 8);
		into.AddChild(flow);
		foreach (var (name, value) in facts)
		{
			var chip = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
			chip.AddThemeStyleboxOverride("panel", Box(new Color("efe0b6"), new Color("b99a62"), 2, 999, 16f));
			chip.AddChild(Words(name == "" ? value : $"{name}: {value}", 20, Ink));
			flow.AddChild(chip);
		}
	}

	void Opening(Container body, TowerDef def, string? modded = null)
	{
		var row = Columns(body);
		var what = Column(row);
		what.AddChild(Para("What it does", 24, GuideHead));
		what.AddChild(Para(def.About, 21));
		var how = Column(row);
		how.AddChild(Para("How it attacks", 24, GuideHead));
		how.AddChild(Para(def.Shot, 21));
		if (modded != null) how.AddChild(Para(modded, 21, GuideHead));
	}

	// ------------------------------------------------------------ bugs

	void BugGuide(Container body, TowerDef def)
	{
		Opening(body, def);
		var bug = new Tower(def);
		var facts = new List<(string, string)>
		{
			("Range", def.Base.GetValueOrDefault("wholeMap") > 0f ? "the whole track" : def.MinRange > 0f ? $"{def.Range:0}, not closer than {def.MinRange:0}" : $"{def.Range:0}"),
		};
		if (bug.Hunts) facts.Add(("Targets", "the strongest bubble, bosses first"));
		if (def.Swims) facts.Add(("On water", $"goes on ponds, where it reaches {def.Base.GetValueOrDefault("waterRange") * 100f:0}% further and taps {def.Base.GetValueOrDefault("waterRate") * 100f:0}% faster"));
		if (def.Cooldown > 0f) facts.Add((def.Id == "cricket" ? "Chirps" : "Attacks", $"every {def.Cooldown:0.##} s"));
		if (def.Pops > 0f) facts.Add(("Strips", def.Id == "firefly" ? $"{def.Pops:0.#} layers a second" : def.Pops == 1f ? "1 layer a hit" : $"{def.Pops:0.#} layers a hit"));
		else if (def.Id == "farmant") facts.Add(("Strips", "nothing: it pays coins"));
		else if (def.Id != "cricket") facts.Add(("Strips", "nothing until upgraded"));
		// Says what it counts itself: pierce, beams, balls or webs.
		if (bug.PierceText is { } reach) facts.Add(("", reach.Replace("    ", "  ·  ")));
		facts.Add(("Night", bug.NightText.Replace("Night: ", "")));
		if (bug.Targets)
		{
			bool hunter = def.Paths.Any(p => p.Tiers.Any(t => t.Mods.ContainsKey("menderMode")));
			facts.Add(("Targeting", "First, Last, Strong or Close" + (hunter ? ", and Mender with Hunter" : "")));
		}
		bug.Free();
		Facts(body, facts.ToArray());

		var rules = GameData.Rules;
		body.AddChild(Para("Upgrades", 24, GuideHead));
		body.AddChild(Para($"Each {def.Name} has {rules.Points} upgrade points to spread over three paths, bought from the top down. " +
			$"Only {(rules.CapstonesPerBug == 1 ? "one" : $"{rules.CapstonesPerBug}")} tier 6 {def.Name} each run. Selling gives back {rules.SellBack * 100f:0}% of what you paid.", 20, GuideSoft));
		if (def.LateBoost.Length == 3 && def.Id != "farmant")
			body.AddChild(Para($"Once any path reaches tier 4, 5 or 6, every hit also strips {string.Join(", ", def.LateBoost.Select(x => $"{Mathf.RoundToInt((x - 1f) * 100f)}%"))} more.", 20, GuideSoft));
		var row = Columns(body);
		bool area = def.Base.GetValueOrDefault("pierce") > 1f;
		for (int p = 0; p < def.Paths.Count; p++)
		{
			var path = def.Paths[p];
			var col = Column(row);
			col.AddChild(Para(path.Name, 23, new Color(p switch { 0 => "b8520c", 1 => "1d6f9c", _ => "3c6e1c" })));
			for (int t = 0; t < path.Tiers.Count; t++)
			{
				var up = path.Tiers[t];
				var lines = Entry(col);
				lines.AddChild(Para($"{t + 1}. {up.Name}  ·  {GameData.Priced(Tower.BasePrice(def, p, t))}", 20));
				int more = area ? Mathf.RoundToInt(up.Mods.GetValueOrDefault("pierce")) : 0;
				lines.AddChild(Para(up.Desc + (more > 0 ? $"  (+{more} pierce)" : ""), 19, GuideSoft));
			}
		}
	}

	// ------------------------------------------------------------ heroes

	void HeroGuide(Container body, HeroDef def, Seat seat, Hero? placed)
	{
		var mods = seat.Mods;
		var hero = new Hero(def, mods);
		var attack = hero.ModIn("attack");
		Opening(body, def, attack == null ? null : $"With {attack.Name}: {attack.Text}");
		Facts(body,
			("Range", def.Range > 0f ? $"{hero.Range:0}" : def.Id == "brewster" ? $"his beers reach {hero.Aura:0}" : "the whole track, through its helpers"),
			("Night", hero.NightText.Replace("Night: ", "")),
			("Ability", hero.HasAbility ? hero.AbilityName : "none"),
			("Selling", "a hero cannot be sold"));

		var row = Columns(body);
		var levels = Column(row);
		var powers = Column(row);
		var changes = Column(row);
		var rules = GameData.HeroRules;

		levels.AddChild(Para("Levelling up", 24, GuideHead));
		levels.AddChild(Para($"No upgrades to buy. A hero levels up from time spent in rounds and from every layer anyone pops, up to level {rules.MaxLevel}.", 19, GuideSoft));
		if (def.Growth.Count > 0)
		{
			var each = Entry(levels);
			each.AddChild(Para("Every level", 20));
			string grows = string.Join(", ", def.Growth.Select(g => Grows(g.Key, g.Value)));
			each.AddChild(Para(char.ToUpper(grows[0]) + grows[1..], 19, GuideSoft));
		}
		var milestones = def.Steps.Select(s => (s.Level, text: string.Join(", ", s.Mods.Select(m => Gains(m.Key, m.Value))))).ToList();
		if (hero.HasAbility) milestones.Add((rules.AbilityLevel, $"{hero.AbilityName} unlocks"));
		if (milestones.Count > 0)
		{
			var marks = Entry(levels);
			foreach (var (level, text) in milestones.OrderBy(m => m.Level))
				marks.AddChild(Para($"Level {level}: {text}", 19));
		}
		foreach (int level in new[] { placed?.Level ?? 0, 1, 10, rules.MaxLevel }.Distinct().Where(l => l > 0))
		{
			bool now = level == placed?.Level;
			hero.SetLevel(level);
			var lines = Entry(levels, now);
			lines.AddChild(Para(now ? $"Now, at level {level}" : $"At level {level}", 20));
			lines.AddChild(Para(hero.StatsText.Replace("  ·  ", "\n") + (def.Range > 0f ? $"\nRange: {hero.Range:0}" : ""), 19, GuideSoft));
		}

		powers.AddChild(Para("Ability", 24, GuideHead));
		var ability = Entry(powers);
		if (hero.HasAbility)
		{
			ability.AddChild(Para(hero.AbilityName, 21));
			ability.AddChild(Para(hero.ModIn("ability")?.Text ?? def.AbilityText, 19, GuideSoft));
			foreach (int level in new[] { rules.AbilityLevel, rules.MaxLevel })
			{
				hero.SetLevel(level);
				ability.AddChild(Para($"Level {level}: {hero.AbilityNumbers}. Ready every {hero.FullCooldown:0} s.", 19));
			}
			ability.AddChild(Para($"Tap its tile to use it{(hero.NeedsSpot ? ", then tap the garden" : "")}. It recharges only while a round is running.", 19, GuideSoft));
		}
		else ability.AddChild(Para("None. Everything it has is in the attack and the passive.", 19, GuideSoft));

		powers.AddChild(Para("Passive", 24, GuideHead));
		var passive = hero.ModIn("passive");
		if (passive != null) Power(powers, passive.Name, passive.Text);
		else if (def.Id == "vex")
		{
			// Vex's passive is two things, and a mod replaces one of them.
			ModDef? soften = hero.ModIn("soften"), venom = hero.ModIn("nightVenom");
			Power(powers, soften?.Name ?? "Softening Venom", soften?.Text ?? "Other bugs' hits take 25% more off poisoned bubbles.");
			Power(powers, venom?.Name ?? "Night Venom", venom?.Text ?? "Poisoned bubbles glow in the dark.");
		}
		else if (def.Passive != "") Power(powers, def.Passive, def.PassiveText);
		else Power(powers, "None", "It has no passive of its own. A Passive mod can give it one.");

		changes.AddChild(Para("Mods", 24, GuideHead));
		bool open = Mine(seat) && Save.ModsUnlocked(def.Id);
		changes.AddChild(Para(!Mine(seat) ? "The mods its owner brought are marked."
			: open ? "Turned on from the Heroes screen before a match, one for each slot. Each makes the hero cost more."
			: $"Mods unlock at {rules.ModUnlockPops:N0} hero pops with this hero. You have {Save.HeroPops(def.Id):N0}.", 19, GuideSoft));
		foreach (var mod in def.Mods)
		{
			bool on = mods.Any(m => m.Id == mod.Id);
			var lines = Entry(changes, on);
			lines.AddChild(Para($"{mod.SlotName}: {mod.Name}{(on ? "  (on this match)" : "")}", 20));
			lines.AddChild(Para(mod.Text, 19));
			lines.AddChild(Para($"You give up: {mod.GiveUp}. Costs {mod.Weight * rules.ModCost * 100f:0}% more.", 19, GuideSoft));
		}
		hero.Free();
	}

	bool Mine(Seat seat) => seat == Me;

	void Power(Container into, string name, string text)
	{
		var lines = Entry(into);
		lines.AddChild(Para(name, 21));
		lines.AddChild(Para(text, 19, GuideSoft));
	}

	/// <summary>A hero's per-level growth in words.</summary>
	static string Grows(string key, float v) => key switch
	{
		"rate" => $"{v * 100f:0.#}% faster attacks",
		"range" => $"{v * 100f:0.#}% more range",
		"boost" => $"{v * 100f:0.#}% stronger glow",
		"zoneTime" => $"ability lasts {v:0.##} s longer",
		"venomRate" => $"poison strips {v:0.#} more layer a second",
		"perch" => $"perch reaches {v:0.#} further",
		"perchRate" => $"perch speeds bugs {v * 100f:0.#}% more",
		"recharge" => $"ability waits {v * 100f:0.#}% less",
		"beerReach" => $"beers reach {v:0.#} further",
		_ => key,
	};

	/// <summary>What arrives at one level.</summary>
	static string Gains(string key, float v) => key switch
	{
		"pops" => $"{v:0} more layer a hit",
		"pierce" => $"{v:0} more pierce",
		"shots" => $"{v:0} more sting a shot",
		"helpers" => $"{v:0} more helper bee",
		"beer" => $"beers add {v:0} more layer",
		"keepBeer" => "beers never wear off",
		_ => key,
	};
}
