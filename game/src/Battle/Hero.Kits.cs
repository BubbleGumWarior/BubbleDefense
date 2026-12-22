using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>What each hero does: its attack, its ability and what it draws.</summary>
public partial class Hero
{
	const float PatrolSpeed = 230f, HelperSpeed = 560f, SwarmSpeed = 620f, FlightTime = 0.9f;

	sealed class Helper
	{
		public Vector2 Pos;
		public float Dist = -1f, Way = 1f, Cd, Angle;
	}

	sealed class SwarmBee
	{
		public Lane Lane = null!;
		public float Dist, Delay, Side, Pops, Speed = SwarmSpeed;
		public int Hits;
		/// <summary>Rolo's great ball of clay rather than a bee.</summary>
		public bool Big;
		public Vector2 Pos;
		public readonly HashSet<Bubble> Hit = new();
	}

	readonly List<Helper> _helpers = new();
	readonly List<SwarmBee> _swarm = new();
	float _flight = 1f, _dash;
	Vector2 _from, _to, _dashBy;
	/// <summary>Momentum: how warmed up he is, 0 to 1, and how long since his last swipe.</summary>
	float _momentum, _idle;
	/// <summary>Fresh Landing: seconds of play since she last touched down.</summary>
	float _landed;
	/// <summary>Strafing Run: bubbles this flight has already passed over.</summary>
	readonly HashSet<Bubble> _strafed = new();

	/// <summary>Momentum turns the attack up or down as it warms and cools.</summary>
	float Tempo => Has("momentum") ? Mathf.Lerp(0.75f, 1.6f, _momentum) : 1f;

	/// <summary>Counts time that only passes during a round.</summary>
	public void Age(float dt) => _landed += dt;

	/// <summary>How much of a fresh landing's boost is left, 0 to 1.</summary>
	float Freshness => Has("freshLanding") ? Mathf.Max(0f, 1f - _landed / S("freshLanding")) : 1f;
	/// <summary>What Monarch's perch adds to the attack speed and range of bugs near her.</summary>
	public (float rate, float range) PerchBoost => Has("freshLanding")
		? (S("perchRate") * 3f * Freshness, S("perchRange") * 2f * Freshness)
		: (S("perchRate"), S("perchRange"));

	protected override void Act(float dt, Battle battle)
	{
		if (Def.Id == "queen")
		{
			if (Has("guard")) Guard(dt, battle);
			else Patrol(dt, battle);
			Swarm(dt, battle);
			return;
		}
		if (Def.Id == "brewster") { Tend(dt, battle); return; }
		if (Def.Id == "rolo") Swarm(dt, battle);
		if (Flying) { Fly(dt); return; }

		var inRange = battle.Aim(this, Position, Range).OrderByDescending(b => b.Ahead).ToList();
		var target = Pick(inRange);
		if (target != null)
		{
			float want = DMath.Angle(target.Pos - Position) + Mathf.Pi / 2f;
			Facing = Mathf.LerpAngle(Facing, want, Mathf.Min(1f, dt * 14f));
		}
		else Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;

		if ((_idle += dt) > 1.5f) _momentum = Mathf.MoveToward(_momentum, 0f, dt);
		_cd -= dt * Rate * Tempo;
		if (_cd > 0f || target == null) { _cd = Mathf.Max(_cd, 0f); return; }
		_cd = Mathf.Max(_cd + Def.Cooldown, 0f);
		_momentum = Mathf.Min(1f, _momentum + 0.1f);
		_idle = 0f;

		switch (Def.Id)
		{
			case "honey":
				_squash = 0.8f; _recoil = 7f; _burst = 1f;
				for (int i = 0; i < N("shots"); i++)
				{
					var from = Muzzle(60f) + Forward.Orthogonal() * (i - (N("shots") - 1) / 2f) * 18f;
					if (Has("lance")) Lance(battle, from, target);
					else Loose(battle, from, target, "ffd45e", 1.25f, Pierce);
				}
				break;
			case "stag": Swipe(battle, target); break;
			case "luna":
				_squash = 0.5f; _burst = 1f;
				if (Has("dazzle")) Loose(battle, Muzzle(50f), target, "fff3a0", 1.4f, Pierce, onHit: Dazzle);
				else Loose(battle, Muzzle(50f), target, "c9ffd6", 1.1f, Pierce);
				break;
			case "vex": Poison(battle, target); break;
			case "monarch":
				_squash = 0.5f; _burst = 1f;
				if (Has("gust")) Loose(battle, Muzzle(50f), target, "e8f6ff", 2f, Pierce, onHit: Gust);
				else Loose(battle, Muzzle(50f), target, "ff9a2a", 1.3f, Pierce);
				break;
			case "silk":
				_squash = 0.6f; _burst = 1f;
				foreach (var next in inRange.Take(Math.Max(1, N("shots"))))
					Loose(battle, Muzzle(55f), next, "f4f4ee", 1.1f, Pierce, onHit: b => Web(battle, b));
				break;
			case "rolo": Roll(battle, target); break;
			case "dot":
				_squash = 0.5f; _burst = 1f;
				foreach (var next in inRange.Take(Math.Max(1, N("shots"))))
					Loose(battle, Muzzle(50f), next, "ff6a4a", 1.2f, Pierce, pops: Pops + (next.Dist >= next.Lane.Length * 0.75f ? S("lastStand") : 0f));
				break;
		}
	}

