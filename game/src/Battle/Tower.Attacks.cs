using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>What each bug does with its stats.</summary>
public partial class Tower
{
	const float StingSpeed = 1300f, PierceReach = 110f;

	protected Battle? _battle;
	protected float _cd = 0.3f;
	float _ramp, _spinTick;
	/// <summary>How far round the orbit blades are. It turns faster as the bug does.</summary>
	float _orbit;
	int _attacks, _pulses, _spits;
	/// <summary>Attacks made off the cooldown, for the dev checks.</summary>
	public int Swings { get; private set; }
	bool _alt;
	Bubble? _beamMain;
	/// <summary>Which turn each orbit blade is on, and the bubbles it has cut in it.</summary>
	readonly int[] _bladeTurn = new int[8], _bladeCuts = new int[8];
	readonly List<Bubble> _beamTargets = new();
	Bubble? _through;
	/// <summary>Seconds until a Supernova Lantern Bug can blast again.</summary>
	float _nova;
	/// <summary>Bubbles this Firefly has set alight that are still burning.</summary>
	readonly List<Bubble> _burning = new();
	/// <summary>How many it has alight, for the dev checks.</summary>
	public int Alight => _burning.Count(b => !b.Dead && b.BurnTime > 0f);

	/// <summary>Seconds a boss's slam keeps this bug from attacking. Heroes are never jammed.</summary>
	public float StunLeft;

	public void Update(float dt, Battle battle)
	{
		_battle = battle;
		Animate(dt);
		if (IsGhost || _sellT >= 0f || _placeT < 1f) { _beamTargets.Clear(); _through = null; return; }
		if (Strides) RunRipples(dt, battle);
		if (StunLeft > 0f)
		{
			StunLeft -= dt;
			_beamTargets.Clear();
			_through = null;
			return;
		}
		Act(dt, battle);
	}

	/// <summary>One frame of fighting, once the bug stands.</summary>
	protected virtual void Act(float dt, Battle battle)
	{
		if (Hunts) { Hunt(dt, battle); return; }
		if (Strides) { Stride(dt, battle); return; }
		if (Def.Id == "farmant") { Farm(dt, battle); return; }
		if (Def.Id == "antnest") { Nest(dt, battle); return; }
		if (Def.Id == "antlion") { Antlion(dt, battle); return; }
		bool zones = Def.Id is "spittlebug" or "snail" or "stinkbug" or "whirligig";
		var inRange = Prefer(battle.Aim(this, Position, Range, Def.MinRange, hazyToo: zones));
		var target = inRange.FirstOrDefault();
		if (target != null)
		{
			float want = DMath.Angle(target.Pos - Position) + Mathf.Pi / 2f;
			Facing = Mathf.LerpAngle(Facing, want, Mathf.Min(1f, dt * 14f));
		}
		else if (Def.Id != "snail") Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;

		if (Def.Id == "firefly") { Beam(dt, battle, inRange); return; }
		if (Def.Id == "gardenspider") { Spider(dt, battle); return; }
		if (Has("blades"))
		{
			_orbit += dt * 3.4f * (1f + S("bladeSpeed")) * RateBuff;
			Orbit(battle);
		}
		if (Has("ring")) foreach (var b in inRange) Kindle(b);
		if (Has("supernova")) Supernova(dt, battle);
		if (Has("wind")) Wind(dt, battle);
		if (Has("spin")) Spin(dt, battle);

		_cd -= dt * Rate;
		bool always = Def.Id == "cricket";
		if (_cd > 0f || (target == null && !always)) { _cd = Mathf.Max(_cd, 0f); return; }
		// Carry the remainder over, so very fast attackers are not capped by the frame rate.
		_cd = Mathf.Max(_cd + Def.Cooldown, 0f);
		Swings++;
		Attack(battle, target);
		if (EchoBuff && ++_attacks % 5 == 0) Attack(battle, target);
	}

