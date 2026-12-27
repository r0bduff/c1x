using Plans.Core.Engine;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// <c>tote-wall@2</c>: the same rack as version 1, to the last cut and screw, with its steps split so each is one job
/// and each step describing its picture (TW-D40, PE-D40; see <see cref="ToteWallPictureSteps"/>). Version 1 stays for
/// builds saved on it.
/// </summary>
public sealed class ToteWallV2 : ToteWallV1
{
    public override PlanIdentity Identity { get; } = new ToteWallV1().Identity with { Version = 2, PicturesFrom = 2 };
}
