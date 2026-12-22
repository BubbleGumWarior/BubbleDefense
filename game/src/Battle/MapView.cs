using Godot;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>Draws a map with shapes: grass, track and the things that block building.</summary>
public partial class MapView : Node2D
{
	readonly MapData _map;
	readonly List<(Vector2 pos, float h)> _tufts = new();

	/// <summary>Which round the tracks are shown for. A preview shows them all open.</summary>
	int _round = int.MaxValue;
	Font? _font;

	/// <summary>Told when the picture changes, by whoever keeps a baked copy of it.</summary>
	public System.Action? Changed;

	/// <summary>Shows which tracks are open in this round, and which way it comes.</summary>
	public void ShowRound(int round)
	{
		if (round == _round) return;
		_round = round;
		QueueRedraw();
		Changed?.Invoke();
	}

	public MapView(MapData map)
	{
		_map = map;
		var rng = new RandomNumberGenerator { Seed = 7 };
		for (int i = 0; i < 260; i++) _tufts.Add((new Vector2(rng.RandfRange(-60, MapData.Width + 60), rng.RandfRange(-60, MapData.Height + 60)), rng.RandfRange(9, 17)));
	}

	public override void _Draw()
	{
		var (ground, light, tuft) = _map.Theme switch
		{
			"hedge" => (new Color("5f8f48"), new Color(0.6f, 0.78f, 0.42f, 0.18f), new Color("35602a", 0.65f)),
			"pond" => (new Color("6fa274"), new Color(0.66f, 0.86f, 0.68f, 0.2f), new Color("3d7550", 0.65f)),
			"compost" => (new Color("8d7a4c"), new Color(0.78f, 0.68f, 0.4f, 0.2f), new Color("5c4c24", 0.65f)),
			_ => (new Color("7fa546"), new Color(0.68f, 0.82f, 0.4f, 0.2f), new Color("4f7a26", 0.65f)),
		};
		DrawRect(new Rect2(-1000, -600, MapData.Width + 2000, MapData.Height + 1200), ground);
		DrawCircle(new Vector2(MapData.Width * 0.42f, MapData.Height * 0.4f), 560f, light);
		foreach (var (p, h) in _tufts)
		{
			DrawLine(p, p + new Vector2(-4, -h), tuft, 3f, true);
			DrawLine(p, p + new Vector2(0, -h * 1.25f), tuft, 3f, true);
			DrawLine(p, p + new Vector2(4, -h), tuft, 3f, true);
		}
		DrawTrack();
		foreach (var z in _map.Zones) DrawZone(z);
	}

	bool Open(Lane lane) => lane.Opens <= _round;
	/// <summary>Whether this round's bubbles come down the lane.</summary>
	bool Coming(Lane lane) => _map.Rule != LaneRule.SplitRound || _round == int.MaxValue || lane == _map.LaneOfRound(_round);

	void DrawTrack()
	{
		float w = _map.TrackWidth;
		// Closed tracks go underneath, faded, so an open one crossing them reads as the way through.
		foreach (var lane in _map.Lanes)
			if (!Open(lane))
			{
				Stroke(lane.Curve.GetBakedPoints(), w + 8f, new Color("75684a"));
				Stroke(lane.Curve.GetBakedPoints(), w - 8f, new Color("94876a"));
			}
		// Every edge before any sand, so tracks that cross or share a stretch join cleanly.
		var open = _map.Lanes.FindAll(Open);
		foreach (var lane in open) Stroke(lane.Curve.GetBakedPoints(), w + 14f, new Color("8a6a3a"));
		foreach (var lane in open) Stroke(lane.Curve.GetBakedPoints(), w - 4f, new Color("c9a56c"));
		foreach (var lane in open) Stroke(lane.Curve.GetBakedPoints(), w * 0.55f, new Color("d6b67d"));
		// Arrows point the way, which is what tells the passes of a crossing apart.
		float wing = w * 0.13f;
		foreach (var lane in open)
			for (float d = 60f; d < lane.Length - 20f; d += 96f)
			{
				Vector2 at = lane.At(d), way = (lane.At(d + 8f) - lane.At(d - 8f)).Normalized(), side = way.Orthogonal() * wing;
				DrawPolyline(new[] { at - way * wing + side, at + way * wing * 0.4f, at - way * wing - side }, new Color("8a6a3a", 0.6f), 4f, true);
			}
		if (_map.Lanes.Count > 1)
			foreach (var lane in _map.Lanes) DrawEntrance(lane);
	}