	void Attack(Battle battle, Bubble? target)
	{
		switch (Def.Id)
		{
			case "bee": Sting(battle, target!); break;
			case "beetle": Bomb(battle, target!); break;
			case "spittlebug": Spit(battle, target!); break;
			case "dragonfly": Pulse(battle); break;
			case "mosquito": Needle(battle, target!); break;
			case "cricket": Chirp(battle); break;
			case "mantis": Sweep(battle); break;
			case "snail": Slime(battle, target!); break;
			case "lanternbug": Flash(battle); break;
			case "weevil": Jab(battle, target!); break;
			case "tumblebug": Roll(battle, target!); break;
			case "atlasmoth": Arc(battle, target!); break;
			case "ladybird": Throw(battle, target!); break;
			case "stinkbug": Stink(battle, target!); break;
			case "whirligig": Whirl(battle, target!); break;
			case "rhinobeetle": Slam(battle); break;
		}
	}

	// ------------------------------------------------------------ bee

	void Sting(Battle battle, Bubble target)
	{
		_squash = 0.8f; _recoil = 7f; _burst = 1f;
		int count = N("shots");
		float speed = StingSpeed * ShotSpeedBuff;
		var targets = Prefer(battle.Aim(this, Position, Range));

		void Fire(Vector2 from, Bubble at, float turn)
		{
			var aim = battle.PointAhead(at, from.DistanceTo(at.Pos) / speed);
			var dir = DMath.Turned((aim - from).Normalized(), turn);
			int pierce = Pierce;
			battle.Fire(new Shot
			{
				Pos = from,
				Dir = dir,
				Speed = speed,
				Pops = Pops,
				Ramp = S("ramp"),
				Pierce = pierce,
				Homing = Has("homing") || Has("volleyAll"),
				Retarget = Has("retarget"),
				NightSight = NightSight,
				Target = at,
				Travel = from.DistanceTo(aim) + 50f + (pierce > 1 ? 160f : 0f) + (Has("homing") ? 120f : 0f),
				Size = Mathf.Min(1.9f, 1f + 0.12f * Tiers[1]),
				Color = new Color(Tiers[1] >= 5 ? "ff6a4a" : Tiers[1] >= 3 ? "c8ecff" : "ffd45e"),
			});
		}

		if (Has("volleyAll"))
		{
			foreach (var b in targets)
				for (int i = 0; i < Mathf.Min(count, 3); i++) Fire(Muzzle(55f), b, (i - (Mathf.Min(count, 3) - 1) / 2f) * 0.25f);
			return;
		}
		for (int i = 0; i < count; i++)
		{
			float lane = i - (count - 1) / 2f;
			if (Has("fan"))
				// A homing fan splits up over the bubbles in range.
				Fire(Muzzle(55f), Has("homing") && targets.Count > 0 ? targets[i % targets.Count] : target, lane * 0.22f);
			else Fire(Muzzle(55f) + Forward.Orthogonal() * lane * 16f, target, 0f);
		}
	}

	// ------------------------------------------------------------ beetle

	void Lob(Battle battle, Vector2 from, Vector2 to, float dur, float height, float radius, Color fill, Color edge, Action land, float delay = 0f)
	{
		battle.Air.Add(dur / ShotSpeedBuff, (c, p) =>
		{
			var pos = from.Lerp(to, p) + new Vector2(0, -Mathf.Sin(p * Mathf.Pi) * height);
			float r = radius * (1f + Mathf.Sin(p * Mathf.Pi) * 0.5f);
			c.DrawCircle(pos, r + 2.5f, edge);
			c.DrawCircle(pos, r, fill);
			c.DrawCircle(pos + new Vector2(-r * 0.3f, -r * 0.35f), r * 0.28f, new Color(1, 1, 1, 0.7f));
		}, land, delay);
	}

