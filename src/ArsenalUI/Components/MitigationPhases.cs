using System.Runtime.CompilerServices;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // Plans converted from phase times to pull times, by the plugin's mechanics list; weak, so a
    // list the plugin drops is dropped here too.
    private readonly ConditionalWeakTable<IReadOnlyList<MitMechanic>, MitConverted> mitConverted = [];

    // The pull time each phase starts at while a timeline with phase times is drawn.
    private float[] mitPhaseStarts = [];
    private int mitPhaseCount;

    /// <summary>A time on the axis as the plan counts it: from its phase's start when the plan does so.</summary>
    private float LocalTime(float pullTime)
    {
        for (var p = mitPhaseCount - 1; p >= 0; p--)
        {
            if (pullTime >= mitPhaseStarts[p] - 0.01f)
            {
                return pullTime - mitPhaseStarts[p];
            }
        }

        return pullTime;
    }

    // The most ticks a timeline draws: every ten seconds over more than two hours.
    private const int MitMaxTicks = 1024;

    /// <summary>
    /// The ticks of the time axis, every ten seconds, every third one labelled. With phase times
    /// they restart at each phase's start, so its labels read 0:00, 0:30 from there; before the
    /// first phase, and without phase times, they run from the pull. Returns how many there are.
    /// </summary>
    private int MitTicks(float start, float end, Span<float> times, Span<bool> majors)
    {
        var n = 0;
        var firstPhase = mitPhaseCount > 0 ? mitPhaseStarts[0] : float.MaxValue;
        for (var s = start; s <= end && s < firstPhase - 0.01f && n < times.Length; s += 10f)
        {
            times[n] = s;
            majors[n++] = ((int)MathF.Round(s) % 30) == 0;
        }

        for (var p = 0; p < mitPhaseCount; p++)
        {
            var from = mitPhaseStarts[p];
            var to = p + 1 < mitPhaseCount ? mitPhaseStarts[p + 1] - 0.01f : end + 0.01f;
            for (var k = 0; from + (k * 10f) < to && n < times.Length; k++)
            {
                times[n] = from + (k * 10f);
                majors[n++] = k % 3 == 0;
            }
        }

        return n;
    }

    /// <summary>
    /// The plan with every time counted from the pull: each phase starts where it says, or after the
    /// one before by that phase's length, or after its last entry and ten seconds.
    /// </summary>
    private MitConverted ToPullTimes(IReadOnlyList<MitMechanic> mechanics, IReadOnlyList<MitLane> lanes, IReadOnlyList<MitPhase> phases)
    {
        if (mitConverted.TryGetValue(mechanics, out var cached) && ReferenceEquals(cached.SourceLanes, lanes) && ReferenceEquals(cached.SourcePhases, phases))
        {
            return cached;
        }

        var count = phases.Count;
        var last = new float[count];
        for (var m = 0; m < mechanics.Count; m++)
        {
            var p = Math.Clamp(mechanics[m].Phase, 0, count - 1);
            last[p] = MathF.Max(last[p], mechanics[m].Time);
        }

        for (var l = 0; l < lanes.Count; l++)
        {
            for (var a = 0; a < lanes[l].Actions.Count; a++)
            {
                var action = lanes[l].Actions[a];
                var p = Math.Clamp(action.Phase, 0, count - 1);
                last[p] = MathF.Max(last[p], action.Time + action.Duration);
            }
        }

        var starts = new float[count];
        var converted = new MitPhase[count];
        for (var p = 0; p < count; p++)
        {
            var before = p == 0 ? 0f : starts[p - 1] + (phases[p - 1].Length > 0f ? phases[p - 1].Length : last[p - 1] + 10f);
            starts[p] = p == 0 ? phases[0].Start : phases[p].Start > starts[p - 1] ? phases[p].Start : before;
            converted[p] = phases[p] with { Start = starts[p] };
        }

        var pullMechanics = new MitMechanic[mechanics.Count];
        for (var m = 0; m < mechanics.Count; m++)
        {
            pullMechanics[m] = mechanics[m] with { Time = mechanics[m].Time + starts[Math.Clamp(mechanics[m].Phase, 0, count - 1)] };
        }

        var pullLanes = new MitLane[lanes.Count];
        for (var l = 0; l < lanes.Count; l++)
        {
            var actions = new MitAction[lanes[l].Actions.Count];
            for (var a = 0; a < actions.Length; a++)
            {
                var action = lanes[l].Actions[a];
                actions[a] = action with { Time = action.Time + starts[Math.Clamp(action.Phase, 0, count - 1)] };
            }

            pullLanes[l] = lanes[l] with { Actions = actions };
        }

        var lastPhase = count - 1;
        var end = starts[lastPhase] + (phases[lastPhase].Length > 0f ? phases[lastPhase].Length : last[lastPhase] + 10f);
        var result = new MitConverted(lanes, phases, pullMechanics, pullLanes, converted, starts, end);
        mitConverted.AddOrUpdate(mechanics, result);
        return result;
    }

    private sealed record MitConverted(
        IReadOnlyList<MitLane> SourceLanes,
        IReadOnlyList<MitPhase> SourcePhases,
        MitMechanic[] Mechanics,
        MitLane[] Lanes,
        MitPhase[] Phases,
        float[] Starts,
        float End);
}
