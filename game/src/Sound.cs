using Godot;
using System.Collections.Generic;

namespace BubbleDefense;

public enum Sfx { Pop, ArmourClink, ButtonTap, BugPlace, BugUpgrade, BugSell, NotAllowed, RoundStart, RoundClear, LifeLost }

/// <summary>
/// Every sound effect in the game. An autoload, so that a sound still finishes when the screen changes.
/// Sound is only ever output: nothing here may change a match, which co-op phones have to play identically.
/// </summary>
public partial class Sound : Node
{
	/// <param name="Db">How loud, against the others. The files all peak at about the same level.</param>
	/// <param name="GapMs">Plays closer together than this share one sound.</param>
	/// <param name="Voices">How many can ring at once, so that one does not cut off the last.</param>
	/// <param name="Wobble">How far the pitch may stray, so a run of them does not sound like a machine.</param>
	record Clip(string File, float Db, ulong GapMs = 60, int Voices = 1, float Wobble = 0f);

	static readonly Dictionary<Sfx, Clip> Clips = new()
	{
		// A busy yard pops far more often than it can be heard without turning into a roar.
		[Sfx.Pop] = new("pop", -6f, 45, 6, 0.1f),
		[Sfx.ArmourClink] = new("armour_clink", -11f, 90, 3, 0.08f),
		[Sfx.ButtonTap] = new("button_tap", -9f, 40, 2),
		[Sfx.BugPlace] = new("bug_place", -5f, Voices: 2),
		[Sfx.BugUpgrade] = new("bug_upgrade", -6f, Voices: 2),
		[Sfx.BugSell] = new("bug_sell", -6f, Voices: 2),
		[Sfx.NotAllowed] = new("not_allowed", -8f, 250),
		[Sfx.RoundStart] = new("round_start", -10f, 1000),
		[Sfx.RoundClear] = new("round_clear", -7f, 1000),
		[Sfx.LifeLost] = new("life_lost", -4f, 250, 2),
	};

	sealed class Channel
	{
		public Clip Clip = null!;
		public AudioStreamPlayer[] Players = null!;
		public int Next;
		public ulong After;
	}

	static Sound? _one;
	readonly Dictionary<Sfx, Channel> _channels = new();
	/// <summary>The last frame in which something a button did made its own sound.</summary>
	ulong _actionFrame = ulong.MaxValue;

	public static void Play(Sfx sfx) => _one?.Start(sfx);

	/// <summary>
	/// The click of a button or tile. It waits for the end of the frame and stays quiet if the tap did
	/// something with a sound of its own.
	/// </summary>
	public static void Tap() => Callable.From(() =>
	{
		if (_one != null && _one._actionFrame != Engine.GetProcessFrames()) _one.Start(Sfx.ButtonTap);
	}).CallDeferred();

	public override void _Ready()
	{
		// The headless dev checks have no one to hear them, and would quit with sounds still playing.
		if (DisplayServer.GetName() == "headless") return;
		_one = this;
		foreach (var (sfx, clip) in Clips)
		{
			var stream = GD.Load<AudioStream>($"res://assets/audio/sfx/{clip.File}.wav");
			var channel = _channels[sfx] = new Channel { Clip = clip, Players = new AudioStreamPlayer[clip.Voices] };
			for (int i = 0; i < clip.Voices; i++)
				AddChild(channel.Players[i] = new AudioStreamPlayer { Stream = stream, VolumeDb = clip.Db });
		}
		// Every button in the game clicks, without each screen having to ask for it.
		GetTree().NodeAdded += node =>
		{
			if (node is BaseButton button) button.Pressed += Tap;
		};
	}

	void Start(Sfx sfx)
	{
		var channel = _channels[sfx];
		ulong now = Time.GetTicksMsec();
		if (sfx is Sfx.BugPlace or Sfx.BugUpgrade or Sfx.BugSell or Sfx.NotAllowed or Sfx.RoundStart)
			_actionFrame = Engine.GetProcessFrames();
		if (now < channel.After) return;
		channel.After = now + channel.Clip.GapMs;
		var player = channel.Players[channel.Next];
		channel.Next = (channel.Next + 1) % channel.Players.Length;
		if (channel.Clip.Wobble > 0f) player.PitchScale = 1f + (GD.Randf() * 2f - 1f) * channel.Clip.Wobble;
		player.Play();
	}
}