	// ------------------------------------------------------------ silk

	/// <summary>How long a web holds, and how much more a webbed bubble takes: Long Silk trades one for the other.</summary>
	float WebTime => S("webTime") * (Has("longSilk") ? 2f : 1f);
	float Sticky => S("sticky") * (Has("longSilk") ? 0.5f : 1f);

	/// <summary>A silk bolt pops a layer, then slows the bubble and softens it for every bug.</summary>
	void Web(Battle battle, Bubble b)
	{
		battle.Pop(b, Pops, new Color("f4f4ee"));
		if (b.Dead) return;
		b.Slow(1f - S("web"), WebTime);
		b.Mark(Sticky, WebTime);
		b.Mark(WebTime, SeatNo);
	}

	// ------------------------------------------------------------ rolo

	/// <summary>He shoves a ball of clay along the track. It rolls through bubbles and knocks each back.</summary>
	void Roll(Battle battle, Bubble target)
	{
		_squash = 0.9f; _recoil = 6f; _burst = 0.5f;
		var from = Muzzle(40f);
		float speed = 520f * ShotSpeedBuff;
		var aim = battle.PointAhead(target, from.DistanceTo(target.Pos) / speed);
		bool big = Has("boulder");
		float knock = S("knock");
		battle.Fire(new Shot
		{
			Pos = from,
			Dir = (aim - from).Normalized(),
			Speed = speed,
			Pops = big ? Pops + 1f : Pops,
			Pierce = big ? 999 : Pierce,
			NightSight = NightSight,
			Travel = Range + 120f,
			Size = big ? 3.6f : 2.6f,
			Color = new Color("9a6c42"),
			Sprite = GameData.RoloBall,
			OnHit = b =>
			{
				if (b.Dead) return;
				b.Mark(3f, SeatNo);
				b.Haul(knock);
			},
		});
	}

	/// <summary>Bugs that have had their bottle this time round.</summary>
	readonly HashSet<int> _served = new();

	/// <summary>A barman does not fight. He stays in his shop and sends bottles out to the bugs he serves.</summary>
	void Tend(float dt, Battle battle)
	{
		// A shop does not turn.
		Facing = 0f;
		if ((_cd -= dt) > 0f) return;
		var drinkers = battle.Drinkers(this);
		if (drinkers.Count == 0) { _cd = 0.3f; return; }
		// Whoever has waited goes first, so a bug just set down beside him gets one at once.
		var next = drinkers.FirstOrDefault(t => !_served.Contains(t.Id));
		if (next == null) { _served.Clear(); next = drinkers[0]; }
		_served.Add(next.Id);
		Toss(battle, next);
		_cd = Mathf.Max(0.5f, 2.4f / drinkers.Count);
		_arms = 0.35f;
	}

	/// <summary>A bottle sails from his counter to a bug and foams where it lands. Only something to look at.</summary>
	void Toss(Battle battle, Tower to, float delay = 0f)
	{
		var from = OnArt(130f, 135f);
		var end = to.Position;
		float arc = 40f + from.DistanceTo(end) * 0.22f;
		battle.Air.Add(0.7f, (c, p) =>
		{
			if (p < 0.82f)
			{
				float q = p / 0.82f;
				c.DrawSetTransform(from.Lerp(end, q) + new Vector2(0f, -arc * Mathf.Sin(q * Mathf.Pi)), q * Mathf.Tau * 2f, Vector2.One);
				var edge = new Color("2a1204");
				c.DrawRect(new Rect2(-9f, -9f, 18f, 27f), edge);
				c.DrawRect(new Rect2(-6f, -20f, 12f, 13f), edge);
				c.DrawRect(new Rect2(-7f, -7f, 14f, 23f), new Color("b8701c"));
				c.DrawRect(new Rect2(-4f, -18f, 8f, 12f), new Color("b8701c"));
				c.DrawRect(new Rect2(-5f, -23f, 10f, 5f), new Color("ffc93a"));
				c.DrawRect(new Rect2(-7f, 0f, 14f, 9f), new Color("fff1d0"));
				c.DrawRect(new Rect2(-5f, -5f, 3f, 4f), new Color(1f, 1f, 1f, 0.6f));
				c.DrawSetTransform(Vector2.Zero);
				return;
			}
			float burst = (p - 0.82f) / 0.18f;
			for (int i = 0; i < 6; i++)
				c.DrawCircle(end + Vector2.FromAngle(i * Mathf.Tau / 6f) * (8f + 20f * burst), 7f * (1f - burst) + 1f, new Color(1f, 0.96f, 0.85f, 1f - burst));
		}, delay: delay);
	}

