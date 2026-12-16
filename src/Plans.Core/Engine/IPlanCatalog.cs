namespace Plans.Core.Engine;

/// <summary>Every registered plan version, looked up by id (ST-05 Req 4).</summary>
public interface IPlanCatalog
{
    /// <summary>The latest version of each plan, ordered by id. New builds always use the latest (design doc §5.7).</summary>
    IReadOnlyList<IPlanGenerator> List();

    /// <summary>Every live plan (latest version), by position then id; announced plans are not listed (CR-17, CR-24).</summary>
    IReadOnlyList<PlanIdentity> Listed();

    /// <summary>The latest version of plan <paramref name="id"/>; null when there is no such plan.</summary>
    IPlanGenerator? Get(string id);

    /// <summary>One exact version; null when that plan or that version isn't registered.</summary>
    IPlanGenerator? Get(string id, int version);
}
