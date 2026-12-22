using Godot;

namespace BubbleDefense;

/// <summary>
/// The yard's map, drawn once into an image and shown as one picture. As shapes it is some 200 draw
/// calls every frame for something that changes only when a lane opens.
/// </summary>
public partial class MapBake : Node2D
{
	readonly SubViewport _port = new() { Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
	readonly MapView _view;
	/// <summary>The part of the map in the picture, in map units.</summary>
	Rect2 _area;

	public MapBake(MapView view)
	{
		_view = view;
		AddChild(_port);
		_port.AddChild(view);
		view.Changed = Redraw;
	}

	/// <summary>Takes a picture of this part of the map at this many pixels to a map unit: what the screen shows.</summary>
	public void Cover(Rect2 area, float pixels)
	{
		var size = new Vector2I(Mathf.CeilToInt(area.Size.X * pixels), Mathf.CeilToInt(area.Size.Y * pixels));
		if (size.X < 2 || size.Y < 2) return;
		_area = new Rect2(area.Position, (Vector2)size / pixels);
		_port.Size = size;
		_view.Scale = new Vector2(pixels, pixels);
		_view.Position = -area.Position * pixels;
		Redraw();
	}

	public void Redraw()
	{
		if (_area.Size == Vector2.Zero) return;
		_port.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_area.Size != Vector2.Zero) DrawTextureRect(_port.GetTexture(), _area, false);
	}
}