	/// <summary>The flourish when he takes his coins.</summary>
	public void Serve() => (_arms, _squash, _burst) = (1f, 0.8f, 2f);

	/// <summary>Which of the bubbles in reach to attack, furthest along first unless the hero is choosier.</summary>
	Bubble? Pick(List<Bubble> inRange)
	{
		// Vex never stings a poisoned bubble again, and waits if all of them are.
		if (Def.Id == "vex") return inRange.FirstOrDefault(b => !b.Poisoned);
		// Dazzle Dust only works once on a bubble, so there is no use in hitting it again.
		return Has("dazzle") ? inRange.FirstOrDefault(b => !b.Dazzled) : inRange.FirstOrDefault();
	}

	/// <summary>Lance Sting: flies straight on through everything, aimed where the bubble will be.</summary>
	void Lance(Battle battle, Vector2 from, Bubble at)
	{
		float speed = 1400f * ShotSpeedBuff;
		var aim = battle.PointAhead(at, from.DistanceTo(at.Pos) / speed);
		battle.Fire(new Shot
		{
			Pos = from,
			Dir = (aim - from).Normalized(),
			Speed = speed,
			Pops = Pops + 1f,
			Pierce = 999,
			NightSight = NightSight,
			Travel = Range + 320f,
			Size = 2.3f,
			Color = new Color("ffb02a"),
		});
	}

	/// <summary>Dazzle Dust: a bubble is stopped once, longer as her dust gets stronger with levels.</summary>
	void Dazzle(Bubble b)
	{
		if (b.Dead || b.Dazzled) return;
		b.Dazzled = true;
		b.Mark(3f, SeatNo);
		b.Freeze(0.4f + 0.3f * Pops, once: true);
	}

	/// <summary>Wing Gust: blows a bubble back, further as her scales get stronger with levels.</summary>
	void Gust(Bubble b)
	{
		if (b.Dead) return;
		b.Mark(3f, SeatNo);
		b.Haul(S("gust") + 10f * (Pops - 2f));
	}

	/// <summary>A homing shot. One with <paramref name="onHit"/> does that instead of popping.</summary>
	void Loose(Battle battle, Vector2 from, Bubble at, string color, float size, int pierce, float pops = 0f, float travel = 0f, Action<Bubble>? onHit = null)
		=> battle.Fire(new Shot
		{
			Pos = from,
			Dir = (at.Pos - from).Normalized(),
			Speed = 1200f * ShotSpeedBuff,
			Pops = onHit != null ? 0f : pops > 0f ? pops : Pops,
			OnHit = onHit,
			Pierce = pierce,
			Homing = true,
			Retarget = true,
			NightSight = NightSight,
			Target = at,
			Travel = travel > 0f ? travel : Range + 220f,
			Size = size,
			Color = new Color(color),
		});

	/// <summary>What the card says about the basic attack as it is now, Cricket buffs included.</summary>
	public string StatsText
	{
		get
		{
			if (Def.Id == "brewster")
				return $"Coins after each round: {Takings}  ·  Beer: +{N("beer")} on every hit  ·  Beer reaches: {S("beerReach"):0}";
			string speed = $"Attack speed: {Rate * Tempo / Def.Cooldown:0.0#} a second";
			// Vex's sting and a Queen's helper only ever hit the one bubble.
			string pierce = Def.Id is "vex" or "queen" ? "1" : Has("lance") || Has("boulder") ? "all" : $"{Pierce}";
			float layers = Has("lance") || Has("boulder") ? Pops + 1f : Pops;
			string power = layers == 1f ? "1 layer" : $"{layers:0.##} layers";
			if (Def.Id == "queen") speed += $" for each of {N("helpers")} helpers";
			if (Def.Id == "vex") power = $"poison, {PoisonRate:0.##} a second until it is gone{(Has("twin") ? ", two bubbles a sting" : "")}";
			else if (N("shots") > 1) power += $" × {N("shots")} stings";
			if (Has("dazzle")) power = "none, it stuns";
			if (Has("gust")) power = "none, it pushes back";
			string extra = Def.Id switch
			{
				"silk" => $"  ·  Webs slow {S("web") * 100f:0}% for {WebTime:0.#} s, hits on them +{Sticky * 100f:0}%",
				"rolo" => $"  ·  Knocks back {S("knock"):0}",
				"dot" => $"  ·  Last quarter: +{S("lastStand"):0.#} layers  ·  Leaks cost {Charm} fewer",
				_ => "",
			};
			return $"{speed}  ·  Pierce: {pierce}  ·  Popping power: {power}{extra}";
		}
	}

