using Godot;

namespace BubbleDefense;

/// <summary>
/// How the bosses look. Each is a big picture of its own, drawn in code like the bugs, and each
/// wears a warm glow: a boss is always lit, so it can be seen and aimed at in the dark.
/// </summary>
public sealed partial class Bubble
{
	void DrawBoss(CanvasItem c, Vector2 at, float a)
	{
		float r = BossRadius * (1f + Flash * 0.06f);
		c.DrawCircle(at, r * 1.45f + Mathf.Sin(_age * 3f) * 2f, new Color(1f, 0.85f, 0.4f, 0.2f * a));
		switch (Boss!.Look)
		{
			case "leviathan": DrawLeviathan(c, at, r, a); break;
			case "umbra": DrawUmbra(c, at, r, a); break;
			case "mother": DrawMother(c, at, r, a); break;
			default: DrawStorm(c, at, r, a); break;
		}
	}

	static void Eyes(CanvasItem c, Vector2 at, float r, float a, float y, bool angry)
	{
		var ink = new Color(Ink, a);
		foreach (float side in new[] { -1f, 1f })
		{
			var eye = at + new Vector2(side * 0.3f * r, y * r);
			c.DrawCircle(eye, r * 0.17f, ink);
			c.DrawCircle(eye, r * 0.13f, new Color(1f, 1f, 1f, a));
			c.DrawCircle(eye + new Vector2(side * -0.02f * r, 0.02f * r), r * 0.07f, ink);
			if (angry) c.DrawLine(eye + new Vector2(-side * 0.2f * r, -0.2f * r), eye + new Vector2(side * 0.16f * r, -0.1f * r), ink, Mathf.Max(2f, r * 0.07f), true);
		}
	}

	void DrawStorm(CanvasItem c, Vector2 at, float r, float a)
	{
		var ink = new Color(Ink, a);
		var dark = new Color(0.26f, 0.29f, 0.4f, a);
		var mid = new Color(0.4f, 0.44f, 0.58f, a);
		Vector2[] puffs =
		{
			new(-0.62f, 0.2f), new(-0.34f, -0.3f), new(0.12f, -0.52f), new(0.58f, -0.12f), new(0.42f, 0.34f), new(-0.12f, 0.4f), new(0f, 0f),
		};
		foreach (var p in puffs) c.DrawCircle(at + p * r, r * 0.6f, ink);
		foreach (var p in puffs) c.DrawCircle(at + p * r, r * 0.5f, dark);
		for (int i = 0; i < 4; i++) c.DrawCircle(at + puffs[i + 1] * r + new Vector2(-0.06f, -0.08f) * r, r * 0.3f, mid);
		Eyes(c, at, r, a, -0.02f, angry: true);
		// A bolt that flickers.
		float flick = Mathf.Sin(_age * 7f) > -0.35f ? 1f : 0.25f;
		var bolt = new[]
		{
			at + new Vector2(0.06f, 0.4f) * r, at + new Vector2(-0.2f, 0.86f) * r, at + new Vector2(-0.02f, 0.82f) * r,
			at + new Vector2(-0.14f, 1.3f) * r, at + new Vector2(0.28f, 0.7f) * r, at + new Vector2(0.08f, 0.72f) * r,
		};
		c.DrawColoredPolygon(bolt, new Color(1f, 0.9f, 0.3f, a * flick));
		c.DrawPolyline(new[] { bolt[0], bolt[1], bolt[2], bolt[3], bolt[4], bolt[5], bolt[0] }, new Color(ink, flick * a), 2f, true);
	}

