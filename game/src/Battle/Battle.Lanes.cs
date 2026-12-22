using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Maps with more than one track: which lane each bubble walks, which lanes are open, and what the
/// bugs need to know about the track when there is more than one of it. The lane rules are in
/// <see cref="LaneRule"/>; a map with a single track is simply a map with one lane.
/// </summary>
public partial class Battle
{
	MapView _mapView = null!;
	/// <summary>Lanes open at the last look, to tell when a new one opens. 0 until the first look.</summary>
	int _openCount;
	/// <summary>How many of each look of bubble have been shared out this round.</summary>
	readonly Dictionary<(BubbleKind, bool), int> _turns = new();

	/// <summary>The lanes open in the round being played, or the next one to send.</summary>
	List<Lane> OpenLanes => _map.OpenLanes(SkyRound);

	/// <summary>The open lanes with bubbles on them, or every open lane while the yard is empty.</summary>
	public List<Lane> LiveLanes()
	{
		var open = OpenLanes;
		var live = open.Where(l => _bubbles.Any(b => b.Lane == l)).ToList();
		return live.Count > 0 ? live : open;
	}

	// ------------------------------------------------------------ walking in

	/// <summary>Puts a bubble on a lane, as far along as it already is (at the entrance, for a new one).</summary>
	void Walk(Bubble b, Lane lane)
	{
		b.Lane = lane;
		b.Pos = lane.At(b.Dist);
		_bubbles.Add(b);
	}

	/// <summary>The lane a lone walker such as a boss takes.</summary>
	Lane LeadLane => _map.Rule == LaneRule.SplitRound ? _map.LaneOfRound(_wave) : _map.Lanes[0];

	/// <summary>Sends the round's next bubble in, shared between the lanes by the map's rule.</summary>
	void Send(Bubble b, int i)
	{
		Introduce(b);
		switch (_map.Rule)
		{
			case LaneRule.Copy:
				foreach (var lane in _map.OpenLanes(_wave))
					if (_map.Carries(lane, _wave, i)) Walk(b.Copy(), lane);
				break;
			case LaneRule.SplitBubble:
				// Each look takes its own turns, so no lane ends up with all the Mirages or all the Froth.
				var look = (b.Kind, b.Mirage);
				int turn = _turns.GetValueOrDefault(look);
				_turns[look] = turn + 1;
				var open = _map.OpenLanes(_wave);
				Walk(b, open[(turn + (int)b.Kind + (b.Mirage ? 1 : 0)) % open.Count]);
				break;
			default:
				Walk(b, LeadLane);
				break;
		}
	}

	// ------------------------------------------------------------ opening

	/// <summary>Keeps the map showing which lanes are open and where the round is headed, and announces a new one.</summary>
	void UpdateLanes()
	{
		_mapView.ShowRound(SkyRound);
		int open = OpenLanes.Count;
		if (_openCount > 0 && open > _openCount)
		{
			Message($"Track {open} is open! More of each round takes it until it gets them all.");
			_messageLeft = 4f;
		}
		_openCount = open;
	}

	/// <summary>What the sky label adds about the lanes: the round's way in, or a lane about to open.</summary>
	string LaneText(int round)
	{
		if (_map.Rule == LaneRule.SplitRound) return $"  ·  Track {_map.LaneOfRound(round).Index + 1}";
		var next = _map.Lanes.Find(l => l.Opens > round);
		if (next == null || next.Opens - round > 3) return "";
		int away = next.Opens - round;
		return $"  ·  Track {next.Index + 1} in {away} {(away == 1 ? "round" : "rounds")}";
	}

	// ------------------------------------------------------------ used by the bugs

	/// <summary>Points on the live lanes within reach, each with its lane and how far along it is.</summary>
	List<(Lane lane, float dist, Vector2 pos)> TrackHits(Vector2 at, float range)
	{
		var reach = new List<(Lane, float, Vector2)>();
		foreach (var lane in LiveLanes())
			for (float d = 0f; d < lane.Length; d += 30f)
			{
				var p = lane.At(d);
				if (p.DistanceTo(at) <= range) reach.Add((lane, d, p));
			}
		return reach;
	}

	/// <summary>Points along the track that lie within reach, spread evenly.</summary>
	public List<Vector2> TrackSpots(Vector2 at, float range, int count)
	{
		var reach = new List<Vector2>();
		// Where lanes cross or share a stretch, one point is enough.
		foreach (var (_, _, p) in TrackHits(at, range))
			if (!reach.Any(o => o.DistanceSquaredTo(p) < 400f)) reach.Add(p);
		if (reach.Count <= count) return reach;
		return Enumerable.Range(0, count).Select(i => reach[i * reach.Count / count]).ToList();
	}

	/// <summary>Queen Bee's helpers patrol the live lanes as if they were laid end to end.</summary>
	public float PatrolLength => LiveLanes().Sum(l => l.Length);

	public float PatrolOffset(Bubble b) => LiveLanes().TakeWhile(l => l != b.Lane).Sum(l => l.Length) + b.Dist;

	public Vector2 PointOnPatrol(float along)
	{
		var lanes = LiveLanes();
		foreach (var lane in lanes)
		{
			if (along <= lane.Length) return lane.At(along);
			along -= lane.Length;
		}
		return lanes[^1].At(lanes[^1].Length);
	}
}
