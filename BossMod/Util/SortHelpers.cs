namespace BossMod;

public static class SortHelpers
{
    private static readonly ActorIDComparer actorIDComparer = new();
    private static readonly ActorSlotIDComparer actorSlotIDComparer = new();
    private static readonly AOEActorIDComparer aoeActorIDComparer = new();
    private static readonly AOEActivationComparer aOEActivationComparer = new();
    private static readonly KnockbackActivationComparer knockbackActivationComparer = new();
    private static readonly EyeActivationComparer eyeActivationComparer = new();
    private static readonly ForbiddenZonesActivationComparer forbiddenZonesActivationComparer = new();
    private static readonly ForbiddenDirectionActivationComparer forbiddenDirectionActivationComparer = new();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortAOEsByActorID(List<Components.GenericAOEs.AOEInstance> list) => RefSort.Sort(CollectionsMarshal.AsSpan(list), aoeActorIDComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortActorsByID(List<Actor> list) => RefSort.Sort(CollectionsMarshal.AsSpan(list), actorIDComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortActorsSlotByID(List<(int, Actor)> list) => RefSort.Sort(CollectionsMarshal.AsSpan(list), actorSlotIDComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortAOEsByActorIDDescending(List<Components.GenericAOEs.AOEInstance> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), new ReverseComparer<AOEActorIDComparer, Components.GenericAOEs.AOEInstance>(aoeActorIDComparer));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortActorsByIDDescending(List<Actor> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), new ReverseComparer<ActorIDComparer, Actor>(actorIDComparer));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortAOEByActivation(List<Components.GenericAOEs.AOEInstance> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), aOEActivationComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortEyesByActivation(List<Components.GenericGaze.Eye> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), eyeActivationComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortKnockbacksByActivation(List<Components.GenericKnockback.Knockback> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), knockbackActivationComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortForbiddenZonesByActivation(List<(ShapeDistance, DateTime, ulong)> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), forbiddenZonesActivationComparer);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SortForbiddenDirectionsByActivation(List<(Angle, Angle, DateTime)> list)
        => RefSort.Sort(CollectionsMarshal.AsSpan(list), forbiddenDirectionActivationComparer);

    private readonly struct ActorIDComparer : IRefComparer<Actor>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref Actor a, ref Actor b) => a.InstanceID.CompareTo(b.InstanceID);
    }

    private readonly struct ActorSlotIDComparer : IRefComparer<(int, Actor)>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref (int, Actor) a, ref (int, Actor) b) => a.Item2.InstanceID.CompareTo(b.Item2.InstanceID);
    }

    private readonly struct AOEActorIDComparer : IRefComparer<Components.GenericAOEs.AOEInstance>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref Components.GenericAOEs.AOEInstance a, ref Components.GenericAOEs.AOEInstance b) => a.ActorID.CompareTo(b.ActorID);
    }

    private readonly struct AOEActivationComparer : IRefComparer<Components.GenericAOEs.AOEInstance>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref Components.GenericAOEs.AOEInstance a, ref Components.GenericAOEs.AOEInstance b) => a.Activation.CompareTo(b.Activation);
    }

    private readonly struct KnockbackActivationComparer : IRefComparer<Components.GenericKnockback.Knockback>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref Components.GenericKnockback.Knockback a, ref Components.GenericKnockback.Knockback b) => a.Activation.CompareTo(b.Activation);
    }

    private readonly struct EyeActivationComparer : IRefComparer<Components.GenericGaze.Eye>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref Components.GenericGaze.Eye a, ref Components.GenericGaze.Eye b) => a.Activation.CompareTo(b.Activation);
    }

    private readonly struct ForbiddenZonesActivationComparer : IRefComparer<(ShapeDistance, DateTime, ulong)>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref (ShapeDistance, DateTime, ulong) a, ref (ShapeDistance, DateTime, ulong) b) => a.Item2.CompareTo(b.Item2);
    }

    private readonly struct ForbiddenDirectionActivationComparer : IRefComparer<(Angle, Angle, DateTime)>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Compare(ref (Angle, Angle, DateTime) a, ref (Angle, Angle, DateTime) b) => a.Item3.CompareTo(b.Item3);
    }
}