	// ------------------------------------------------------------ captain stag

	void Swipe(Battle battle, Bubble target)
	{
		_squash = 1f; _recoil = -12f;
		var centre = Position;
		float radius = Range, ahead = DMath.Angle(target.Pos - Position);
		// Half the angle he reaches: Full Circle takes it all the way round.
		float arc = Has("circle") ? Mathf.Pi : 1.3f;
		foreach (var b in battle.InRange(centre, radius)
			.Where(b => Mathf.Abs(Mathf.AngleDifference(ahead, DMath.Angle(b.Pos - centre))) <= arc)
			.OrderByDescending(b => b.Ahead).Take(Pierce).ToList())
			battle.Pop(b, Pops, new Color("ffb060"));
		battle.Air.Add(0.25f, (c, p) =>
		{
			float open = arc * (1f - p);
			c.DrawArc(centre, radius * (0.55f + 0.3f * p), ahead - arc, ahead - open, 20, new Color(1f, 0.6f, 0.3f, 1f - p), 14f, true);
			c.DrawArc(centre, radius * (0.55f + 0.3f * p), ahead + open, ahead + arc, 20, new Color(1f, 0.6f, 0.3f, 1f - p), 14f, true);
		});
	}

	// ------------------------------------------------------------ vex

	void Poison(Battle battle, Bubble target)
	{
		_squash = 0.7f; _burst = 1f;
		Sting(battle, target);
		// Twin Sting: the next clean bubbles along get one too.
		foreach (var other in battle.Aim(this, Position, Range).Where(b => !b.Poisoned).OrderByDescending(b => b.Ahead).Take((int)N("twin") - 1).ToList())
			Sting(battle, other);
	}

	void Sting(Battle battle, Bubble target)
	{
		battle.Envenom(target, this);
		// The stinger is the tip of the tail, over the head.
		var from = Muzzle(70f);
		var to = target.Pos;
		battle.Air.Add(0.22f, (c, p) =>
		{
			c.DrawLine(from, to, new Color(0.72f, 0.95f, 0.15f, 1f - p), 6f * (1f - p) + 2f, true);
			c.DrawCircle(to, 8f + 10f * p, new Color(0.83f, 1f, 0.23f, 0.8f * (1f - p)));
		});
	}

	// ------------------------------------------------------------ queen bee

	void Patrol(float dt, Battle battle)
	{
		float length = battle.PatrolLength, reach = S("reach");
		while (_helpers.Count < N("helpers"))
			_helpers.Add(new Helper { Pos = Position, Way = _helpers.Count % 2 == 0 ? 1f : -1f });
		for (int i = 0; i < _helpers.Count; i++)
		{
			var h = _helpers[i];
			// Each helper keeps to its own stretch, so together they always cover the whole track.
			float from = length * i / _helpers.Count, to = length * (i + 1) / _helpers.Count;
			if (h.Dist < 0f) h.Dist = (from + to) / 2f;
			h.Cd = Mathf.Max(0f, h.Cd - dt * Rate);
			var near = battle.Aim(this, h.Pos, reach).OrderByDescending(b => b.Ahead).FirstOrDefault();
			if (near != null)
			{
				// Stay with what it found, up to the end of its stretch.
				h.Dist = Mathf.Clamp(battle.PatrolOffset(near), from, to);
				if (h.Cd <= 0f)
				{
					h.Cd = Def.Cooldown;
					battle.Pop(near, Pops, new Color("ffd45e"));
				}
			}
			else
			{
				h.Dist += h.Way * PatrolSpeed * dt;
				if (h.Dist >= to) h.Way = -1f;
				else if (h.Dist <= from) h.Way = 1f;
			}
			var goal = near?.Pos ?? battle.PointOnPatrol(h.Dist);
			var next = h.Pos.MoveToward(goal, HelperSpeed * dt);
			if (next.DistanceSquaredTo(h.Pos) > 0.1f) h.Angle = (next - h.Pos).Angle() + Mathf.Pi / 2f;
			h.Pos = next;
		}
	}