	/// <summary>The first point of a lane that is clear of the screen edges and of the buttons in the corners.</summary>
	static Vector2 Entrance(Lane lane)
	{
		for (float d = 0f; d < lane.Length; d += 6f)
		{
			var p = lane.At(d);
			bool underButtons = p.X < 520f && p.Y > 650f || p.X < 680f && p.Y < 130f;
			if (p.X > 56f && p.X < MapData.Width - 320f && p.Y > 100f && p.Y < MapData.Height - 60f && !underButtons) return p;
		}
		return lane.At(0f);
	}

	/// <summary>A numbered marker on each lane: gold when bubbles come this way, a closed sign until it opens.</summary>
	void DrawEntrance(Lane lane)
	{
		_font ??= GD.Load<Font>("res://assets/fonts/Fredoka.ttf");
		var at = Entrance(lane);
		float r = Mathf.Min(24f, _map.TrackWidth * 0.42f);
		bool open = Open(lane), coming = open && Coming(lane);
		DrawCircle(at, r + 4f, new Color("3a2410"));
		DrawCircle(at, r, coming ? new Color("ffc83d") : open ? new Color("e8dcc0") : new Color("8b8170"));
		DrawString(_font, at + new Vector2(-r, 9f), (lane.Index + 1).ToString(), HorizontalAlignment.Center, r * 2f, 26, new Color("3a2410"));
		if (open) return;
		var sign = new Rect2(at + new Vector2(r + 8f, -18f), new Vector2(132f, 36f));
		DrawRect(sign.Grow(3f), new Color("3a2410"));
		DrawRect(sign, new Color("b58a52"));
		DrawString(_font, sign.Position + new Vector2(0, 26f), $"Round {lane.Opens}", HorizontalAlignment.Center, sign.Size.X, 24, new Color("fff6e4"));
	}

	void Stroke(Vector2[] pts, float width, Color color)
	{
		DrawPolyline(pts, color, width, true);
		foreach (var p in new[] { pts[0], pts[^1] }) DrawCircle(p, width / 2f, color);
	}

	void Blob(Vector2 c, float r, Color color) => DrawCircle(c, r, color);

