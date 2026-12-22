using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BubbleDefense;

/// <summary>
/// What co-op phones say to each other, and the few things they all have to agree on. The design is in
/// docs/MULTIPLAYER.md: phones send only what a player did, and every phone runs the same match.
/// </summary>
public static class Net
{
	public const int MaxSeats = 4;
	/// <summary>UDP. Test runs side by side on one computer move them with `--port=`.</summary>
	public static int Port => int.TryParse(Arg("--port"), out var port) ? port : 47624;
	public static int BeaconPort => Port + 1;
	/// <summary>Raise this whenever the messages change.</summary>
	public const int Version = 1;
	/// <summary>Match ticks in one turn. The match runs at 60 ticks a second, so the host sends ten turns a second.</summary>
	public const int TicksPerTurn = 6;
	public const float Step = 1f / 60f;
	/// <summary>Dev only: `--turbo=4` plays a test match four times as fast.</summary>
	public static int Turbo { get; } = int.TryParse(Arg("--turbo"), out var turbo) ? turbo : 1;

	public static readonly Color[] SeatColors = { new("4fc3ff"), new("ff9a3c"), new("ff6fc8"), new("ffe14d") };

	static readonly JsonSerializerOptions Json = new() { IncludeFields = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

	public static byte[] Pack(Msg m) => JsonSerializer.SerializeToUtf8Bytes(m, Json);

	/// <summary>Null for anything that is not one of our messages.</summary>
	public static Msg? Unpack(byte[] bytes)
	{
		try { return JsonSerializer.Deserialize<Msg>(bytes, Json); }
		catch (JsonException) { return null; }
	}

	/// <summary>Dev: an argument such as `--profile=two`, or null.</summary>
	public static string? Arg(string key)
		=> OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(key + "="))?.Substring(key.Length + 1);

	/// <summary>A shape for each seat as well as a colour, so nothing rests on colour alone.</summary>
	public static void DrawSeat(CanvasItem c, int seat, Vector2 at, float r, Color color)
	{
		var ink = new Color(0.12f, 0.08f, 0.02f);
		if (seat == 0)
		{
			c.DrawCircle(at, r + 2.5f, ink);
			c.DrawCircle(at, r, color);
			return;
		}
		Vector2[] shape = seat switch
		{
			1 => new Vector2[] { new(0, -1.15f), new(1.1f, 0.85f), new(-1.1f, 0.85f) },
			2 => new Vector2[] { new(-0.9f, -0.9f), new(0.9f, -0.9f), new(0.9f, 0.9f), new(-0.9f, 0.9f) },
			_ => new Vector2[] { new(0, -1.25f), new(1.1f, 0), new(0, 1.25f), new(-1.1f, 0) },
		};
		var points = shape.Select(p => at + p * r).ToArray();
		c.DrawColoredPolygon(points, color);
		c.DrawPolyline(points.Append(points[0]).ToArray(), ink, 2.5f, true);
	}

	/// <summary>Two installs with different data would play different games.</summary>
	public static string DataCode()
	{
		var print = Print.New();
		var files = new[] { "res://data", "res://data/maps" }
			.SelectMany(dir => DirAccess.GetFilesAt(dir).Where(f => f.EndsWith(".json")).OrderBy(f => f, StringComparer.Ordinal).Select(f => $"{dir}/{f}"));
		foreach (var path in files)
			foreach (var b in FileAccess.GetFileAsBytes(path))
				if (b != '\r') print.Add((int)b);
		return print.Code;
	}

	/// <summary>
	/// Tells two builds of the same kind of device apart. A PC and a phone are built separately, so only the
	/// data is compared between those.
	/// </summary>
	public static string Build => $"{OS.GetName()} {Engine.GetArchitectureName()} {typeof(Net).Module.ModuleVersionId:N}";

	public static bool SameBuild(string mine, string theirs)
		=> mine[..mine.LastIndexOf(' ')] != theirs[..Math.Max(0, theirs.LastIndexOf(' '))] || mine == theirs;