	void Bomb(Battle battle, Bubble target)
	{
		_squash = 1f; _recoil = 14f;
		float pops = Pops, size = 1f + S("radius");
		float radius = S("blast") * size, knock = S("knock"), fire = S("burnRing");
		float miniPops = Mathf.Max(1f, Mathf.Floor(pops * 0.6f)) + S("miniPops");
		int minis = N("minis"), bombs = N("bombs");
		bool seek = Has("seek");
		int pierce = Pierce;
		var shell = new Color("2a2018");
		var from = Muzzle(40f);
		if (Tiers[2] >= 2) { _alt = !_alt; from += Forward.Orthogonal() * (_alt ? -11f : 11f) * K; }
		var lead = battle.PointAhead(target, 0.5f);

		void Mini(Vector2 start, Vector2 spot) => Lob(battle, start, spot, 0.28f, 40f, 8f, shell, Colors.Black, () => battle.Explode(spot, 48f, miniPops, Mathf.Max(3, pierce / 2)));

		for (int n = 0; n < bombs; n++)
		{
			var to = n == 0 ? lead : target.Lane.At(Mathf.Min(target.Lane.Length, target.Dist + target.Velocity * 0.5f) - 80f * n);
			Lob(battle, from, to, 0.5f, 120f - 20f * n, 13f, shell, Colors.Black, () =>
			{
				battle.Explode(to, radius, pops, pierce);
				if (knock > 0f) battle.Push(to, radius, knock);
				if (fire > 0f) battle.AddPuddle(new Puddle { Pos = to, Radius = radius * 0.7f, Left = 3f, Kind = PuddleKind.Fire, Dps = fire, Pierce = pierce });
				if (minis == 0) return;
				var near = seek ? battle.Aim(this, to, 220f).OrderBy(b => b.Pos.DistanceSquaredTo(to)).Take(minis).ToList() : new List<Bubble>();
				for (int i = 0; i < minis; i++)
					Mini(to, i < near.Count ? near[i].Pos : to + DMath.FromAngle(i * Mathf.Tau / minis + 0.5f) * 90f);
			});
		}
		if (Has("barrage"))
			foreach (var spot in battle.TrackSpots(Position, Range, N("barrage"))) Mini(from, spot);
		for (int i = 0; i < 4; i++)
		{
			var drift = Forward * 40f + new Vector2((i - 1.5f) * 12f, -20f);
			battle.Air.Add(0.5f, (c, p) => c.DrawCircle(from + drift * p, 9f + 14f * p, new Color(0.84f, 0.86f, 0.87f, 0.6f * (1f - p))));
		}
	}

	// ------------------------------------------------------------ spittlebug and snail

	Puddle Zone(PuddleKind kind, Vector2 at, float radius, float life) => new()
	{
		Pos = at, Radius = radius, Left = life, Kind = kind, Owner = this, Pierce = Pierce,
		Slow = S("slow"), Wet = S("wet"), Dps = S("dps"), Stack = Has("stack"), Grow = Has("grow") || Has("bog"),
		EntryStop = S("entryStop"), Glue = S("glue"), PullIn = S("pullIn"), Trap = S("trap"), TrapSlow = S("trapSlow"),
		SendBack = S("sendBack"), Linger = S("linger"), Bog = Has("bog"), NoRegrow = Has("noRegrow"),
		Solid = Has("solid"), Soften = S("soften"), SendEvery = S("sendEvery"),
	};

	void Spit(Battle battle, Bubble target)
	{
		_squash = 0.9f; _recoil = -5f;
		float radius = S("blob") * (1f + S("radius")), life = S("duration") * (1f + S("lasts"));
		var lead = battle.PointAhead(target, 0.9f);

		void Throw(Vector2 spot, float seconds)
		{
			var zone = Zone(PuddleKind.Foam, spot, radius, seconds);
			Lob(battle, Muzzle(60f), spot, 0.55f, 90f, 12f, Tiers[1] >= 1 ? new Color("e6f98a") : Colors.White, new Color("9fb4bf"), () => battle.AddPuddle(zone));
		}

		float leadAt = Mathf.Min(target.Lane.Length, target.Dist + target.Velocity * 0.9f);
		for (int i = 0; i < N("puddles") + N("trail"); i++)
			Throw(i == 0 ? lead : target.Lane.At(leadAt - 100f * i), life);
		// Every third spit floods the whole stretch of track in range.
		if (Has("flood") && _spits++ % 3 == 0)
			foreach (var spot in battle.TrackSpots(Position, Range, 14)) Throw(spot, 6f);
		if (Has("acidRain"))
		{
			var rain = Zone(PuddleKind.Rain, Position, Range, Def.Cooldown / Rate + 0.1f);
			// Rain wears bubbles down but does not slow them: it covers far too much track for that.
			(rain.Dps, rain.Grow, rain.Slow) = (S("acidRain"), false, 0f);
			battle.AddPuddle(rain);
		}
	}

