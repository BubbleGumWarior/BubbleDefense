using Godot;
using System;

namespace BubbleDefense;

/// <summary>A draw layer whose picture is supplied by its owner.</summary>
public partial class Painter : Node2D
{
	readonly Action<CanvasItem> _paint;

	public Painter(Action<CanvasItem> paint) => _paint = paint;

	public override void _Draw() => _paint(this);
}
