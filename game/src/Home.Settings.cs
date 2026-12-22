using Godot;
using System;

namespace BubbleDefense;

public partial class Home
{
	/// <summary>The two graphics choices, first on the Settings screen.</summary>
	void AddGraphicsCards(GridContainer grid, float pu, float width)
	{
		Choice(grid, pu, width, "Low graphics", Quality.Low ? "On: fewer effects, simpler night" : "Off: tap for an older phone", Quality.Low,
			() => Quality.SetLow(!Quality.Low));
		bool slow = Quality.Fps == 30;
		Choice(grid, pu, width, "Frame rate", slow ? "30 a second: easier on an older phone" : "60 a second: smoothest", slow,
			() => Quality.SetFps(slow ? 60 : 30));
	}

	/// <summary>A card that switches when tapped. It passes drags on, so the screen still scrolls.</summary>
	void Choice(GridContainer grid, float pu, float width, string name, string note, bool on, Action flip)
	{
		var card = new PanelContainer { CustomMinimumSize = new Vector2(width, 0), MouseFilter = MouseFilterEnum.Pass };
		var sb = new StyleBoxFlat { BgColor = new Color(on ? "eef7d4" : "fff8e6"), BorderColor = new Color(on ? "4f8a2c" : "8a6a3a") };
		sb.SetBorderWidthAll(Mathf.Max(2, Mathf.RoundToInt((on ? 5f : 2.4f) * pu)));
		sb.SetCornerRadiusAll(Mathf.RoundToInt(16f * pu));
		sb.ContentMarginLeft = sb.ContentMarginRight = 18f * pu;
		sb.ContentMarginTop = sb.ContentMarginBottom = 12f * pu;
		card.AddThemeStyleboxOverride("panel", sb);
		var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		lines.AddChild(Text(name, 26f * pu, Ink, true));
		var about = Text(note, 21f * pu, InkSoft);
		about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		about.CustomMinimumSize = new Vector2(width - 36f * pu, 0);
		lines.AddChild(about);
		card.AddChild(lines);

		var down = Vector2.Zero;
		card.GuiInput += e =>
		{
			if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) return;
			if (mb.Pressed) { down = mb.GlobalPosition; return; }
			// A tap, not a drag.
			if ((mb.GlobalPosition - down).Length() >= 24f) return;
			Sound.Tap();
			flip();
			// Deferred: rebuilding frees the card that is still handling this tap.
			Callable.From(() => { if (_openScreen == "settings") BuildScreen("settings", animate: false); }).CallDeferred();
		};
		grid.AddChild(card);
	}
}