	void Slime(Battle battle, Bubble target)
	{
		_squash = 0.7f; _recoil = -5f;
		var to = battle.PointAhead(target, 0.9f);
		var zone = Zone(PuddleKind.Slime, to, S("blob") * (1f + S("radius")), S("duration") * (1f + S("lasts")));
		Lob(battle, Muzzle(55f), to, 0.6f, 70f, 11f, new Color("b8d8a0"), new Color("5a7a44"), () => battle.AddPuddle(zone));
	}

	// ------------------------------------------------------------ dragonfly

	void Pulse(Battle battle)
	{
		_squash = 0.6f; _burst = 3f;
		float deep = Has("deepFreeze") && ++_pulses % 4 == 0 ? S("deepFreeze") : 0f;
		for (int i = 0; i < N("pulses"); i++)
		{
			float wait = i * 0.3f;
			if (i == 0) Wave(battle, deep);
			else battle.Air.Add(wait, (_, _) => { }, () => Wave(battle, 0f));
		}
	}

	void Wave(Battle battle, float deep)
	{
		var color = new Color(Tiers[0] >= 3 ? "bfeaff" : Tiers[1] >= 3 ? "ffffff" : "c8fff0");
		float range = Range;
		battle.Air.Ring(Position, range, color, 0.6f, 14f);
		battle.Air.Ring(Position, range * 0.8f, color, 0.5f, 6f, 0.12f);
		if (deep > 0f) battle.Air.Ring(Position, range, new Color("5ac8ff"), 0.8f, 30f);
		foreach (var b in battle.Nearest(Position, range, Pierce))
		{
			b.Slow(1f - S("slow"), S("slowTime"));
			// The long freeze comes too seldom to hold anything for ever, so the short one does not block it.
			if (deep > 0f) b.Freeze(deep, once: true);
			else if (Has("freeze")) b.Freeze(S("freeze"));
			if (Has("push")) b.Haul(S("push"));
			if (Pops > 0f) battle.Pop(b, Pops, color);
		}
		var centre = Position;
		for (int i = 0; i < 7; i++)
		{
			float a = Mathf.Tau * i / 7f;
			battle.Air.Add(0.6f, (c, p) =>
			{
				float r = 40f + (range - 40f) * (1f - Mathf.Pow(1f - p, 3f));
				float ang = a + p * 0.9f;
				c.DrawArc(centre, r, ang, ang + 0.28f, 8, new Color(1, 1, 1, 1f - p), 6f, true);
			});
		}
	}

	void Wind(float dt, Battle battle)
	{
		foreach (var b in battle.Nearest(Position, Range, Pierce)) b.Haul(120f * dt);
	}

	void Spin(float dt, Battle battle)
	{
		foreach (var b in battle.Nearest(Position, Range, Pierce)) b.Haul(70f * dt, b.Lane.OffsetNear(Position, b.Dist));
		if ((_spinTick -= dt) > 0f) return;
		_spinTick = 1f;
		foreach (var b in battle.Nearest(Position, Range, Pierce)) battle.Pop(b, Pops, new Color("c8fff0"));
	}

	// ------------------------------------------------------------ mosquito