	/// <summary>Royal Guard: the helpers stay by her and all set on the same bubble.</summary>
	void Guard(float dt, Battle battle)
	{
		while (_helpers.Count < N("helpers")) _helpers.Add(new Helper { Pos = Position });
		var near = battle.Aim(this, Position, S("guard")).OrderByDescending(b => b.Ahead).ToList();
		for (int i = 0; i < _helpers.Count; i++)
		{
			var h = _helpers[i];
			float round = i * Mathf.Tau / _helpers.Count;
			h.Cd = Mathf.Max(0f, h.Cd - dt * Rate);
			var target = near.FirstOrDefault(b => !b.Dead);
			var goal = target != null ? target.Pos + DMath.FromAngle(round) * 24f : Position + DMath.FromAngle(_time * 1.5f + round) * 90f;
			var next = h.Pos.MoveToward(goal, HelperSpeed * dt);
			if (next.DistanceSquaredTo(h.Pos) > 0.1f) h.Angle = (next - h.Pos).Angle() + Mathf.Pi / 2f;
			h.Pos = next;
			if (target == null || h.Cd > 0f || h.Pos.DistanceTo(target.Pos) > 60f) continue;
			h.Cd = Def.Cooldown;
			battle.Pop(target, Pops, new Color("ffd45e"));
		}
	}

	void Swarm(float dt, Battle battle)
	{
		for (int i = _swarm.Count - 1; i >= 0; i--)
		{
			var bee = _swarm[i];
			if ((bee.Delay -= dt) > 0f) continue;
			bee.Dist -= bee.Speed * dt;
			var along = bee.Lane.At(bee.Dist);
			var way = bee.Lane.At(bee.Dist - 12f) - along;
			bee.Pos = along + way.Normalized().Orthogonal() * bee.Side;
			foreach (var b in battle.InRange(bee.Pos, bee.Big ? 46f : 30f).ToList())
			{
				if (bee.Hits <= 0) break;
				if (!bee.Hit.Add(b)) continue;
				bee.Hits--;
				battle.Pop(b, bee.Pops, bee.Big ? new Color("b8885a") : new Color("ffd45e"));
			}
			if (bee.Dist <= 0f || bee.Hits <= 0) _swarm.RemoveAt(i);
		}
	}

	// ------------------------------------------------------------ abilities

	// What grows with the level in each ability, shared with the guide.
	int BarrageStings => 16 + 2 * (Level - 1);
	float HoneyPotSeconds => 6f + 0.25f * (Level - 1);
	float ChargeKnock => 200f + 6f * Level;
	float DecreeSeconds => 6f + 0.2f * (Level - 1);
	int SwarmBees => 14 + Level;
	int SwarmHits => 4 + Level / 4;
	float SwarmPops => 1f + Mathf.Floor(Level / 8f);
	float StrafeLayers => S("strafe") + Level / 4;
	float OrdersSeconds => 8f + 0.25f * (Level - 1);
	float WebSeconds => 7f + 0.25f * (Level - 1);
	float WebRadius => 150f + 3f * Level;
	int CocoonCount => 6 + Level / 4;
	int RollHits => 8 + Level / 2;
	float RollPops => 2f + Mathf.Floor(Level / 5f);
	float WardSeconds => 5f + 0.2f * (Level - 1);
	int MendLives => 3 + Level / 3;

	/// <summary>The ability's numbers at the level the hero is now, for the guide.</summary>
	public string AbilityNumbers => Def.Id switch
	{
		"honey" => Has("honeyPot") ? $"A pool of radius {S("honeyPot"):0}, for {HoneyPotSeconds:0.#} s, slowing 50%" : $"{BarrageStings} stings of {Pops + 1f:0.#} layers",
		"stag" => Has("jawLock") ? "Strips one bubble completely; a boss loses 3% of its layers, at least 5" : $"Knocks bubbles {ChargeKnock:0} back and strips {Pops:0.#} layers from each",
		"luna" => Has("fullMoon") ? $"The whole yard for {S("zoneTime"):0.#} s" : $"A pool of radius {S("zone"):0}, for {S("zoneTime"):0.#} s, slowing 45%",
		"queen" => Has("decree") ? $"{S("decree") * 100f:0}% faster attacks for {DecreeSeconds:0.#} s" : $"{SwarmBees} bees, each hitting {SwarmHits} bubbles for {SwarmPops:0} {(SwarmPops == 1f ? "layer" : "layers")}",
		"brewster" => Has("lastOrders") ? $"Every bug holds a beer for {OrdersSeconds:0.#} s" : "Moves one bug, upgrades and all, to any free spot",
		"silk" => Has("cocoon") ? $"Wraps the {CocoonCount} bubbles furthest along for 2.5 s" : $"A web of radius {WebRadius:0}, for {WebSeconds:0.#} s, slowing 60%",
		"rolo" => Has("rockfall") ? $"Rocks crush a patch of radius 140 for {RollPops + 2f:0.#} layers each" : $"A ball on every track, crushing {RollHits} bubbles for {RollPops:0.#} layers each",
		"dot" => Has("mend") ? $"Gives back {MendLives} lives" : $"No life is lost to leaks for {WardSeconds:0.#} s",
		"monarch" => Has("strafe") ? $"Strips {StrafeLayers:0.#} layers from what she flies over" : "Any free spot in the garden",
		_ => "",
	};

