using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The screens a match ends on: defeat, with another go or the main menu, and victory. Both tell how the
/// run went.
/// </summary>
public partial class Battle
{
	/// <summary>The card over the yard once a match has been won or lost.</summary>
	Control? _endCard;
	/// <summary>The defeat card is up. Alone, the new run waits behind it.</summary>
	bool _lost;

	/// <summary>
	/// The last life is gone. The yard starts over straight away, as it does on every phone in co-op, and
	/// the card goes over it.
	/// </summary>
	void Lose()
	{
		int round = _wave, run = _pops / _players;
		string why = _leakedBoss != null ? $"{_leakedBoss} got through!" : "The garden was overrun.";
		// Read now: the bugs are gone once the yard starts over.
		var story = Story();
		long before = _lifetime;
		CancelDrag();
		Restart();
		// Nothing carries the new run on by itself while this is read.
		_auto = false;
		Paint(_autoBtn, false);
		_lost = true;

		var lines = new List<Control>
		{
			Words($"You lost on round {round}", 38, Ink),
			Words(why, 24, Ink),
			story,
		};
		if (run > 0 && !_noSave) lines.Add(Words($"{run:N0} pops added to your total.", 20, Ink));
		foreach (var def in GameData.Towers.Where(d => d.UnlockPops > before && d.UnlockPops <= _lifetime))
			lines.Add(Words($"New bug unlocked: {def.Name}!", 24, Ink));

		ShowEnd("Defeat", new Color("b4472c"), lines,
			("Main menu", TryLeave, false),
			// The new run is already set up behind the card.
			("Retry", CloseEnd, true));
	}

	/// <summary>The last round is cleared.</summary>
	void Win()
	{
		if (_won) return;
		_won = true;
		if (Saves) RunStore.Delete(_mapId);
		Select(null);
		CancelDrag();

		var lines = new List<Control>
		{
			Words("The garden is safe!", 34, Ink),
			Words($"All {GameData.Economy.Rounds} rounds on {GameData.Mode.Name} cleared, with {_lives} {(_lives == 1 ? "life" : "lives")} left.", 24, Ink),
			Story(),
			Words($"{_lifetime:N0} pops in all your games." + (NextLocked is { } next ? $" Next bug: {next.Name} at {next.UnlockPops:N0}." : ""), 20, Ink),
		};
		var buttons = new List<(string, Action, bool)> { ("Main menu", Leave, _net != null) };
		if (_net == null) buttons.Add(("Play again", () => GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene), true));
		// Nothing left to come back to.
		else _net.Finished();
		ShowEnd("Victory!", new Color("c8901c"), lines, buttons.ToArray());
	}

	/// <summary>The best bugs of the run and a few numbers about it.</summary>
	Control Story()
	{
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 12);
		var standing = _towers.Where(t => !t.Selling).ToList();
		var best = standing.Where(t => t is not Hero && t.PopCount > 0).OrderByDescending(t => t.PopCount).ToList();
		string Named(Tower t) => _players > 1 ? $"{_seats[t.SeatNo]?.Name}'s {t.Def.Name}" : t.Def.Name;

		if (best.Count > 0)
		{
			var top = best[0];
			int path = Enumerable.Range(0, top.Def.Paths.Count).MaxBy(p => top.Tiers[p]);
			string build = top.Tiers[path] > 0 ? $"{top.Def.Paths[path].Tiers[top.Tiers[path] - 1].Name}  ·  {string.Join('-', top.Tiers)}" : "No upgrades";

			var frame = Panel(new Color("fff8e6"), new Color("b99a62"), 20f);
			var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			row.AddThemeConstantOverride("separation", 22);
			frame.AddChild(row);
			row.AddChild(new TextureRect { Texture = GameData.Icon(top.Def.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(120, 120), MouseFilter = MouseFilterEnum.Ignore });
			var about = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
			about.AddThemeConstantOverride("separation", 0);
			row.AddChild(about);
			foreach (var (text, size) in new[] { ("Top bug", 18), (Named(top), 32), (build, 20), ($"{top.PopCount:N0} pops  ·  {100L * top.PopCount / Math.Max(1, _pops)}% of all", 28) })
			{
				var line = Words(text, size, Ink);
				line.HorizontalAlignment = HorizontalAlignment.Left;
				about.AddChild(line);
			}
			box.AddChild(frame);
			if (best.Count > 1)
				box.AddChild(Words("Next best:  " + string.Join("   ·   ", best.Skip(1).Take(2).Select(t => $"{Named(t)} {t.PopCount:N0}")), 20, Ink));
		}

		var numbers = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		numbers.AddThemeConstantOverride("separation", 14);
		box.AddChild(numbers);
		void Number(string value, string what)
		{
			var tile = Panel(new Color("efe0b6"), new Color("b99a62"), 18f);
			var col = new VBoxContainer();
			col.AddThemeConstantOverride("separation", 0);
			tile.AddChild(col);
			col.AddChild(Words(value, 30, Ink));
			col.AddChild(Words(what, 17, Ink));
			numbers.AddChild(tile);
		}
		Number($"{_pops:N0}", "layers popped");
		Number($"{standing.Count(t => t is not Hero):N0}", "bugs in the garden");
		Number($"{standing.Sum(t => t.Spent):N0}", "coins in the garden");
		if (_hero is { } hero) Number($"Level {hero.Level}", $"{hero.Info.Name}, {hero.HeroPops:N0} hero pops");

		if (_players > 1)
			box.AddChild(Words("Popped:  " + string.Join("   ·   ", _seats.Where(s => s != null)
				.Select(s => $"{s!.Name} {standing.Where(t => t.SeatNo == s.Index).Sum(t => (long)t.PopCount):N0}")), 20, Ink));
		return box;
	}

	PanelContainer Panel(Color bg, Color border, float margin)
	{
		var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
		panel.AddThemeStyleboxOverride("panel", Box(bg, border, 3, 18, margin));
		return panel;
	}

	/// <summary>Darkens the yard and puts the card in the middle of the screen. Nothing under it can be touched.</summary>
	void ShowEnd(string title, Color edge, List<Control> lines, params (string text, Action press, bool main)[] buttons)
	{
		var dim = new ColorRect { Color = new Color(0.04f, 0.08f, 0.03f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		var centre = new CenterContainer();
		centre.SetAnchorsPreset(LayoutPreset.FullRect);
		dim.AddChild(centre);

		var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
		card.AddThemeStyleboxOverride("panel", Box(new Color("f6ecd2"), edge, 7, 30, 40f));
		centre.AddChild(card);
		var col = new VBoxContainer { CustomMinimumSize = new Vector2(720, 0) };
		col.AddThemeConstantOverride("separation", 12);
		card.AddChild(col);
		col.AddChild(Words(title, 60, edge.Darkened(0.2f)));
		foreach (var line in lines) col.AddChild(line);

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 28);
		col.AddChild(row);
		foreach (var (text, press, main) in buttons)
		{
			var button = TextButton(text, main ? 32 : 28, new Color(main ? "ffc83d" : "efe0b6"), new Color("3a2606"), new Vector2(260, 82));
			button.Pressed += press;
			row.AddChild(button);
		}

		_endCard = dim;
		_hud.AddChild(dim);
	}

	void CloseEnd()
	{
		_lost = false;
		_endCard?.QueueFree();
		_endCard = null;
	}
}