	void Needle(Battle battle, Bubble target)
	{
		_recoil = -13f; _squash = 0.5f;
		var targets = Prefer(battle.Aim(this, Position, Range));
		for (int i = 0; i < N("shots"); i++)
		{
			var at = i < targets.Count ? targets[i] : target;
			battle.Air.Add((0.12f + 0.12f * i) / ShotSpeedBuff, (_, _) => { }, () => Strike(battle, at));
		}
		if (Has("execute"))
			foreach (var b in targets.Where(b => b.Layers <= N("execute")))
			{
				Streak(battle, b.Pos, new Color("ff8a7a"), 4f);
				battle.Destroy(b);
			}
	}

	void Streak(Battle battle, Vector2 to, Color color, float width)
	{
		var from = Muzzle(96f);
		var end = from + (to - from) * 1.08f;
		battle.Air.Add(0.2f, (c, p) =>
		{
			c.DrawLine(from, end, new Color(color, 1f - p), width, true);
			c.DrawCircle(from, 12f + 14f * p, new Color(1, 1, 1, 1f - p));
		});
	}

	void Strike(Battle battle, Bubble target)
	{
		var at = target.Pos;
		Streak(battle, at, new Color("eef4fa"), 6f + Tiers[1]);
		if (!target.Dead)
		{
			// A piercing needle carries on into the bubbles packed around its mark.
			var behind = battle.InRange(at, PierceReach).Where(b => b != target)
				.OrderBy(b => b.Pos.DistanceSquaredTo(at)).Take(Pierce - 1).ToList();
			battle.PopThen(target, NeedleLayers(target), Colors.White, b =>
			{
				if (Has("stun")) b.Freeze(S("stun"));
				if (Has("mark")) b.Mark(S("mark"), 2.5f);
			});
			foreach (var b in behind) battle.Pop(b, NeedleLayers(b), Colors.White);
		}
		_recoil = 9f;
	}

	/// <summary>Boss Bane and Mender Hunter hit harder against what they are named for.</summary>
	float NeedleLayers(Bubble b) => Pops
		* (b.IsBoss ? 1f + S("bossBane") : 1f)
		* (b.Kind == BubbleKind.Mender && Has("menderHunter") ? 3f : 1f);

	// ------------------------------------------------------------ cricket

	void Chirp(Battle battle)
	{
		_squash = 0.5f; _burst = 1.5f;
		battle.Air.Ring(Position, Range, new Color("ffd45e"), 0.7f, 8f);
		battle.Air.Ring(Position, Range * 0.6f, new Color("fff2b0"), 0.6f, 4f);
		var at = Position;
		var fill = new Color(Tiers[2] >= 3 ? "ffd45e" : "fff6d0");
		var ink = new Color("3a2410");
		for (int i = 0; i < 3; i++)
		{
			float ox = (i - 1) * 50f, phase = i * 0.7f;
			battle.Air.Add(1.2f, (c, p) =>
			{
				float a = 1f - p * p;
				var n = at + new Vector2(ox + Mathf.Sin(p * 9f + phase) * 14f, -60f - p * 110f);
				c.DrawCircle(n, 11f, new Color(ink, a));
				c.DrawCircle(n, 8f, new Color(fill, a));
				c.DrawPolyline(new[] { n + new Vector2(8, -2), n + new Vector2(8, -30), n + new Vector2(20, -20) }, new Color(ink, a), 4f, true);
			});
		}
	}

	/// <summary>What this Cricket gives the bugs around it.</summary>
	public float Buff(string key) => S(key);

	// ------------------------------------------------------------ mantis

	void Sweep(Battle battle)
	{
		Slash(battle);
		for (int i = 1; i < N("sweeps"); i++) battle.Air.Add(0.22f * i, (_, _) => { }, () => Slash(battle));
	}

