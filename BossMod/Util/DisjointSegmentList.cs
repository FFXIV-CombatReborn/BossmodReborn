namespace BossMod;

// list of disjoint segments (defined by min/max values)
public sealed class DisjointSegmentList
{
    public readonly List<(float Min, float Max)> Segments = [];

    public (float Min, float Max) this[Index index] => Segments[index];
    public int Count => Segments.Count;

    public void Add(float min, float max)
    {
        var (index, count) = Intersect(min, max);
        if (count == 0)
        {
            // new segment is disjoint with any existing ones, just insert
            Segments.Insert(index, (min, max));
        }
        else
        {
            // merge new and all intersecting into first
            ref var seg = ref Segments.Ref(index);
            seg.Min = Math.Min(min, seg.Min);
            seg.Max = Math.Max(max, Segments[index + count - 1].Max);

            // remove any other intersecting ones
            Segments.RemoveRange(index + 1, count - 1);
        }
    }

    public void Clear() => Segments.Clear();

    public bool Contains(float x)
    {
        var segs = CollectionsMarshal.AsSpan(Segments);
        for (var i = 0; i < segs.Length; ++i)
        {
            ref readonly var s = ref segs[i];
            if (s.Max >= x)
            {
                return s.Min <= x;
            }
        }
        return false;
    }

    // if there is intersection - return index of the first intersecting segment and number of subsequent intersecting segments (touching by endpoint is considered an intersection)
    // otherwise - return index of the first segment greater than range (i.e. insertion point) and 0
    public (int first, int count) Intersect(float min, float max)
    {
        var segs = CollectionsMarshal.AsSpan(Segments);
        var len = segs.Length;
        var index = -1;
        for (var i = 0; i < len; ++i)
        {
            if (segs[i].Max >= min)
            {
                index = i;
                break;
            }
        }
        if (index < 0)
        {
            return (len, 0);
        }

        if (max < segs[index].Min)
        {
            return (index, 0);
        }

        var last = index + 1;
        while (last < len && segs[last].Min <= max)
        {
            ++last;
        }

        return (index, last - index);
    }
}