	/// <summary>Uses the ability. Returns why it could not be used, or null once it has been.</summary>
	public string? Cast(Battle battle, Vector2 spot, int bug = -1)
	{
		string? why = Def.Id switch
		{
			"honey" => Has("honeyPot") ? HoneyPot(battle, spot) : Barrage(battle),
			"stag" => Has("jawLock") ? JawLock(battle) : Charge(battle),
			"luna" => Has("fullMoon") ? FullMoon(battle) : Moonlight(battle, spot),
			"queen" => Has("decree") ? Decree(battle) : RoyalSwarm(battle),
			"monarch" => Migrate(battle, spot),
			"silk" => Has("cocoon") ? Cocoon(battle) : SpinWeb(battle, spot),
			"rolo" => Has("rockfall") ? Rockfall(battle, spot) : BigRoll(battle),
			"dot" => Has("mend") ? Heal(battle) : Shield(battle),
			"brewster" => Has("lastOrders") ? CallOrders(battle) : NewSeat(battle, spot, bug),
			_ => "No ability",
		};
		if (why == null) CooldownLeft = FullCooldown;
		return why;
	}

	string? Barrage(Battle battle)
	{
		var targets = battle.Aim(this, Position, WholeMap).OrderByDescending(b => b.LayersInside).ThenByDescending(b => b.Ahead).Take(24).ToList();
		if (targets.Count == 0) return "No bubbles in sight";
		_squash = 1f; _burst = 3f;
		int count = BarrageStings;
		float pops = Pops + 1f;
		for (int i = 0; i < count; i++)
		{
			var at = targets[i % targets.Count];
			float turn = i * 2.4f;
			battle.Air.Add(0.01f, (_, _) => { }, () => Loose(battle, Position + DMath.FromAngle(turn) * 40f, at, "ffb02a", 1.4f, 1, pops, 2600f), 0.02f * i);
		}
		battle.Air.Ring(Position, 220f, new Color("ffd45e"), 0.6f, 16f);
		return null;
	}

	string? HoneyPot(Battle battle, Vector2 spot)
	{
		_burst = 3f;
		battle.AddPuddle(new Puddle { Pos = spot, Radius = S("honeyPot"), Left = HoneyPotSeconds, Kind = PuddleKind.Honey, Slow = 0.5f, Owner = this });
		return null;
	}

	string? JawLock(Battle battle)
	{
		var target = battle.InRange(Position, Range * 1.4f).OrderByDescending(b => b.LayersInside).ThenByDescending(b => b.Ahead).FirstOrDefault();
		if (target == null) return "No bubbles close enough to bite";
		_dashBy = target.Pos - Position;
		_dash = 1f;
		battle.Air.Ring(target.Pos, 90f, new Color("ff5a2a"), 0.5f, 18f);
		battle.Destroy(target);
		return null;
	}

	string? FullMoon(Battle battle)
	{
		if (!battle.AnyBubbles) return "No bubbles to light";
		_burst = 3f;
		battle.FullMoon(S("zoneTime"));
		return null;
	}

	string? Decree(Battle battle)
	{
		if (!battle.AnyBubbles) return "No bubbles to hurry for";
		_squash = 1f; _burst = 3f;
		battle.Decree(S("decree"), DecreeSeconds);
		battle.Air.Ring(Position, 260f, new Color("ffd45e"), 0.7f, 20f);
		return null;
	}

	string? Charge(Battle battle)
	{
		float radius = Range * 1.4f;
		var caught = battle.InRange(Position, radius).ToList();
		if (caught.Count == 0) return "No bubbles close enough to charge";
		_dashBy = caught.MinBy(b => b.Pos.DistanceSquaredTo(Position))!.Pos - Position;
		_dash = 1f;
		float knock = ChargeKnock;
		foreach (var b in caught)
		{
			b.Mark(3f, SeatNo);
			b.Haul(knock);
			battle.Pop(b, Pops, new Color("ffb060"));
		}
		battle.Air.Ring(Position, radius, new Color("ff8a3a"), 0.5f, 22f);
		battle.Ground.Dust(Position, Def.Footprint * 1.4f);
		return null;
	}