	void Slash(Battle battle)
	{
		_arms = 1f; _squash = 0.8f;
		float radius = Range;
		var centre = Position;
		// A full circle, or a half circle in front.
		float span = Has("fullCircle") ? Mathf.Tau : Mathf.Pi;
		float ahead = Facing - Mathf.Pi / 2f, start = ahead - span / 2f;
		var color = new Color(Tiers[1] >= 6 ? "c89aff" : Tiers[1] >= 5 ? "ff9a8a" : "e8ffc8");
		battle.Air.Add(0.32f, (c, p) =>
		{
			float a = start + span * (1f - Mathf.Pow(1f - p, 3f));
			c.DrawArc(centre, radius * 0.86f, Mathf.Max(start, a - 2.6f), a, 40, new Color(color, 1f - p * 0.8f), 18f, true);
			c.DrawArc(centre, radius * 0.94f, Mathf.Max(start, a - 1.6f), a, 24, new Color(1, 1, 1, 1f - p), 6f, true);
		});
		var reached = battle.InRange(centre, radius)
			.Where(b => span >= Mathf.Tau || Mathf.Abs(Mathf.AngleDifference(ahead, DMath.Angle(b.Pos - centre))) <= span / 2f)
			.OrderByDescending(b => b.Ahead).Take(Pierce).ToList();
		foreach (var b in reached)
		{
			if (Has("sweepSlow")) b.Slow(1f - S("sweepSlow"), 1.2f);
			battle.Pop(b, Pops, new Color("d8f58a"));
		}
		if (!Has("pull")) return;
		foreach (var b in battle.Nearest(centre, radius * 1.7f, Pierce))
		{
			float middle = b.Lane.OffsetNear(centre, b.Dist);
			if (Has("hold") && !b.Held)
			{
				b.Held = true;
				// A boss is too big to be dragged straight to the middle.
				if (!b.IsBoss) b.Dist = Mathf.Min(b.Dist, middle);
				b.Freeze(S("hold"), once: true);
			}
			else b.Haul(S("pull"), middle);
		}
		for (int i = 0; i < 3; i++)
		{
			float off = Mathf.Tau * i / 3f;
			battle.Air.Add(0.8f, (c, p) => c.DrawArc(centre, radius * (1.7f - p), off + p * 5f, off + p * 5f + 1.4f, 20, new Color(0.9f, 1f, 0.85f, 1f - p), 7f, true));
		}
	}

	float BladeAngle(int i) => _orbit + i * Mathf.Tau / N("blades");
	Vector2 Blade(int i) => Position + DMath.FromAngle(BladeAngle(i)) * Def.Footprint * 1.9f;

	void Orbit(Battle battle)
	{
		int count = N("blades");
		float again = 1.4f / (1f + S("bladeSpeed")) / Mathf.Sqrt(count) / RateBuff;
		for (int i = 0; i < count; i++)
		{
			// A blade cuts no more than its pierce in bubbles each turn.
			int turn = Mathf.FloorToInt(BladeAngle(i) / Mathf.Tau);
			if (turn != _bladeTurn[i]) (_bladeTurn[i], _bladeCuts[i]) = (turn, 0);
			foreach (var b in battle.InRange(Blade(i), 34f).OrderByDescending(b => b.Ahead).ToList())
			{
				if (_bladeCuts[i] >= Pierce) break;
				if (battle.Time - b.LastBlade <= again) continue;
				_bladeCuts[i]++;
				b.LastBlade = battle.Time;
				battle.Pop(b, 1f + S("bladePops"), new Color("ffd45e"));
			}
		}
	}

	// ------------------------------------------------------------ firefly

	void Beam(float dt, Battle battle, List<Bubble> inRange)
	{
		_beamTargets.Clear();
		_through = null;
		if (Has("aura"))
			foreach (var b in battle.Nearest(Position, Range * 0.7f, N("burns"))) Ignite(b);
		_beamTargets.AddRange(inRange.Take(N("beams")));
		if (_beamTargets.Count == 0)
		{
			_ramp = Mathf.Max(0f, _ramp - dt * (Has("hold") ? 0.5f : 2f));
			return;
		}
		// The beam ramps on one bubble and starts over on a new one, unless the old one was popped and it can hold.
		var main = _beamTargets[0];
		if (_beamMain != null && main != _beamMain && !(Has("hold") && _beamMain.Dead)) _ramp = 0f;
		_beamMain = main;
		_ramp = Mathf.Min(1f, _ramp + dt * RateBuff * (1f + S("rampSpeed")) / 3f);
		float perSecond = Pops * (1f + _ramp * (S("rampMax") - 1f));
		if (Has("through"))
		{
			var line = (main.Pos - Position).Normalized();
			_through = battle.InRange(Position, Range * 1.3f)
				.Where(b => b != main && (b.Pos - main.Pos).Dot(line) > 0f && Mathf.Abs((b.Pos - main.Pos).Cross(line)) < 45f)
				.OrderBy(b => b.Pos.DistanceSquaredTo(main.Pos)).FirstOrDefault();
		}
		foreach (var b in _through == null ? _beamTargets : _beamTargets.Append(_through).ToList())
		{
			if (Has("burn")) Ignite(b);
			battle.Pop(b, perSecond * dt, Colors.White, quiet: true);
		}
	}

