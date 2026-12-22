using Godot;
using System;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>
/// Short-lived drawn effects (projectiles, rings, puffs) without creating a node per effect.
/// There are two sorts. An effect added with <see cref="Add"/> draws itself and may do something when it
/// ends: a shot lands its damage that way, so none is ever dropped. The pop effects (rings, sparkles,
/// dust, coins) are only for show: they are stamped from one small image, in one draw call, and there is
/// a limit to how many show at once.
/// </summary>
public partial class Fx : Node2D
{
	sealed class Effect
	{
		public float T, Delay, Dur;
		public Action<Fx, float> Draw = null!;
		public Action? End;
		/// <summary>Only for show and started during a pause, so it plays out during it.</summary>
		public bool Live;
	}

	enum Sort { Ring, Spark, Dust, Coin }

	struct Bit
	{
		public Sort Sort;
		public Vector2 At, Way;
		public float T, Delay, Dur, Reach, Size;
		public Color Color;
		public bool Live;
	}

	const int MostBits = 320, MostBitsLow = 90;
	/// <summary>A wider ring than this is drawn as a shape: there are few of them, and the sprite would blur.</summary>
	const float WidestRing = 90f;

	readonly List<Effect> _list = new();
	readonly List<Effect> _adding = new();
	readonly Bit[] _bits = new Bit[MostBits];
	int _bitCount;
	/// <summary>For looks only, so how many effects a phone shows never touches the match's own dice.</summary>
	static readonly Random Looks = new();

	/// <summary>Wraps what an effect does when it lands, so it keeps the context it was thrown in.</summary>
	public Func<Action, Action>? Wrap;

	/// <summary>The player has paused: see <see cref="UpdateLive"/>.</summary>
	public bool Held;

	public Fx() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;

	public void Add(float dur, Action<Fx, float> draw, Action? end = null, float delay = 0f)
		=> _adding.Add(new Effect { Dur = dur, Delay = delay, Draw = draw, End = end != null && Wrap != null ? Wrap(end) : end, Live = Held && end == null });

	/// <summary>
	/// During a pause: placing, selling and upgrading still puff and sparkle. Everything thrown before the
	/// pause stays where it is, since shots land their damage through here.
	/// </summary>
	public void UpdateLive(float dt) => Step(dt, liveOnly: true);

	public void Update(float dt) => Step(dt, liveOnly: false);

	/// <summary>Drops every effect, including shots that have not landed yet.</summary>
	public void Clear()
	{
		_list.Clear();
		_adding.Clear();
		_bitCount = 0;
	}