	string? Moonlight(Battle battle, Vector2 spot)
	{
		_burst = 3f;
		battle.AddPuddle(new Puddle { Pos = spot, Radius = S("zone"), Left = S("zoneTime"), Kind = PuddleKind.Moon, Slow = 0.45f, Owner = this });
		return null;
	}

	string? RoyalSwarm(Battle battle)
	{
		if (!battle.AnyBubbles) return "No bubbles to chase";
		_squash = 1f;
		var lanes = battle.LiveLanes();
		for (int i = 0; i < SwarmBees; i++)
		{
			var lane = lanes[i % lanes.Count];
			_swarm.Add(new SwarmBee { Lane = lane, Dist = lane.Length, Delay = 0.07f * i, Side = (i % 5 - 2) * 14f, Hits = SwarmHits, Pops = SwarmPops, Pos = lane.At(lane.Length) });
		}
		battle.Air.Ring(Position, 200f, new Color("ffd45e"), 0.6f, 14f);
		return null;
	}

	/// <summary>Walks one of his own bugs to a new seat.</summary>
	string? NewSeat(Battle battle, Vector2 spot, int id)
	{
		if (battle.BugById(id) is not { Selling: false } bug || bug is Hero || bug.SeatNo != SeatNo) return "Pick one of your bugs to move";
		var why = battle.SpotProblem(spot, bug.Def.Footprint, bug, bug.Def.Swims);
		if (why != null) return why;
		_arms = 1f; _squash = 0.8f;
		battle.Ground.Dust(bug.Position, bug.Def.Footprint);
		bug.MoveTo(spot);
		return null;
	}

	string? CallOrders(Battle battle)
	{
		if (!battle.AnyBubbles) return "No round to drink to";
		_arms = 1f; _squash = 1f; _burst = 3f;
		battle.LastOrders(OrdersSeconds, S("beer"));
		var all = battle.Drinkers(this, everywhere: true);
		for (int i = 0; i < all.Count; i++) Toss(battle, all[i], i * 0.05f);
		battle.Air.Ring(Position, 260f, new Color("f2a81e"), 0.7f, 20f);
		return null;
	}

	string? SpinWeb(Battle battle, Vector2 spot)
	{
		_burst = 3f;
		battle.AddPuddle(new Puddle { Pos = spot, Radius = WebRadius, Left = WebSeconds, Kind = PuddleKind.Web, Slow = 0.6f, Wet = Sticky + 0.1f, Owner = this });
		return null;
	}

	string? Cocoon(Battle battle)
	{
		var caught = battle.Aim(this, Position, WholeMap).OrderByDescending(b => b.Ahead).Take(CocoonCount).ToList();
		if (caught.Count == 0) return "No bubbles in sight";
		_burst = 3f;
		foreach (var b in caught)
		{
			b.Freeze(2.5f, once: true);
			b.Soak(Sticky + 0.1f, 4f);
			b.Mark(4f, SeatNo);
			battle.Air.Ring(b.Pos, 50f, new Color("f4f4ee"), 0.5f, 7f);
		}
		return null;
	}

	string? BigRoll(Battle battle)
	{
		if (!battle.AnyBubbles) return "No bubbles to roll over";
		_squash = 1f; _burst = 2f;
		foreach (var lane in battle.LiveLanes())
			_swarm.Add(new SwarmBee { Lane = lane, Dist = lane.Length, Hits = RollHits, Pops = RollPops, Speed = 420f, Big = true, Pos = lane.At(lane.Length) });
		battle.Air.Ring(Position, 200f, new Color("b8885a"), 0.6f, 14f);
		return null;
	}

	string? Rockfall(Battle battle, Vector2 spot)
	{
		_squash = 1f; _burst = 2f;
		battle.Explode(spot, 140f, RollPops + 2f, 16);
		battle.Push(spot, 140f, 140f);
		battle.Ground.Dust(spot, 140f);
		return null;
	}

	string? Shield(Battle battle)
	{
		_burst = 3f;
		battle.Ward(WardSeconds);
		battle.Air.Ring(Position, 240f, new Color("ffd45e"), 0.7f, 18f);
		return null;
	}

	string? Heal(Battle battle)
	{
		_burst = 3f;
		battle.Mend(MendLives);
		battle.Air.Ring(Position, 240f, new Color("ff8a7a"), 0.7f, 18f);
		return null;
	}

