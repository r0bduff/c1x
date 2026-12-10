namespace Plans.Core.Results;

/// <summary>
/// The box that just holds a set of parts (CR-11): its minimum corner and its size, in world
/// inches. See <see cref="PlanResult.Extent"/>.
/// </summary>
public readonly record struct PlanExtent(Vec3 Min, Vec3 Size)
{
    /// <summary>The corner opposite <see cref="Min"/>.</summary>
    public Vec3 Max => new(Min.X + Size.X, Min.Y + Size.Y, Min.Z + Size.Z);

    /// <summary>The smallest box holding every box in <paramref name="boxes"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="boxes"/> is empty.</exception>
    internal static PlanExtent Union(IEnumerable<PlanExtent> boxes)
    {
        var any = false;
        decimal minX = 0m, minY = 0m, minZ = 0m, maxX = 0m, maxY = 0m, maxZ = 0m;
        foreach (var box in boxes)
        {
            var max = box.Max;
            if (!any)
            {
                (minX, minY, minZ) = (box.Min.X, box.Min.Y, box.Min.Z);
                (maxX, maxY, maxZ) = (max.X, max.Y, max.Z);
                any = true;
                continue;
            }

            minX = Math.Min(minX, box.Min.X);
            minY = Math.Min(minY, box.Min.Y);
            minZ = Math.Min(minZ, box.Min.Z);
            maxX = Math.Max(maxX, max.X);
            maxY = Math.Max(maxY, max.Y);
            maxZ = Math.Max(maxZ, max.Z);
        }

        if (!any)
        {
            throw new ArgumentException("There is nothing to take the union of.", nameof(boxes));
        }

        return new PlanExtent(new Vec3(minX, minY, minZ), new Vec3(maxX - minX, maxY - minY, maxZ - minZ));
    }
}
