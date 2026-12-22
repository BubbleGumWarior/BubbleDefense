using Godot;
using System;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>
/// Every piece a bubble is made of, drawn once into one image. The yard stamps bubbles together out of
/// these (Bubble.Sprites.cs), so a whole crowd goes to the graphics chip in one draw call instead of
/// several a bubble. Most pieces are white and take their colour where they are stamped.
/// </summary>
public partial class BubbleAtlas : Node
{
	public enum Piece
	{
		/// <summary>Arcs 5.5, 3 and 2 wide: the dark edge, the rim and the thin rim of a round bubble.</summary>
		InkRing, Rim, ThinRim,
		GhostFill, DropFill, StretchFill,
		GhostInk, GhostRim, GhostThin, DropInk, DropRim, DropThin, StretchInk, StretchRim, StretchThin,
		/// <summary>One to four rings inside, one for each run of twenty layers.</summary>
		Rings1, Rings2, Rings3, Rings4,
		Halo, Froth, Plus, Dashes, Crack, Helm,
		/// <summary>A filled circle. It has sizes of its own.</summary>
		Disc,
	}

	/// <summary>The bubble radii the pieces are drawn at. One in between is stretched from the nearest, by 15% at most.</summary>
	static readonly float[] Radii = { 12f, 16f, 21f, 28f, 37f, 48f, 62f };
	static readonly float[] DiscRadii = { 3f, 6f, 12f, 24f, 48f, 96f };
	const int Width = 2048, Gap = 2;

	readonly SubViewport _port = new() { Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
	readonly Painter _painter;
	/// <summary>The picture holds its colours already multiplied by their alpha.</summary>
	readonly CanvasItemMaterial _blend = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
	readonly List<(Piece piece, float radius, Rect2 at)> _cells = new();
	readonly Rect2[,] _regions = new Rect2[(int)Piece.Disc, 7];
	readonly Rect2[] _discs = new Rect2[6];
	Texture2D? _texture;
	/// <summary>Pixels to a map unit the pieces are drawn at.</summary>
	float _pixels;

	public BubbleAtlas()
	{
		AddChild(_port);
		_port.AddChild(_painter = new Painter(Paint));
	}

	/// <summary>A draw layer that pieces can be stamped on. Nothing drawn as shapes belongs on it.</summary>
	public Painter Layer(Action<CanvasItem> paint) => new(paint) { Material = _blend };

	/// <summary>Draws the pieces as sharp as the screen needs, or again if it now needs another sharpness.</summary>
	public void Bake(float pixels)
	{
		// The limits keep the image within 2048 square, which every phone this runs on can hold.
		pixels = Mathf.Clamp(pixels, 0.8f, 1.4f);
		if (Mathf.Abs(pixels - _pixels) < 0.08f) return;
		_pixels = pixels;
		Pack();
		Redraw();
	}

	/// <summary>Draws the image again, for a phone that lost it while the game was in the background.</summary>
	public void Redraw()
	{
		if (_pixels == 0f) return;
		_painter.QueueRedraw();
		_port.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
	}

	/// <summary>Half the side of the square a piece needs, in map units.</summary>
	static float Extent(Piece piece, float r) => piece switch
	{
		Piece.InkRing or Piece.Rim or Piece.ThinRim => r + 5f,
		Piece.GhostFill or Piece.GhostInk or Piece.GhostRim or Piece.GhostThin => r * 1.4f + 5f,
		Piece.DropFill or Piece.DropInk or Piece.DropRim or Piece.DropThin => r * 1.55f + 7f,
		Piece.StretchFill or Piece.StretchInk or Piece.StretchRim or Piece.StretchThin => r * 1.55f + 5f,
		Piece.Halo => r + 8f,
		Piece.Froth => r * 0.7f + 3f,
		Piece.Plus => r * 0.65f + 3f,
		Piece.Dashes => r * 0.45f + 4f,
		Piece.Crack => r + 3f,
		Piece.Helm => r * 1.65f + 4f,
		_ => r + 2f,
	};

	/// <summary>Gives every piece its square, in rows, tallest first.</summary>
	void Pack()
	{
		_cells.Clear();
		var wanted = new List<(Piece piece, int size, float radius, int side)>();
		int Side(Piece piece, float r) => Mathf.CeilToInt(Extent(piece, r) * _pixels) * 2;
		for (int p = 0; p < (int)Piece.Disc; p++)
			for (int i = 0; i < Radii.Length; i++) wanted.Add(((Piece)p, i, Radii[i], Side((Piece)p, Radii[i])));
		for (int i = 0; i < DiscRadii.Length; i++) wanted.Add((Piece.Disc, i, DiscRadii[i], Side(Piece.Disc, DiscRadii[i])));
		wanted.Sort((a, b) => b.side.CompareTo(a.side));

		int x = 0, y = 0, row = 0;
		foreach (var (piece, size, radius, side) in wanted)
		{
			if (x + side > Width) (x, y, row) = (0, y + row + Gap, 0);
			var at = new Rect2(x, y, side, side);
			x += side + Gap;
			row = Math.Max(row, side);
			if (piece == Piece.Disc) _discs[size] = at;
			else _regions[(int)piece, size] = at;
			_cells.Add((piece, radius, at));
		}
		_port.Size = new Vector2I(Width, y + row);
	}

	void Paint(CanvasItem c)
	{
		var scale = new Vector2(_pixels, _pixels);
		foreach (var (piece, radius, at) in _cells)
		{
			c.DrawSetTransform(at.GetCenter(), 0f, scale);
			Bubble.DrawPiece(c, piece, radius);
		}
		c.DrawSetTransform(Vector2.Zero);
	}

	/// <summary>Stamps a piece for a bubble of radius <paramref name="r"/>, in this colour.</summary>
	public void Stamp(CanvasItem c, Piece piece, Vector2 at, float r, Color tint, float angle = 0f)
	{
		// The nearest size by ratio.
		int i = 0;
		while (i < Radii.Length - 1 && r * r > Radii[i] * Radii[i + 1]) i++;
		Put(c, _regions[(int)piece, i], at, r / Radii[i], tint, angle);
	}

	/// <summary>Stamps a filled circle.</summary>
	public void Disc(CanvasItem c, Vector2 at, float r, Color tint)
	{
		int i = 0;
		while (i < DiscRadii.Length - 1 && DiscRadii[i] < r) i++;
		Put(c, _discs[i], at, r / DiscRadii[i], tint, 0f);
	}

	void Put(CanvasItem c, Rect2 region, Vector2 at, float stretch, Color tint, float angle)
	{
		_texture ??= _port.GetTexture();
		var size = region.Size * (stretch / _pixels);
		var color = new Color(tint.R * tint.A, tint.G * tint.A, tint.B * tint.A, tint.A);
		if (angle == 0f)
		{
			c.DrawTextureRectRegion(_texture, new Rect2(at - size / 2f, size), region, color);
			return;
		}
		c.DrawSetTransform(at, angle);
		c.DrawTextureRectRegion(_texture, new Rect2(-size / 2f, size), region, color);
		c.DrawSetTransform(Vector2.Zero);
	}
}
