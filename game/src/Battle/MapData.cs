using Godot;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>A no-build shape. Circles and ellipses are turned into polygons on load.</summary>
public sealed class MapZone
{
	public string Kind = "";
	public string Label = "";
	public Vector2[] Poly = System.Array.Empty<Vector2>();
	public Vector2 Center;
	public Vector2 Radius;
}

/// <summary>One track from its entrance to its exit.</summary>
public sealed class Lane
{
	public int Index;
	/// <summary>The round it opens on. A closed lane still cannot be built over.</summary>
	public int Opens = 1;
	public readonly Curve2D Curve = new();
	public float Length;

	/// <summary>The point this far along, held to the ends of the track.</summary>
	public Vector2 At(float dist) => Curve.SampleBaked(Mathf.Clamp(dist, 0f, Length));

	/// <summary>
	/// How far along the track comes closest to <paramref name="point"/>, looking only either side of
	/// <paramref name="near"/>: a track that crosses itself passes the same spot more than once.
	/// </summary>
	public float OffsetNear(Vector2 point, float near, float window = 320f)
	{
		float from = Mathf.Max(0f, near - window), to = Mathf.Min(Length, near + window);
		float best = from, bestSq = float.MaxValue;
		for (float d = from; d <= to; d += 6f)
		{
			float sq = Curve.SampleBaked(d).DistanceSquaredTo(point);
			if (sq < bestSq) (best, bestSq) = (d, sq);
		}
		return best;
	}
}

/// <summary>How a round's bubbles are shared between a map's lanes.</summary>
public enum LaneRule
{
	/// <summary>One lane takes everything.</summary>
	Single,
	/// <summary>The lanes take the bubbles in turns, so each gets an even share of the round.</summary>
	SplitBubble,
	/// <summary>Each round comes down one lane, and the lanes take the rounds in turns.</summary>
	SplitRound,
	/// <summary>Every open lane gets the whole round.</summary>
	Copy,
}

/// <summary>A map: one or more tracks with a width, plus no-build zones. Coordinates are map units (1870x841).</summary>
public sealed class MapData
{
	public const float Width = 1870f, Height = 841f;
	const float Edge = 8f;

	public string Name = "";
	/// <summary>Ground palette: lawn, hedge, pond or compost.</summary>
	public string Theme = "lawn";
	public float TrackWidth;
	public LaneRule Rule = LaneRule.Single;
	/// <summary>On a copy map, the rounds a newly opened lane takes to build up to the full round. 0 sends it all at once.</summary>
	public int RampRounds;
	public readonly List<Lane> Lanes = new();
	public readonly List<MapZone> Zones = new();

	sealed class ZoneFile
	{
		public string Kind { get; set; } = "";
		public string Label { get; set; } = "";
		public float[]? Circle { get; set; }
		public float[]? Ellipse { get; set; }
		public float[][]? Poly { get; set; }
	}

	sealed class LaneFile
	{
		public int Opens { get; set; } = 1;
		public float[][] Track { get; set; } = System.Array.Empty<float[]>();
	}

	sealed class MapFile
	{
		public string Name { get; set; } = "";
		public string Theme { get; set; } = "lawn";
		public float TrackWidth { get; set; }
		/// <summary>A map with one track can give it here instead of in "lanes".</summary>
		public float[][] Track { get; set; } = System.Array.Empty<float[]>();
		/// <summary>"bubble", "round" or "copy": see <see cref="LaneRule"/>.</summary>
		public string Split { get; set; } = "";
		public int RampRounds { get; set; }
		public List<LaneFile> Lanes { get; set; } = new();
		public List<ZoneFile> Zones { get; set; } = new();
	}

	public static MapData Load(string path)
	{
		var f = GameData.Read<MapFile>(path);
		var m = new MapData { Name = f.Name, Theme = f.Theme, TrackWidth = f.TrackWidth, RampRounds = f.RampRounds };

		if (f.Lanes.Count == 0) f.Lanes.Add(new LaneFile { Track = f.Track });
		foreach (var lane in f.Lanes) m.Lanes.Add(Smooth(lane, m.Lanes.Count));
		m.Rule = m.Lanes.Count == 1 ? LaneRule.Single : f.Split switch
		{
			"round" => LaneRule.SplitRound,
			"copy" => LaneRule.Copy,
			_ => LaneRule.SplitBubble,
		};

		foreach (var z in f.Zones)
		{
			var zone = new MapZone { Kind = z.Kind, Label = z.Label };
			if (z.Poly != null)
			{
				zone.Poly = new Vector2[z.Poly.Length];
				var sum = Vector2.Zero;
				for (int i = 0; i < z.Poly.Length; i++) { zone.Poly[i] = new Vector2(z.Poly[i][0], z.Poly[i][1]); sum += zone.Poly[i]; }
				zone.Center = sum / z.Poly.Length;
			}
			else
			{
				var c = z.Circle ?? z.Ellipse!;
				zone.Center = new Vector2(c[0], c[1]);
				zone.Radius = new Vector2(c[2], z.Circle != null ? c[2] : c[3]);
				zone.Poly = Ring(zone.Center, zone.Radius, 36);
			}
			m.Zones.Add(zone);
		}
		return m;
	}