	void DrawZone(MapZone z)
	{
		var c = z.Center;
		switch (z.Kind)
		{
			case "tree":
			{
				float r = z.Radius.X;
				Blob(c + new Vector2(18, 26), r, new Color(0, 0, 0, 0.22f));
				DrawRect(new Rect2(c.X - 22, c.Y + r * 0.35f, 44, r * 0.75f), new Color("6b4423"));
				Blob(c, r, new Color("3f7a2a"));
				Blob(c + new Vector2(-r * 0.4f, r * 0.2f), r * 0.6f, new Color("4f8a2c"));
				Blob(c + new Vector2(r * 0.42f, r * 0.14f), r * 0.62f, new Color("4a8428"));
				Blob(c + new Vector2(-r * 0.08f, -r * 0.34f), r * 0.55f, new Color("5f9a36"));
				Blob(c + new Vector2(-r * 0.28f, -r * 0.44f), r * 0.2f, new Color("7ab84a"));
				break;
			}
			case "ravine":
			{
				DrawColoredPolygon(Resized(z.Poly, c, 1.1f), new Color("7a5630"));
				DrawColoredPolygon(z.Poly, new Color("5b3b1c"));
				DrawColoredPolygon(Resized(z.Poly, c, 0.74f), new Color("2c1b0d"));
				DrawPolyline(new[] { c + new Vector2(-110, 8), c + new Vector2(-60, -8), c + new Vector2(-20, 6), c + new Vector2(30, -12), c + new Vector2(80, 4), c + new Vector2(120, -10) }, new Color("7a5a30"), 5f, true);
				break;
			}
			case "pond":
			{
				DrawColoredPolygon(Resized(z.Poly, c, 1.1f), new Color("8a7a4a"));
				DrawColoredPolygon(z.Poly, new Color("4aa3a8"));
				DrawColoredPolygon(Resized(z.Poly, c, 0.68f), new Color("63bcc0"));
				DrawArc(c + new Vector2(-30, -8), 34, 3.4f, 5.6f, 16, new Color(1, 1, 1, 0.55f), 4f, true);
				Blob(c + new Vector2(58, 18), 24, new Color("5f9a36"));
				Blob(c + new Vector2(64, 12), 6, new Color("f6b6d0"));
				break;
			}
			case "hedge":
			{
				if (z.Radius == Vector2.Zero)
				{
					DrawColoredPolygon(Shifted(z.Poly, new Vector2(12, 18)), new Color(0, 0, 0, 0.22f));
					DrawColoredPolygon(z.Poly, new Color("2f6128"));
					// Leaf clumps along the wall so it reads as a hedge, not a block.
					for (int i = 0; i < z.Poly.Length; i++)
					{
						Vector2 a = z.Poly[i], b = z.Poly[(i + 1) % z.Poly.Length];
						int n = Mathf.Max(1, Mathf.RoundToInt(a.DistanceTo(b) / 46f));
						for (int k = 0; k < n; k++) Blob(a.Lerp(b, (float)k / n).Lerp(c, 0.04f), 24f, new Color(k % 2 == 0 ? "3f7a2e" : "4f8c36"));
					}
				}
				else
				{
					float r = z.Radius.X;
					Blob(c + new Vector2(10, 16), r, new Color(0, 0, 0, 0.22f));
					Blob(c, r, new Color("2f6128"));
					for (int i = 0; i < 7; i++) Blob(c + Vector2.FromAngle(Mathf.Tau * i / 7) * r * 0.56f, r * 0.38f, new Color(i % 2 == 0 ? "3f7a2e" : "4f8c36"));
				}
				break;
			}
			case "flowers":
			{
				float r = z.Radius.X;
				Blob(c, r, new Color("5f8c2e"));
				for (int i = 0; i < 9; i++)
				{
					var at = c + (i == 0 ? Vector2.Zero : Vector2.FromAngle(Mathf.Tau * i / 8) * r * 0.64f);
					Blob(at, r * 0.2f, new Color("ffd23f"));
					Blob(at, r * 0.07f, new Color("e08a1e"));
				}
				break;
			}
			case "compost":
			{
				float r = z.Radius.X;
				Blob(c + new Vector2(12, 18), r, new Color(0, 0, 0, 0.22f));
				Blob(c, r, new Color("5b4020"));
				Blob(c + new Vector2(-r * 0.14f, -r * 0.2f), r * 0.66f, new Color("735230"));
				Blob(c + new Vector2(r * 0.3f, r * 0.24f), r * 0.2f, new Color("9ab23c"));
				Blob(c + new Vector2(-r * 0.3f, -r * 0.3f), r * 0.24f, new Color("d9694a"));
				Blob(c + new Vector2(-r * 0.36f, -r * 0.36f), r * 0.07f, new Color("fff2d8"));
				break;
			}
			default:
			{
				float r = z.Radius.X;
				Blob(c + new Vector2(10, 16), r, new Color(0, 0, 0, 0.2f));
				Blob(c, r, new Color("8c8f92"));
				Blob(c + new Vector2(-r * 0.16f, -r * 0.2f), r * 0.66f, new Color("a7abae"));
				Blob(c + new Vector2(-r * 0.32f, -r * 0.38f), r * 0.2f, new Color("c6cacc"));
				DrawPolyline(new[] { c + new Vector2(r * 0.1f, r * 0.5f), c + new Vector2(r * 0.25f, r * 0.1f), c + new Vector2(r * 0.6f, -r * 0.02f) }, new Color("6a6d70"), 4f, true);
				break;
			}
		}
	}

	static Vector2[] Shifted(Vector2[] poly, Vector2 by)
	{
		var p = new Vector2[poly.Length];
		for (int i = 0; i < poly.Length; i++) p[i] = poly[i] + by;
		return p;
	}

	static Vector2[] Resized(Vector2[] poly, Vector2 c, float k)
	{
		var p = new Vector2[poly.Length];
		for (int i = 0; i < poly.Length; i++) p[i] = c + (poly[i] - c) * k;
		return p;
	}
}
