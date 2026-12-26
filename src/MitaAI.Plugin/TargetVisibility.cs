namespace MitaAI.Plugin;

internal readonly record struct ProjectedPoint(float X, float Y, float Depth);
internal readonly record struct SpatialPoint(float X, float Y, float Z);

internal static class TargetVisibility
{
    internal static bool IntersectsViewport(IEnumerable<ProjectedPoint> points)
        => Overlaps(points, 0, 0, 1, 1);

    internal static bool ContainsAimPoint(IEnumerable<ProjectedPoint> points)
        => Overlaps(points, 0.5f, 0.5f, 0.5f, 0.5f);

    internal static bool WithinInteractionRange(float distance, float maximum)
        => float.IsFinite(distance) && float.IsFinite(maximum) && distance >= 0
            && maximum > 0 && distance <= maximum;

    internal static float AimPadding(float configured, bool retained)
    {
        float padding = float.IsFinite(configured) ? Math.Clamp(configured, 0, 0.3f) : 0.14f;
        return retained && padding > 0 ? padding + 0.08f : padding;
    }

    // A small near miss can count, but the visibility ray must still reach the original
    // bounds. Ending the ray on the padded box would let a thin wall disappear.
    internal static bool TryAimPoint(SpatialPoint origin, SpatialPoint direction, SpatialPoint min,
        SpatialPoint max, SpatialPoint? head, float padding, out SpatialPoint point, out bool direct)
    {
        point = default;
        direct = false;
        if (!float.IsFinite(padding) || padding < 0 || !IncludeHead(ref min, ref max, head)) return false;
        direct = TryAimDistance(origin, direction, min, max, out float t);
        if (!direct)
        {
            if (padding == 0 || !TryAimDistance(origin, direction,
                new(min.X - padding, min.Y - padding, min.Z - padding),
                new(max.X + padding, max.Y + padding, max.Z + padding), out t)) return false;
            float depth = ((min.X + max.X) * .5f - origin.X) * direction.X
                        + ((min.Y + max.Y) * .5f - origin.Y) * direction.Y
                        + ((min.Z + max.Z) * .5f - origin.Z) * direction.Z;
            if (depth <= 0) return false;
        }
        point = new(Math.Clamp(origin.X + t * direction.X, min.X, max.X),
            Math.Clamp(origin.Y + t * direction.Y, min.Y, max.Y),
            Math.Clamp(origin.Z + t * direction.Z, min.Z, max.Z));
        return Finite(point);
    }

    internal static bool TryAimDistanceNearHead(SpatialPoint origin, SpatialPoint direction,
        SpatialPoint min, SpatialPoint max, SpatialPoint? head, out float distance)
    {
        distance = 0;
        return IncludeHead(ref min, ref max, head) && TryAimDistance(origin, direction, min, max, out distance);
    }

    private static bool IncludeHead(ref SpatialPoint min, ref SpatialPoint max, SpatialPoint? head)
    {
        if (!Finite(min) || !Finite(max) || min.X > max.X || min.Y > max.Y || min.Z > max.Z) return false;
        if (head is SpatialPoint point)
        {
            if (!Finite(point)) return false;
            // Skinned-mesh culling bounds can omit the animated face during a close-up.
            const float radius = 0.22f;
            min = new SpatialPoint(Math.Min(min.X, point.X - radius), Math.Min(min.Y, point.Y - radius), Math.Min(min.Z, point.Z - radius));
            max = new SpatialPoint(Math.Max(max.X, point.X + radius), Math.Max(max.Y, point.Y + radius), Math.Max(max.Z, point.Z + radius));
        }
        return true;
    }

    internal static bool TryAimDistance(SpatialPoint origin, SpatialPoint direction, SpatialPoint min, SpatialPoint max, out float distance)
    {
        distance = 0;
        if (!Finite(origin) || !Finite(direction) || !Finite(min) || !Finite(max)
            || min.X > max.X || min.Y > max.Y || min.Z > max.Z
            || direction == new SpatialPoint(0, 0, 0)) return false;
        float entry = 0, exit = float.PositiveInfinity;
        if (!ClipAxis(origin.X, direction.X, min.X, max.X, ref entry, ref exit)
            || !ClipAxis(origin.Y, direction.Y, min.Y, max.Y, ref entry, ref exit)
            || !ClipAxis(origin.Z, direction.Z, min.Z, max.Z, ref entry, ref exit)) return false;
        distance = entry;
        return true;
    }

    private static bool Finite(SpatialPoint point) => float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    private static bool ClipAxis(float origin, float direction, float min, float max, ref float entry, ref float exit)
    {
        if (Math.Abs(direction) < 0.000001f) return origin >= min && origin <= max;
        float first = (min - origin) / direction, last = (max - origin) / direction;
        if (first > last) (first, last) = (last, first);
        entry = Math.Max(entry, first);
        exit = Math.Min(exit, last);
        return entry <= exit;
    }

    private static bool Overlaps(IEnumerable<ProjectedPoint> points, float left, float bottom, float right, float top)
    {
        float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
        bool inFront = false;
        foreach (var point in points)
        {
            if (!float.IsFinite(point.X) || !float.IsFinite(point.Y) || !float.IsFinite(point.Depth)
                || point.Depth <= 0) continue;
            inFront = true;
            minX = Math.Min(minX, point.X);
            maxX = Math.Max(maxX, point.X);
            minY = Math.Min(minY, point.Y);
            maxY = Math.Max(maxY, point.Y);
        }
        return inFront && maxX >= left && minX <= right && maxY >= bottom && minY <= top;
    }
}