public interface IRefComparer<T>
{
    int Compare(ref T a, ref T b);
}

public readonly struct ReverseComparer<TComparer, T>(TComparer comparer) : IRefComparer<T>
    where TComparer : struct, IRefComparer<T>
{
    private readonly TComparer _comparer = comparer;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Compare(ref T a, ref T b) => _comparer.Compare(ref b, ref a);
}

public static class RefSort
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Sort<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : struct, IRefComparer<T>
    {
        if (span.Length <= 1)
        {
            return;
        }
        IntroSort(span, 0, span.Length - 1, 2 * BitOperations.Log2((uint)span.Length), comparer);
    }

    private static void IntroSort<T, TComparer>(Span<T> span, int left, int right, int depthLimit, TComparer comparer) where TComparer : struct, IRefComparer<T>
    {
        while (left < right)
        {
            var size = right - left + 1;
            if (size <= 16)
            {
                InsertionSort(span, left, right, comparer);
                return;
            }

            if (depthLimit == 0)
            {
                HeapSort(span.Slice(left, size), comparer);
                return;
            }
            --depthLimit;

            var mid = left + ((right - left) >> 1);
            if (comparer.Compare(ref span[mid], ref span[left]) < 0)
            {
                Swap(ref span[mid], ref span[left]);
            }
            if (comparer.Compare(ref span[right], ref span[left]) < 0)
            {
                Swap(ref span[right], ref span[left]);
            }
            if (comparer.Compare(ref span[right], ref span[mid]) < 0)
            {
                Swap(ref span[right], ref span[mid]);
            }

            var pivot = span[mid];
            var lt = left;
            var i = left;
            var gt = right;
            while (i <= gt)
            {
                var cmp = comparer.Compare(ref span[i], ref pivot);
                if (cmp < 0)
                {
                    if (lt != i)
                    {
                        Swap(ref span[lt], ref span[i]);
                    }
                    ++lt;
                    ++i;
                }
                else if (cmp > 0)
                {
                    if (i != gt)
                    {
                        Swap(ref span[i], ref span[gt]);
                    }
                    --gt;
                }
                else
                {
                    ++i;
                }
            }

            if (lt - left < right - gt)
            {
                if (left < lt - 1)
                {
                    IntroSort(span, left, lt - 1, depthLimit, comparer);
                }
                left = gt + 1;
            }
            else
            {
                if (gt + 1 < right)
                {
                    IntroSort(span, gt + 1, right, depthLimit, comparer);
                }
                right = lt - 1;
            }
        }
    }

    private static void InsertionSort<T, TComparer>(Span<T> span, int left, int right, TComparer comparer) where TComparer : struct, IRefComparer<T>
    {
        for (var i = left + 1; i <= right; ++i)
        {
            var key = span[i];
            var j = i - 1;
            while (j >= left && comparer.Compare(ref span[j], ref key) > 0)
            {
                span[j + 1] = span[j];
                --j;
            }
            span[j + 1] = key;
        }
    }

    private static void HeapSort<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : struct, IRefComparer<T>
    {
        var n = span.Length;
        for (var i = (n >> 1) - 1; i >= 0; --i)
        {
            SiftDown(span, i, n, comparer);
        }
        for (var i = n - 1; i > 0; --i)
        {
            Swap(ref span[0], ref span[i]);
            SiftDown(span, 0, i, comparer);
        }
    }

    private static void SiftDown<T, TComparer>(Span<T> span, int i, int n, TComparer comparer) where TComparer : struct, IRefComparer<T>
    {
        var val = span[i];
        while (true)
        {
            var child = (i << 1) + 1;
            if (child >= n)
            {
                break;
            }
            if (child + 1 < n && comparer.Compare(ref span[child + 1], ref span[child]) > 0)
            {
                ++child;
            }
            if (comparer.Compare(ref span[child], ref val) <= 0)
            {
                break;
            }
            span[i] = span[child];
            i = child;
        }
        span[i] = val;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Swap<T>(ref T a, ref T b) => (b, a) = (a, b);
}
