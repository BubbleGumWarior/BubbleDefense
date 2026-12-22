using Godot;
using Piece = BubbleDefense.BubbleAtlas.Piece;

namespace BubbleDefense;

/// <summary>
/// The yard's way of drawing a bubble: the same picture as <see cref="Draw"/>, put together from the
/// pieces in <see cref="BubbleAtlas"/>. Change the two together. Bosses are only drawn as shapes.
/// </summary>
public sealed partial class Bubble
{
	/// <summary>Draws one atlas piece as shapes, for a bubble of radius <paramref name="r"/> at the origin.</summary>
	internal static void DrawPiece(CanvasItem c, Piece piece, float r)
	{
		var at = Vector2.Zero;
		var white = Colors.White;
		void Arc(float radius, float width) => c.DrawArc(at, radius, 0, Mathf.Tau, 32, white, width, true);
		// One closed line, so the corner where it starts (the drop's tip) is joined like the others.
		void Edge(Vector2[] shape, float width)
		{
			var closed = new Vector2[shape.Length + 1];
			shape.CopyTo(closed, 0);
			closed[^1] = shape[0];
			c.DrawPolyline(closed, white, width, true);
		}
		switch (piece)
		{
			case Piece.InkRing: Arc(r, 5.5f); break;
			case Piece.Rim: Arc(r, 3f); break;
			case Piece.ThinRim: Arc(r, 2f); break;
			case Piece.GhostFill: c.DrawColoredPolygon(Ghost(at, r), white); Edge(Ghost(at, r), 1f); break;
			case Piece.DropFill: c.DrawColoredPolygon(Drop(at, r), white); Edge(Drop(at, r), 1f); break;
			case Piece.StretchFill: c.DrawColoredPolygon(Stretched(at, Vector2.Right, r), white); Edge(Stretched(at, Vector2.Right, r), 1f); break;
			case Piece.GhostInk: Edge(Ghost(at, r), 5.5f); break;
			case Piece.GhostRim: Edge(Ghost(at, r), 3f); break;
			case Piece.GhostThin: Edge(Ghost(at, r), 2f); break;
			case Piece.DropInk: Edge(Drop(at, r), 5.5f); break;
			case Piece.DropRim: Edge(Drop(at, r), 3f); break;
			case Piece.DropThin: Edge(Drop(at, r), 2f); break;
			case Piece.StretchInk: Edge(Stretched(at, Vector2.Right, r), 5.5f); break;
			case Piece.StretchRim: Edge(Stretched(at, Vector2.Right, r), 3f); break;
			case Piece.StretchThin: Edge(Stretched(at, Vector2.Right, r), 2f); break;
			case Piece.Rings1 or Piece.Rings2 or Piece.Rings3 or Piece.Rings4:
				int rings = piece - Piece.Rings1 + 1;
				for (int ring = 1; ring <= rings; ring++) Arc(r * (1f - ring * 0.8f / (rings + 1)), 1.6f);
				break;
			case Piece.Halo: Arc(r + 4f, 2.5f); break;
			case Piece.Froth: DrawDots(c, at, r, 1f); break;
			case Piece.Plus: DrawPlus(c, at, r, 1f); break;
			case Piece.Dashes: DrawDashes(c, at, r, 1f); break;
			case Piece.Crack: DrawZig(c, at, r, 1f); break;
			case Piece.Helm: DrawHelm(c, at, r, 1f); break;
			case Piece.Disc: c.DrawCircle(at, r, white, true, -1f, true); break;
		}
	}

