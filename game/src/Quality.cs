using Godot;
using System.Linq;

namespace BubbleDefense;

/// <summary>The graphics choices on the Settings screen. Neither changes how a match plays.</summary>
public static class Quality
{
	/// <summary>Fewer pop effects and a simpler night.</summary>
	public static bool Low { get; private set; }
	/// <summary>Frames drawn a second: 60, or 30 to spare a weak phone.</summary>
	public static int Fps { get; private set; } = 60;

	/// <summary>Reads the save. Dev: `--low` and `--fps=30` set them for one run without writing it.</summary>
	public static void Load()
	{
		var args = OS.GetCmdlineUserArgs();
		Low = args.Contains("--low") || Save.LowGraphics;
		Fps = args.Contains("--fps=30") ? 30 : Save.FrameRate;
		Engine.MaxFps = Fps;
	}

	public static void SetLow(bool low)
	{
		Save.LowGraphics = low;
		Load();
	}

	public static void SetFps(int fps)
	{
		Save.FrameRate = fps;
		Load();
	}
}