	/// <summary>A Firefly can only keep so many bubbles alight, however fast its light moves between them.</summary>
	void Ignite(Bubble b)
	{
		_burning.RemoveAll(o => o.Dead || o.BurnTime <= 0f);
		if (!_burning.Contains(b))
		{
			if (_burning.Count >= N("burns")) return;
			_burning.Add(b);
		}
		b.Burn(S("burn"), S("burnTime"), S("spread"), this);
	}

	// ------------------------------------------------------------ lantern bug

	/// <summary>Where the lantern is: its head.</summary>
	Vector2 Lamp => Muzzle(34f);

	void Flash(Battle battle)
	{
		_squash = 0.5f; _burst = 1.5f;
		var from = Lamp;
		var color = new Color(Has("burn") ? "ffb04a" : "fff0a0");
		battle.Air.Ring(from, Def.Footprint * 1.6f, color, 0.3f, 8f);
		foreach (var b in battle.Nearest(Position, Range, Pierce))
		{
			var to = b.Pos;
			battle.Air.Add(0.18f, (c, p) =>
			{
				c.DrawLine(from, to, new Color(color, 0.55f * (1f - p)), 9f, true);
				c.DrawCircle(to, 10f + 14f * p, new Color(1, 1, 0.85f, 1f - p));
			});
			if (Has("burn")) Kindle(b);
			battle.Pop(b, Pops, color);
		}
	}

	/// <summary>Sets a bubble alight. While it burns, or for good with Lasting Glow, it can be seen in the dark.</summary>
	void Kindle(Bubble b)
	{
		float seconds = Has("forever") ? float.PositiveInfinity : S("burnTime");
		b.Burn(S("burn"), seconds, S("spread"), this);
		b.Glow(Has("lasting") ? float.PositiveInfinity : seconds);
	}

	void Supernova(float dt, Battle battle)
	{
		if ((_nova -= dt) > 0f) return;
		var all = battle.InRange(Position, Range).ToList();
		if (all.Count == 0) return;
		_nova = S("supernova");
		_burst = 3f;
		float reach = Mathf.Min(Range, 1200f);
		battle.Air.Ring(Position, reach, new Color("fff6c0"), 0.7f, 34f);
		battle.Air.Ring(Position, reach * 0.7f, new Color("ffb03a"), 0.6f, 18f, 0.08f);
		foreach (var b in all) battle.Pop(b, S("supernova"), new Color("ffd45e"));
	}

	// ------------------------------------------------------------ drawing

	/// <summary>A little mug beside a bug that holds a beer. A kept one has a gold rim round it.</summary>
	protected void DrawBeer(CanvasItem c)
	{
		var at = Body + new Vector2(-Def.Footprint * 0.95f, -Def.Footprint * 0.75f + Mathf.Sin(_time * 3f) * 2f);
		var ink = new Color("3a2410");
		if (KeptBeer > 0f)
		{
			c.DrawCircle(at, 17f, new Color(1f, 0.82f, 0.25f, 0.45f));
			c.DrawArc(at, 17f, 0, Mathf.Tau, 24, new Color("c8901c"), 2.5f, true);
		}
		c.DrawArc(at + new Vector2(7, 2), 6f, -Mathf.Pi / 2f, Mathf.Pi / 2f, 10, ink, 4f, true);
		var mug = new Rect2(at + new Vector2(-8, -7), new Vector2(15, 18));
		c.DrawRect(mug, new Color("f2a81e"));
		c.DrawRect(mug, ink, false, 2.5f);
		foreach (var (x, r) in new[] { (-5f, 4.5f), (1f, 5.5f), (6f, 4f) }) c.DrawCircle(at + new Vector2(x, -8f), r, new Color("fff8e8"));
	}