	/// <summary>Only addresses on a home network or a hotspot are let in: there is no internet play.</summary>
	public static bool IsLocal(string address)
	{
		if (address.StartsWith("::ffff:")) address = address.Substring(7);
		var part = address.Split('.');
		if (part.Length != 4 || !int.TryParse(part[0], out var a) || !int.TryParse(part[1], out var b)) return address == "::1";
		return a == 10 || a == 127 || a == 192 && b == 168 || a == 172 && b is >= 16 and <= 31 || a == 169 && b == 254;
	}

	/// <summary>This device's addresses on the local network, most likely first.</summary>
	public static List<string> LocalAddresses()
		=> IP.GetLocalAddresses().Where(a => a.Contains('.') && IsLocal(a) && !a.StartsWith("127.") && !a.StartsWith("169.254."))
			.OrderBy(a => a.StartsWith("192.168.") ? 0 : a.StartsWith("172.") ? 1 : 2).ToList();
}

/// <summary>Something a player did, to take effect before the tick after <see cref="At"/> on every phone.</summary>
public sealed class Act
{
	public long At;
	public int Seat;
	/// <summary>Counts up for each player, so one sent twice is only done once.</summary>
	public int N;
	public string T = "";
	public int I, V;
	public float X, Y;
	public string S = "";
}

public sealed class SeatInfo
{
	public bool Used, Ready;
	public string Name = "";
	/// <summary>"" when every hero this player owns is taken.</summary>
	public string Hero = "";
	public string[] Mods = Array.Empty<string>();
}

/// <summary>Everything a phone needs to build the same yard as the others.</summary>
public sealed class Setup
{
	public string Map = "meadow-loop", Mode = "medium";
	public SeatInfo[] Seats = { new(), new(), new(), new() };
	/// <summary>The host owns the Time manipulation pack, so pause and 2x are there for the host.</summary>
	public bool TimePack;
	public Area Area = new();
}

/// <summary>
/// Where nobody may build: under the buttons of any player's screen. Screens differ in shape, so each
/// covers different ground, and the match has to give the same answer on all of them.
/// </summary>
public sealed class Area
{
	/// <summary>Map x where the narrowest screen's shop starts.</summary>
	public float Right = MapData.Width;
	/// <summary>x, y, width, height in map units.</summary>
	public List<float[]> Blocked = new();
	/// <summary>Blocked only while a boss bar is showing.</summary>
	public List<float[]> BossBars = new();

	public const float Strip = 260f, ChipTop = 104f, ChipWidth = 230f, ChipStep = 56f;

	/// <summary>Adds what one screen covers, given its size in canvas units. Matches Battle's HUD layout.</summary>
	public void Cover(Vector2 size, bool speedButtons)
	{
		float W = size.X, H = size.Y;
		float s = Mathf.Min(W / MapData.Width, H / MapData.Height);
		var origin = new Vector2((W - MapData.Width * s) / 2f, (H - MapData.Height * s) / 2f);
		float[] Map(float x, float y, float w, float h) => new[] { (x - origin.X) / s, (y - origin.Y) / s, w / s, h / s };

		Right = Mathf.Min(Right, (W - Strip - origin.X) / s);
		Blocked.Add(Map(20, 14, 620, 80));
		Blocked.Add(Map(20, ChipTop, ChipWidth, Net.MaxSeats * ChipStep));
		Blocked.Add(Map(24, H - 104, 416, 80));
		Blocked.Add(Map(24, H - 160, 470, 48));
		float speed = speedButtons ? 110f + 16f + 150f : 0f;
		if (speedButtons) Blocked.Add(Map(W - Strip - 14 - speed, 14, speed, 80));
		BossBars.Add(Map(660, 14, Mathf.Clamp(W - Strip - 30f - speed - 660f, 360f, 720f), 74));
	}
}

/// <summary>One message. Only the fields its kind needs are filled in.</summary>
public sealed class Msg
{
	public string K = "";
	public int Version, Seat, N, Have, Speed, WaitLeft;
	public long End, Tick;
	public ulong Hash;
	public float W, H;
	public bool Ready, Started;
	public string? Data, Build, Token, Name, Hero, Why, Game, Wait;
	public string[]? Mods, Tokens;
	public Setup? Setup;
	public List<Act>? Acts;
	public Act? Act;
}