	string? Migrate(Battle battle, Vector2 spot)
	{
		var why = battle.SpotProblem(spot, Def.Footprint, this);
		if (why != null) return why;
		(_from, _to, _flight) = (Position, spot, 0f);
		_strafed.Clear();
		battle.Ground.Dust(Position, Def.Footprint);
		return null;
	}

	void Fly(float dt)
	{
		_flight = Mathf.Min(1f, _flight + dt / FlightTime);
		Position = _from.Lerp(_to, Mathf.SmoothStep(0f, 1f, _flight));
		Facing = DMath.Angle(_to - _from) + Mathf.Pi / 2f;
		// Strafing Run: everything she passes over loses layers, once a flight.
		if (Has("strafe") && _battle != null)
			foreach (var b in _battle.InRange(Position, 80f).ToList())
				if (_strafed.Add(b)) _battle.Pop(b, StrafeLayers, new Color("ff9a2a"));
		if (_flight < 1f) return;
		_landed = 0f;
		_battle?.Air.Ring(Position, Aura, new Color("ffb03a"), 0.6f, 10f);
	}

	// ------------------------------------------------------------ drawing

	public override void Animate(float dt)
	{
		base.Animate(dt);
		_dash = Mathf.Max(0f, _dash - dt * 2.6f);
		// A charge is a dash out to the bubbles and back; a flight lifts off the ground.
		_turn.Position = _dashBy * Mathf.Sin(_dash * Mathf.Pi);
		if (Flying) _turn.Scale *= 1f + 0.35f * Mathf.Sin(_flight * Mathf.Pi);
	}

	/// <summary>The barman's cigar: the ember breathes, and smoke curls up from it.</summary>
	void DrawSmoke(CanvasItem c)
	{
		// The ember's place in his drawing (tools/towers/heroes.js).
		var tip = OnArt(64f, 126f);
		float glow = 0.5f + 0.5f * Mathf.Sin(_time * 3.2f);
		c.DrawCircle(tip, 4f + 3f * glow, new Color(1f, 0.5f, 0.12f, 0.2f + 0.3f * glow));
		for (int i = 0; i < 6; i++)
		{
			float p = (_time * 0.36f + i / 6f) % 1f;
			var at = tip + new Vector2(-12f * p + Mathf.Sin(p * 7f + i * 1.7f) * 8f * p, -66f * p);
			c.DrawCircle(at, 4f + 10f * p, new Color(0.93f, 0.92f, 0.9f, 0.68f * (1f - p) * Mathf.Min(1f, p * 6f)));
		}
	}

	public override void DrawOverlay(CanvasItem c)
	{
		if (IsGhost || _sellT >= 0f) return;
		if (Beer > 0f) DrawBeer(c);
		if (Def.Id == "brewster") DrawSmoke(c);
		if (Aura > 0f && !Flying)
		{
			var glow = new Color(Def.Id == "luna" ? "a8ffc8" : Def.Id == "brewster" ? "f2a81e" : "ffb03a");
			float wave = 0.5f + 0.5f * Mathf.Sin(_time * 2f);
			// A landing that is wearing off fades with its boost.
			float strength = Freshness;
			c.DrawCircle(Position, Aura, new Color(glow, (0.05f + 0.03f * wave) * strength));
			c.DrawArc(Position, Aura, 0, Mathf.Tau, 72, new Color(glow, (0.3f + 0.2f * wave) * strength), 4f, true);
		}
		var icon = GameData.Icon("bee");
		void Bee(Vector2 at, float angle, float size)
		{
			c.DrawSetTransform(at, angle, Vector2.One);
			c.DrawTextureRect(icon, new Rect2(-size / 2f, -size / 2f, size, size), false);
			c.DrawSetTransform(Vector2.Zero);
		}
		foreach (var h in _helpers) Bee(h.Pos, h.Angle, 62f);
		if (Def.Id == "dot" && _battle?.WardLeft > 0f)
		{
			float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 6f);
			c.DrawArc(Position, Def.Footprint * 1.5f, 0, Mathf.Tau, 48, new Color(1f, 0.83f, 0.25f, 0.5f + 0.3f * pulse), 5f, true);
		}
		foreach (var bee in _swarm)
		{
			if (bee.Delay > 0f) continue;
			if (!bee.Big) { Bee(bee.Pos, (bee.Lane.At(bee.Dist - 12f) - bee.Lane.At(bee.Dist)).Angle() + Mathf.Pi / 2f, 56f); continue; }
			// A great ball of clay, turning as it rolls
			c.DrawSetTransform(bee.Pos, bee.Dist * 0.03f, Vector2.One);
			c.DrawTextureRect(GameData.RoloBall, new Rect2(-48f, -48f, 96f, 96f), false);
			c.DrawSetTransform(Vector2.Zero);
		}
	}
}