	/// <summary>Smooths the authored points with a Catmull-Rom spline.</summary>
	static Lane Smooth(LaneFile file, int index)
	{
		var lane = new Lane { Index = index, Opens = file.Opens };
		var pts = new List<Vector2>();
		foreach (var p in file.Track) pts.Add(new Vector2(p[0], p[1]));
		lane.Curve.BakeInterval = 6f;
		for (int i = 0; i < pts.Count; i++)
		{
			var tangent = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]) / 6f;
			lane.Curve.AddPoint(pts[i], -tangent, tangent);
		}
		lane.Length = lane.Curve.GetBakedLength();
		return lane;
	}

	/// <summary>The lanes open by this round, first to open first. There is always at least one.</summary>
	public List<Lane> OpenLanes(int round)
	{
		var open = Lanes.FindAll(l => l.Opens <= Mathf.Max(1, round));
		if (open.Count == 0) open.Add(Lanes[0]);
		return open;
	}

	/// <summary>
	/// Whether bubble <paramref name="i"/> of this round also walks a copy map's lane. The first lane gets
	/// them all; a new one gets an even share that grows each round until it gets them all too.
	/// </summary>
	public bool Carries(Lane lane, int round, int i)
	{
		if (lane.Index == 0 || RampRounds <= 1) return true;
		float share = Mathf.Min(1f, (round - lane.Opens + 1f) / RampRounds);
		return Mathf.FloorToInt((i + 1) * share) > Mathf.FloorToInt(i * share);
	}

	/// <summary>The lane a round comes down on a map whose lanes take turns by round.</summary>
	public Lane LaneOfRound(int round) => Lanes[Mathf.PosMod(round - 1, Lanes.Count)];

	/// <summary>The lane rule in the player's words, or "" for a single track.</summary>
	public string Summary => Rule switch
	{
		LaneRule.SplitBubble => $"{Lanes.Count} tracks take the bubbles in turns",
		LaneRule.SplitRound => $"{Lanes.Count} tracks take a round each, in turns",
		LaneRule.Copy => $"{Lanes.Count} tracks, each with every bubble. They open one by one",
		_ => "",
	};

	public static Vector2[] Ring(Vector2 c, Vector2 r, int n)
	{
		var p = new Vector2[n];
		for (int i = 0; i < n; i++)
		{
			float a = Mathf.Tau * i / n;
			p[i] = c + new Vector2(DMath.Cos(a) * r.X, DMath.Sin(a) * r.Y);
		}
		return p;
	}

	/// <summary>Why a footprint of radius r cannot stand at p, or null when it can.</summary>
	public string? Blocked(Vector2 p, float r, float playRight, IEnumerable<Tower> others, bool swims = false)
	{
		if (p.X < r + Edge || p.X > playRight - r || p.Y < r + Edge || p.Y > Height - r - Edge) return "Off the map";
		foreach (var lane in Lanes)
			if (lane.Curve.GetClosestPoint(p).DistanceTo(p) < TrackWidth / 2f + r) return "On the track";
		foreach (var z in Zones)
			if (!(swims && z.Kind == "pond") && Touches(z.Poly, p, r)) return $"Blocked area: {z.Label.ToLowerInvariant()}";
		foreach (var t in others)
			if (t.Position.DistanceTo(p) < t.Def.Footprint + r - 4f) return "Too close to another bug";
		return null;
	}

	/// <summary>Whether this point is on a pond.</summary>
	public bool OnWater(Vector2 p) => Zones.Exists(z => z.Kind == "pond" && Geometry2D.IsPointInPolygon(p, z.Poly));

	static bool Touches(Vector2[] poly, Vector2 p, float r)
	{
		if (Geometry2D.IsPointInPolygon(p, poly)) return true;
		for (int i = 0; i < poly.Length; i++)
			if (Geometry2D.GetClosestPointToSegment(p, poly[i], poly[(i + 1) % poly.Length]).DistanceTo(p) < r) return true;
		return false;
	}
}