	void DrawLeviathan(CanvasItem c, Vector2 at, float r, float a)
	{
		var ink = new Color(Ink, a);
		var teal = new Color(0.16f, 0.5f, 0.6f, a);
		var fin = new Color(0.1f, 0.34f, 0.46f, a);
		// Fins along the back.
		for (int i = -1; i <= 1; i++)
		{
			var root = at + new Vector2(i * 0.36f * r, -0.88f * r);
			var tip = at + new Vector2(i * 0.5f * r, -1.38f * r);
			var tri = new[] { root + new Vector2(-0.2f * r, 0.1f * r), tip, root + new Vector2(0.2f * r, 0.1f * r) };
			c.DrawColoredPolygon(tri, fin);
			c.DrawPolyline(new[] { tri[0], tri[1], tri[2] }, ink, 3f, true);
		}
		c.DrawCircle(at, r * 1.05f, ink);
		c.DrawCircle(at, r, teal);
		c.DrawCircle(at + new Vector2(0f, 0.3f * r), r * 0.62f, new Color(0.55f, 0.82f, 0.82f, a));
		Eyes(c, at, r, a, -0.28f, angry: true);
		// A wide frown.
		c.DrawArc(at + new Vector2(0f, 0.72f * r), r * 0.38f, Mathf.Pi * 1.15f, Mathf.Pi * 1.85f, 12, ink, 3.5f, true);
		// The shell: steel plates ring the body while it holds.
		if (ArmorMul > 1.5f)
			for (int i = 0; i < 8; i++)
			{
				float from = i * Mathf.Tau / 8f + 0.08f, to = (i + 1) * Mathf.Tau / 8f - 0.08f;
				c.DrawArc(at, r * 0.94f, from, to, 8, ink, r * 0.3f, true);
				c.DrawArc(at, r * 0.94f, from, to, 8, new Color(0.62f, 0.68f, 0.76f, a), r * 0.22f, true);
				var mid = at + Vector2.FromAngle((from + to) / 2f) * r * 0.94f;
				c.DrawCircle(mid, r * 0.06f, new Color(0.33f, 0.38f, 0.48f, a));
			}
	}

	void DrawUmbra(CanvasItem c, Vector2 at, float r, float a)
	{
		// The corona: rays turning slowly round a black sun.
		for (int i = 0; i < 16; i++)
		{
			float ang = _age * 0.4f + i * Mathf.Tau / 16f;
			float len = (i % 2 == 0 ? 0.55f : 0.35f) * r;
			c.DrawLine(at + Vector2.FromAngle(ang) * r * 1.12f, at + Vector2.FromAngle(ang) * (r * 1.12f + len), new Color(1f, 0.82f, 0.25f, 0.85f * a), Mathf.Max(3f, r * 0.08f), true);
		}
		c.DrawArc(at, r * 1.1f, 0, Mathf.Tau, 32, new Color(1f, 0.82f, 0.25f, a), Mathf.Max(3f, r * 0.07f), true);
		DrawWarden(c, at, r, new Color(0.16f, 0.1f, 0.3f, a), a);
	}

	void DrawMother(CanvasItem c, Vector2 at, float r, float a)
	{
		var ink = new Color(Ink, a);
		c.DrawCircle(at, r * 1.04f, ink);
		c.DrawCircle(at, r, new Color(0.93f, 0.96f, 1f, a));
		// Bubbles of every colour drift about inside her.
		for (int i = 0; i < 7; i++)
		{
			float ang = _age * (0.25f + 0.07f * i) * (i % 2 == 0 ? 1f : -1f) + i * 0.9f;
			float dist = (0.18f + 0.07f * (i % 4)) * r * 2f;
			var p = at + Vector2.FromAngle(ang) * Mathf.Min(dist, r * 0.62f);
			float br = r * (0.13f + 0.03f * (i % 3));
			c.DrawCircle(p, br, ink);
			c.DrawCircle(p, br * 0.82f, new Color(LayerColors[i % LayerColors.Length], a));
		}
		// An iridescent rim.
		c.DrawArc(at, r * 0.94f, 0.2f, 1.9f, 12, new Color(0.45f, 0.85f, 0.95f, a), 5f, true);
		c.DrawArc(at, r * 0.94f, 2.2f, 3.9f, 12, new Color(0.95f, 0.6f, 0.85f, a), 5f, true);
		c.DrawArc(at, r * 0.94f, 4.2f, 5.9f, 12, new Color(1f, 0.85f, 0.4f, a), 5f, true);
		// A crown of foam.
		for (int i = -2; i <= 2; i++)
		{
			var p = at + new Vector2(i * 0.3f * r, -0.98f * r + Mathf.Abs(i) * 0.12f * r);
			c.DrawCircle(p, r * 0.2f, ink);
			c.DrawCircle(p, r * 0.16f, new Color(1f, 1f, 1f, a));
		}
		// A calm face: closed eyes and a small smile. She is not angry, only enormous.
		foreach (float side in new[] { -1f, 1f })
			c.DrawArc(at + new Vector2(side * 0.27f * r, -0.06f * r), r * 0.12f, Mathf.Pi * 1.1f, Mathf.Pi * 1.9f, 8, ink, 3f, true);
		c.DrawArc(at + new Vector2(0f, 0.12f * r), r * 0.18f, Mathf.Pi * 0.1f, Mathf.Pi * 0.9f, 8, ink, 3f, true);
	}
}
