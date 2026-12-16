namespace Plans.Core.Engine;

/// <summary>Every registered plan version, looked up by id (ST-05 Req 4).</summary>
public interface IPlanCatalog
{
    /// <summary>
    /// The latest version of each served plan, ordered by id. New builds always use the latest (design doc §5.7).
    /// Served means released, or any registered plan when the catalog was built to show unreleased ones (CR-20).
    /// </summary>
    IReadOnlyList<IPlanGenerator> List();

    /// <summary>Every served plan (latest version), by position then id; announced plans are never listed (CR-17, CR-20, CR-24).</summary>
    IReadOnlyList<PlanIdentity> Listed();

    /// <summary>The latest version of plan <paramref name="id"/>; null when there is no such plan or it isn't served (CR-20).</summary>
    IPlanGenerator? Get(string id);

    /// <summary>One exact version; null when that plan or version isn't registered or isn't served (CR-20).</summary>
    IPlanGenerator? Get(string id, int version);
}