	void Step(float dt, bool liveOnly)
	{
		_list.AddRange(_adding);
		_adding.Clear();
		for (int i = _list.Count - 1; i >= 0; i--)
		{
			var e = _list[i];
			if (liveOnly && !e.Live) continue;
			if (e.Delay > 0f) { e.Delay -= dt; continue; }
			e.T += dt;
			if (e.T >= e.Dur) { _list.RemoveAt(i); e.End?.Invoke(); }
		}
		for (int i = _bitCount - 1; i >= 0; i--)
		{
			ref var b = ref _bits[i];
			if (liveOnly && !b.Live) continue;
			if (b.Delay > 0f) { b.Delay -= dt; continue; }
			b.T += dt;
			// Order does not matter, so the last one takes the gap.
			if (b.T >= b.Dur) _bits[i] = _bits[--_bitCount];
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (var e in _list)
			if (e.Delay <= 0f) e.Draw(this, Mathf.Clamp(e.T / e.Dur, 0f, 1f));
		if (_bitCount == 0) return;
		var image = Sprites;
		for (int i = 0; i < _bitCount; i++)
		{
			ref var b = ref _bits[i];
			if (b.Delay > 0f) continue;
			float p = Mathf.Clamp(b.T / b.Dur, 0f, 1f);
			switch (b.Sort)
			{
				case Sort.Ring:
					Hoop(image, b.At, 6f + (b.Reach - 6f) * Out(p), b.Size * (1f - p * 0.7f), A(b.Color, 1f - p));
					break;
				case Sort.Spark:
					Spot(image, b.At + b.Way * b.Reach * Out(p) + new Vector2(0, -14f * p), b.Size * (1f - p * 0.5f), A(b.Color, 1f - p));
					break;
				case Sort.Dust:
					Spot(image, b.At + b.Way * b.Reach * (0.7f + p) + new Vector2(0, b.Reach * 0.25f), 8f + 10f * p, A(b.Color, 0.6f * (1f - p)));
					break;
				case Sort.Coin:
					var at = b.At + b.Way * 80f * p + new Vector2(0, 160f * p * p);
					Spot(image, at, 11f, A(new Color("a8780c"), 1f - p * p));
					Spot(image, at, 8f, A(new Color("ffd45e"), 1f - p * p));
					break;
			}
		}
	}

	static float Out(float p) => 1f - Mathf.Pow(1f - p, 3f);
	static Color A(Color c, float a) => new(c.R, c.G, c.B, c.A * a);

	/// <summary>Keeps one more effect for show, unless there are already as many as this setting allows.</summary>
	void Throw(Bit bit)
	{
		int most = Quality.Low ? MostBitsLow : MostBits;
		// Rings say where a layer came off, so the sparkles give way to them first.
		if (_bitCount >= (bit.Sort == Sort.Ring ? most : most * 3 / 4)) return;
		bit.Live = Held;
		_bits[_bitCount++] = bit;
	}

	public void Ring(Vector2 at, float radius, Color color, float dur, float width, float delay = 0f)
	{
		if (radius > WidestRing)
			Add(dur, (c, p) => c.DrawArc(at, 6f + (radius - 6f) * Out(p), 0, Mathf.Tau, 64, A(color, 1f - p), width * (1f - p * 0.7f), true), delay: delay);
		else Throw(new Bit { Sort = Sort.Ring, At = at, Reach = radius, Size = width, Color = color, Dur = dur, Delay = delay });
	}

	public void Sparkles(Vector2 at, int count, Color color)
	{
		if (Quality.Low) count = (count + 1) / 2;
		for (int i = 0; i < count; i++)
		{
			float a = Looks.NextSingle() * Mathf.Tau, dist = 30f + Looks.NextSingle() * 60f, r = 3f + Looks.NextSingle() * 4f;
			Throw(new Bit { Sort = Sort.Spark, At = at, Way = Vector2.FromAngle(a), Reach = dist, Size = r, Color = color, Dur = 0.4f + Looks.NextSingle() * 0.25f });
		}
	}

	public void Dust(Vector2 at, float radius)
	{
		int count = Quality.Low ? 5 : 9;
		for (int i = 0; i < count; i++)
			Throw(new Bit { Sort = Sort.Dust, At = at, Way = Vector2.FromAngle(Mathf.Tau * i / count), Reach = radius, Color = new Color("d9c08a"), Dur = 0.5f });
	}

	public void Coins(Vector2 at)
	{
		for (int i = 0; i < 5; i++)
			Throw(new Bit { Sort = Sort.Coin, At = at, Way = Vector2.FromAngle(-2.2f + i * 0.34f), Dur = 0.8f });
	}

	// ------------------------------------------------------------ the sprites

	/// <summary>Stroke widths of the ring sprites, as a share of the ring's radius.</summary>
	static readonly float[] Strokes = { 0.03f, 0.045f, 0.065f, 0.095f, 0.14f, 0.2f, 0.3f, 0.45f, 0.65f };
	/// <summary>A sprite's square, and how far from its middle the paint reaches, in pixels.</summary>
	const int Cell = 128;
	const float Edge = 56f;

	static ImageTexture? _sprites;
	/// <summary>A filled circle, then a ring of each stroke width, side by side. White, to be tinted.</summary>
	static ImageTexture Sprites => _sprites ??= Paint();

	static ImageTexture Paint()
	{
		int width = Cell * (Strokes.Length + 1);
		var data = new byte[width * Cell * 4];
		Array.Fill(data, (byte)255);
		for (int cell = 0; cell <= Strokes.Length; cell++)
		{
			// The middle of the stroke, and half its width. The disc is everything inside the edge.
			float stroke = cell == 0 ? 0f : Strokes[cell - 1];
			float middle = Edge / (1f + stroke / 2f), half = middle * stroke / 2f;
			for (int y = 0; y < Cell; y++)
				for (int x = 0; x < Cell; x++)
				{
					float dx = x + 0.5f - Cell / 2f, dy = y + 0.5f - Cell / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
					float covered = cell == 0 ? Edge - d + 0.5f : half - Mathf.Abs(d - middle) + 0.5f;
					data[(y * width + cell * Cell + x) * 4 + 3] = (byte)(Mathf.Clamp(covered, 0f, 1f) * 255f);
				}
		}
		var image = Image.CreateFromData(width, Cell, false, Image.Format.Rgba8, data);
		image.GenerateMipmaps();
		return ImageTexture.CreateFromImage(image);
	}

	void Spot(Texture2D image, Vector2 at, float r, Color color) => Stamp(image, 0, at, r * Cell / 2f / Edge, color);

	/// <summary>A ring like DrawArc's: the radius is to the middle of its stroke.</summary>
	void Hoop(Texture2D image, Vector2 at, float r, float width, Color color)
	{
		float want = width / r;
		int i = 0;
		while (i < Strokes.Length - 1 && want * want > Strokes[i] * Strokes[i + 1]) i++;
		Stamp(image, i + 1, at, r * (1f + Strokes[i] / 2f) * Cell / 2f / Edge, color);
	}

	void Stamp(Texture2D image, int cell, Vector2 at, float half, Color color)
		=> DrawTextureRectRegion(image, new Rect2(at.X - half, at.Y - half, half * 2f, half * 2f), new Rect2(cell * Cell, 0, Cell, Cell), color);
}