	/// <summary>Drawn on the layer above all bugs: beams, orbit blades, storms and buff arrows.</summary>
	public virtual void DrawOverlay(CanvasItem c)
	{
		DrawRipples(c);
		if (IsGhost) return;
		DrawAnts(c);
		bool hot = Tiers[2] >= 2 && Def.Id == "firefly";
		var lamp = Position - Forward * 30f * K * 0.2f;
		void Ray(Vector2 from, Vector2 to, float w)
		{
			c.DrawLine(from, to, hot ? new Color(1f, 0.42f, 0.16f, 0.45f) : new Color(0.9f, 1f, 0.42f, 0.45f), w * 1.8f, true);
			c.DrawLine(from, to, hot ? new Color("ffd08a") : Colors.White, w * 0.6f, true);
			c.DrawCircle(to, w * 0.9f, new Color(1, 1, 0.8f, 0.5f));
		}
		float width = (7f + _ramp * (14f + 2f * Tiers[0]) + Mathf.Sin(_time * 20f) * 2f) * (_beamTargets.Count > 4 ? 0.6f : 1f);
		foreach (var b in _beamTargets)
			if (!b.Dead) Ray(lamp, b.Pos, width);
		if (_through is { Dead: false } t && _beamTargets.Count > 0 && !_beamTargets[0].Dead) Ray(_beamTargets[0].Pos, t.Pos, width * 0.8f);
		if (Has("aura") && _sellT < 0f)
			c.DrawArc(Position, Range * 0.7f, 0, Mathf.Tau, 64, new Color(1f, 0.45f, 0.1f, 0.3f + 0.15f * Mathf.Sin(_time * 6f)), 10f, true);

		if ((Has("wind") || Has("spin")) && _sellT < 0f)
			for (int i = 0; i < 8; i++)
			{
				float a = _time * (Has("spin") ? 4f : -2f) + i * Mathf.Tau / 8f, r = Range * (0.35f + 0.08f * (i % 4) * 2f);
				c.DrawArc(Position, r, a, a + 0.6f, 12, new Color(1, 1, 1, 0.45f), 5f, true);
			}

		if (Has("blades") && _placeT >= 1f && _sellT < 0f)
			for (int i = 0; i < N("blades"); i++)
			{
				var p = Blade(i);
				var x = Vector2.FromAngle(BladeAngle(i));
				var y = x.Orthogonal();
				var pts = new[] { p + y * 20f, p + x * 10f, p - y * 20f, p - x * 10f };
				c.DrawColoredPolygon(pts, new Color(Has("bladePops") ? "eef4f8" : "ffd45e"));
				c.DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, new Color("3a2410"), 3f, true);
			}
		if (Beer > 0f && _sellT < 0f) DrawBeer(c);
		if ((RateBuff > 1f || RangeBuff > 1f) && Def.Id != "cricket")
		{
			var p = Position + new Vector2(Def.Footprint * 0.9f, -Def.Footprint * 0.9f + Mathf.Sin(_time * 4f) * 4f);
			var pts = new[] { p + new Vector2(0, -16), p + new Vector2(14, 2), p + new Vector2(5, 2), p + new Vector2(5, 14), p + new Vector2(-5, 14), p + new Vector2(-5, 2), p + new Vector2(-14, 2) };
			c.DrawColoredPolygon(pts, RateBuff > 1f ? new Color("7be04a") : new Color("5ac8ff"));
			c.DrawPolyline(pts.Append(pts[0]).ToArray(), new Color("22401a"), 3f, true);
		}
	}
}