	/// <summary><see cref="Draw"/> from atlas pieces, for every bubble but a boss.</summary>
	public void Stamp(CanvasItem c, BubbleAtlas atlas)
	{
		if (Dead || IsBoss) return;
		float r = DrawRadius(Layers) * (1f + Flash * 0.16f);
		float a = Hazy ? 0.35f : 1f;
		var at = Hazy ? Pos + new Vector2(Mathf.Sin(_age * 8f) * 2.5f, 0f) : Pos;
		int band = BandOf(Layers);
		// The pieces of a shape come in the order ghost, drop, stretch.
		int shape = Mirage ? 0 : Kind switch { BubbleKind.Gloop => 1, BubbleKind.Skimmer => 2, _ => -1 };
		float turn = shape == 2 && Lane != null ? (Lane.At(Dist + 8f) - Lane.At(Dist - 8f)).Angle() : 0f;
		if (!Lit)
		{
			var dim = new Color(0.72f, 0.82f, 1f, 0.45f * a);
			atlas.Stamp(c, shape < 0 ? Piece.ThinRim : Piece.GhostThin + shape * 3, at, r, dim, turn);
			return;
		}
		var fill = new Color(ColorOf(Layers), a);
		var rim = new Color((band % 4) switch { 1 => new Color("1d2340"), 2 => new Color("d5deea"), 3 => new Color("ffd23f"), _ => Colors.White }, a);
		var ink = new Color(Ink, a);
		var plain = new Color(1f, 1f, 1f, a);

		if (Poisoned) atlas.Disc(c, at, r * 1.6f + Mathf.Sin(_age * 7f) * 1.5f, new Color(0.62f, 0.95f, 0.1f, 0.55f * a));
		else if (GlowTime > 0f) atlas.Disc(c, at, r * 1.75f + Mathf.Sin(_age * 9f) * 1.5f, new Color(1f, 0.72f, 0.18f, 0.38f * a));

		if (Kind == BubbleKind.Warden)
		{
			StampWarden(c, atlas, at, r * 1.12f, fill, a);
			return;
		}

		if (shape >= 0)
		{
			atlas.Stamp(c, Piece.GhostFill + shape, at, r, fill, turn);
			if (band > 0) atlas.Stamp(c, Piece.GhostInk + shape * 3, at, r, ink, turn);
			atlas.Stamp(c, (band > 0 ? Piece.GhostRim : Piece.GhostThin) + shape * 3, at, r, rim, turn);
		}
		else
		{
			atlas.Disc(c, at, r, fill);
			if (band > 0) atlas.Stamp(c, Piece.InkRing, at, r, ink);
			atlas.Stamp(c, band > 0 ? Piece.Rim : Piece.ThinRim, at, r, rim);
			int tier = TierOf(Layers), rings = Mathf.Min(tier, 4);
			if (rings > 0) atlas.Stamp(c, Piece.Rings1 + rings - 1, at, r, new Color(1f, 1f, 1f, 0.8f * a));
			if (tier >= 5) atlas.Stamp(c, Piece.Halo, at, r, new Color(1f, 0.85f, 0.3f, 0.75f * a));
		}

		if (Kind == BubbleKind.Froth) atlas.Stamp(c, Piece.Froth, at, r, plain);
		else atlas.Disc(c, at + new Vector2(-r * 0.34f, -r * 0.38f), r * 0.18f, new Color(1, 1, 1, 0.95f * a));
		if (Kind == BubbleKind.Mender) atlas.Stamp(c, Piece.Plus, at, r, plain);
		else if (Mirage && Kind == BubbleKind.Gloop) atlas.Stamp(c, Piece.DropFill, at + new Vector2(0f, r * 0.1f), r * 0.42f, ink);
		else if (Mirage && Kind == BubbleKind.Skimmer) atlas.Stamp(c, Piece.Dashes, at, r, plain);
		if (Cracked) atlas.Stamp(c, Piece.Crack, at, r, plain);
	}

	void StampWarden(CanvasItem c, BubbleAtlas atlas, Vector2 at, float r, Color fill, float a)
	{
		var steelDark = new Color(0.33f, 0.38f, 0.48f, a);
		var ink = new Color(Ink, a);
		atlas.Disc(c, at, r, fill);
		atlas.Stamp(c, Piece.InkRing, at, r, ink);
		atlas.Stamp(c, Piece.Rim, at, r, new Color(0.62f, 0.67f, 0.75f, a));
		atlas.Stamp(c, Piece.Helm, at, r, new Color(1f, 1f, 1f, a));
		int total = (int)Toughness, left = PlatesLeft;
		for (int i = 0; i < total; i++)
		{
			var p = at + new Vector2((i - (total - 1) / 2f) * r * 0.34f, r * 0.5f);
			atlas.Disc(c, p, r * 0.15f, ink);
			atlas.Disc(c, p, r * 0.1f, i < left ? new Color(1f, 0.93f, 0.55f, a) : steelDark);
		}
		if (Cracked) atlas.Stamp(c, Piece.Crack, at, r, new Color(1f, 1f, 1f, a));
	}
}
