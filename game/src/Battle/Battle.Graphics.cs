using Godot;

namespace BubbleDefense;

/// <summary>
/// What keeps the yard cheap to draw: the map as one picture, the bubbles stamped from one atlas, and in
/// Low graphics a night worked out on a grid. None of it changes how a match plays.
/// </summary>
public partial class Battle
{
	MapBake _mapBake = null!;
	BubbleAtlas _atlas = null!;
	Painter _bossLayer = null!;
	/// <summary>Low graphics only: what the darkness is drawn on.</summary>
	ArrayMesh? _darkGrid;
	/// <summary>Map units between the corners of that grid.</summary>
	const float DarkCell = 18f;
	/// <summary>How far the window stretched the canvas when the pictures were last made.</summary>
	float _stretch;

	Node2D BuildMap()
	{
		_mapView = new MapView(_map);
		return _mapBake = new MapBake(_mapView);
	}

	/// <summary>Bosses stay shapes, under the crowd. Every other bubble is stamped from the atlas.</summary>
	void BuildBubbleLayers()
	{
		AddChild(_atlas = new BubbleAtlas());
		_world.AddChild(_bossLayer = new Painter(c => { foreach (var b in _bubbles) if (b.IsBoss) b.Draw(c); }));
		_world.AddChild(_bubbleLayer = _atlas.Layer(c => { foreach (var b in _bubbles) b.Stamp(c, _atlas); }));
	}

	/// <summary>Makes the map picture and the bubble pieces as sharp as this screen is.</summary>
	void CoverScreen()
	{
		float s = _world.Scale.X;
		if (s <= 0f) return;
		// Screen pixels to a map unit: the yard's fit, times the stretch of the whole canvas.
		_stretch = GetViewport().GetFinalTransform().Scale.X;
		float pixels = s * _stretch;
		var seen = new Rect2(-_world.Position / s, Size / s);
		_mapBake.Cover(seen, pixels);
		_atlas.Bake(pixels);
		if (Quality.Low) BuildDarkGrid(seen);
	}

	/// <summary>A window can change size and keep its shape, which <c>Resized</c> does not report.</summary>
	void WatchScreen()
	{
		if (GetViewport().GetFinalTransform().Scale.X != _stretch) CoverScreen();
	}

	/// <summary>A phone may throw away drawn pictures while the game is in the background.</summary>
	void Rebake()
	{
		_mapBake.Redraw();
		_atlas.Redraw();
	}

	void BuildDarkGrid(Rect2 area)
	{
		int cols = Mathf.CeilToInt(area.Size.X / DarkCell), rows = Mathf.CeilToInt(area.Size.Y / DarkCell);
		if (cols < 1 || rows < 1) return;
		var points = new Vector2[(cols + 1) * (rows + 1)];
		for (int y = 0; y <= rows; y++)
			for (int x = 0; x <= cols; x++)
				points[y * (cols + 1) + x] = area.Position + area.Size * new Vector2((float)x / cols, (float)y / rows);
		var corners = new int[cols * rows * 6];
		for (int y = 0, i = 0; y < rows; y++)
			for (int x = 0; x < cols; x++)
			{
				int a = y * (cols + 1) + x, b = a + 1, c = a + cols + 1, d = c + 1;
				foreach (int corner in new[] { a, b, c, b, d, c }) corners[i++] = corner;
			}
		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = points;
		arrays[(int)Mesh.ArrayType.Index] = corners;
		_darkGrid = new ArrayMesh();
		_darkGrid.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		_darkLayer.QueueRedraw();
	}
}
