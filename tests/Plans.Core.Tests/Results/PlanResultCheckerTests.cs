using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;
using static Plans.Core.Tests.Results.SampleResults;

namespace Plans.Core.Tests.Results;

/// <summary>PlanResultChecker (ST-03 Req 2, AC3–AC5; CR-A AC4; CR-B; CR-C).</summary>
public class PlanResultCheckerTests
{
    private static void AssertOnlyProblem(CheckRule rule, PlanResult result)
    {
        var problems = PlanResultChecker.Check(result);
        var problem = Assert.Single(problems);
        Assert.Equal(rule, problem.Rule);
        Assert.False(string.IsNullOrWhiteSpace(problem.Message));
    }

    // ---- ST-03.AC3 -------------------------------------------------------------------------

    [Fact]
    public void ST03_AC3_ValidMixedResultPasses()
    {
        var result = Valid();

        // The sample really contains what AC3 asks for.
        Assert.Contains(result.Parts, p => p.Appearance == Appearance.Lumber);
        var sheet = Assert.Single(result.Parts, p => p.Appearance == Appearance.Sheet);
        Assert.Contains(sheet.Cuts, c => c is Hole);
        Assert.Contains(sheet.Cuts, c => c is Slot);
        Assert.Contains(sheet.Cuts, c => c is Clip);
        Assert.Equal(3, result.Parts.Count(p => p.Group == "drill-1"));

        Assert.Empty(PlanResultChecker.Check(result));
    }

    // ---- ST-03.AC4: one test per rule 2.1–2.6, each breaking only that rule ------------------

    [Fact]
    public void ST03_AC4_Rule21_DuplicatePartIds()
    {
        var result = Valid().WithPart("upright-1-back", p => p with { Id = "upright-0-back" });

        AssertOnlyProblem(CheckRule.UniquePartIds, result);
    }

    [Theory]
    [InlineData(Length, 0)]
    [InlineData(Width, 0)]
    [InlineData(Thickness, 0)]
    [InlineData(Thickness, -1)]
    public void ST03_AC4_Rule22_DimensionNotPositive(PartDimension dimension, int value)
    {
        // The brace is the only X-01, so changing it can't break part numbering.
        var result = Valid().WithPart("brace-1", p => dimension switch
        {
            Length => p with { Length = value },
            Width => p with { Width = value },
            _ => p with { Thickness = value },
        });

        AssertOnlyProblem(CheckRule.PositiveDimensions, result);
    }

    [Fact]
    public void ST03_AC4_Rule23_SameNumberDifferentLength()
    {
        var result = Valid().WithPart("upright-1-back", p => p with { Length = 80m });

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Theory]
    [InlineData("stock")]
    [InlineData("role")]
    public void ST03_AC4_Rule23_SameNumberDifferentStockOrRole(string field)
    {
        var result = Valid().WithPart("upright-1-back", p => field == "stock"
            ? p with { Stock = "2x4-treated" }
            : p with { Role = PartRole.Reference });

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void ST03_AC4_Rule23_IdenticalPartsWithDifferentNumbers()
    {
        var result = Valid()
            .WithPart("upright-1-back", p => p with { PartNumber = "U-02" })
            .WithStep(1, s => s with { PartNumbers = [.. s.PartNumbers, "U-02"] });

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void ST03_AC4_Rule24_PartStepDoesNotExist()
    {
        // upright-0-back stays in step 1, so step 1's U-01 entry is still right (no 2.7 problem).
        var result = Valid().WithPart("upright-1-back", p => p with { Step = 9 });

        AssertOnlyProblem(CheckRule.StepReferences, result);
    }

    [Fact]
    public void ST03_AC4_Rule24_StepListsAPartNumberThatDoesNotExist()
    {
        // ST-03 "Verified when" 3.
        var result = Valid().WithStep(2, s => s with { PartNumbers = [.. s.PartNumbers, "Z-99"] });

        AssertOnlyProblem(CheckRule.StepReferences, result);
    }

    [Theory]
    [InlineData(4)]  // 1, 2, 4: a gap
    [InlineData(2)]  // 1, 2, 2: a duplicate
    [InlineData(0)]  // 1, 2, 0: out of order, not 1-based
    public void ST03_AC4_Rule24_StepsNotNumberedOneToN(int lastNumber)
    {
        var valid = Valid();
        var result = valid with
        {
            Steps = valid.Steps.Select(s => s.Number == 3 ? s with { Number = lastNumber } : s).ToList(),
            Parts = valid.Parts.Select(p => p.Step == 3 ? p with { Step = lastNumber } : p).ToList(),
        };

        AssertOnlyProblem(CheckRule.StepReferences, result);
    }

    public static TheoryData<Cut> CutsOutsideTheFace => new()
    {
        // Face is 21 1/4 (u) × 10 (v).
        new Hole(21m, 5m, 1.5m),                         // past u max
        new Hole(14m, 0.5m, 1.5m),                       // past v min
        new Hole(14m, 5m, 0m),                           // no diameter
        new Slot(SlotEdge.UMin, 9.5m, 1.75m, 6m),        // side past v max (9.5 + 7/8)
        new Slot(SlotEdge.UMin, 5m, 1.75m, 22m),         // longer than the face across the edge
        new Slot(SlotEdge.VMax, 10m, 1.75m, 0.5m),       // shorter than its own round end
        new Slot(SlotEdge.VMax, 10m, 0m, 3m),            // no width
        new Clip(ClipCorner.UMaxVMax, 22m, 5m),          // DU larger than the face
        new Clip(ClipCorner.UMinVMin, 2m, 10.5m),        // DV larger than the face
        new Clip(ClipCorner.UMinVMin, 0m, 2m),           // nothing cut
    };

    [Theory]
    [MemberData(nameof(CutsOutsideTheFace))]
    public void ST03_AC4_Rule25_CutOutsideTheFace(Cut cut)
    {
        var result = Valid().WithPart("side-left", p => p with { Cuts = [cut] });

        AssertOnlyProblem(CheckRule.CutsWithinFace, result);
    }

    [Fact]
    public void ST03_AC4_Rule25_NegativeClipDistanceIsReportedAsOutsideTheFace()
    {
        var result = Valid().WithPart("side-left", p => p with { Cuts = [new Clip(ClipCorner.UMinVMin, -1m, 2m)] });

        var problem = Assert.Single(PlanResultChecker.Check(result));
        Assert.Equal(CheckRule.CutsWithinFace, problem.Rule);
        Assert.Contains("negative", problem.Message);
    }

    public static TheoryData<Cut> CutsJustInsideTheFace => new()
    {
        new Hole(0.75m, 9.25m, 1.5m),                     // touching two edges
        new Slot(SlotEdge.VMin, 0.875m, 1.75m, 10m),      // full depth, side on the u-min edge
        new Slot(SlotEdge.UMax, 5m, 1.75m, 0.875m),       // just its round end
        new Clip(ClipCorner.UMinVMax, 21.25m, 10m),       // full face (an angled end)
    };

    [Theory]
    [MemberData(nameof(CutsJustInsideTheFace))]
    public void CRC_Rule25_CutsUpToTheEdgePass(Cut cut)
    {
        var result = Valid().WithPart("side-left", p => p with { Cuts = [cut] });

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void ST03_AC4_Rule26_CutPartBelowTheFloor()
    {
        var result = Valid().WithPart("rail-b0-r1-L", p => p with { Min = p.Min with { Y = -1m, Z = 10m } });   // clear of the stringer

        AssertOnlyProblem(CheckRule.AboveFloor, result);
    }

    // ---- ST-03.AC5 and "Verified when" 2: identity includes cuts ----------------------------

    [Fact]
    public void ST03_AC5_SameBlankDifferentCutsSameNumberFails()
    {
        var twinWithoutHole = Panel("side-right", "K-01", PanelCuts().Where(c => c is not Hole));
        var result = Valid().WithParts(twinWithoutHole);

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void ST03_VerifiedWhen2_TwinWithoutTheHoleGetsItsOwnNumber()
    {
        var twinWithoutHole = Panel("side-right", "K-02", PanelCuts().Where(c => c is not Hole));
        var result = Valid()
            .WithParts(twinWithoutHole)
            .WithStep(2, s => s with { PartNumbers = [.. s.PartNumbers, "K-02"] });

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void ST03_AC5_EqualCutsInSeparateListsAreTheSamePart()
    {
        // Records compare lists by reference; the checker must compare cuts element by element.
        // PanelCuts() builds new cut objects in a new array for each panel.
        var twin = Panel("side-right", "K-01", PanelCuts());
        var result = Valid().WithParts(twin);

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void ST03_AC5_CutOrderDoesNotMatter()
    {
        var twin = Panel("side-right", "K-01", PanelCuts().Reverse());
        var result = Valid().WithParts(twin);

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void ST03_AC5_SameCutsDifferentNumbersFail()
    {
        var twin = Panel("side-right", "K-02", PanelCuts());
        var result = Valid()
            .WithParts(twin)
            .WithStep(2, s => s with { PartNumbers = [.. s.PartNumbers, "K-02"] });

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    // ---- CR-A: turned parts ----------------------------------------------------------------

    private static PlanResult OnlyThe(Part part) => new()
    {
        Parts = [part],
        Steps = [Step(1, [part.PartNumber], [])],
    };

    [Fact]
    public void CRA_AC4_TurnedPartLowestCornerBelowTheFloorFails()
    {
        var brace = Brace(minY: -0.5m);

        AssertOnlyProblem(CheckRule.AboveFloor, OnlyThe(brace));
    }

    [Fact]
    public void CRA_AC4_ClippingTheLowCornerMakesItPass()
    {
        // Lowest remaining points: (u 1.5, v 0) at Y 0.4 and (u 0, v 2) at Y 1.1.
        var brace = Brace(minY: -0.5m) with { Cuts = [new Clip(ClipCorner.UMinVMin, 1.5m, 2m)] };

        Assert.Empty(PlanResultChecker.Check(OnlyThe(brace)));
    }

    [Fact]
    public void CRA_AC4_NegativeRiseLowCornerIsTheOtherEnd()
    {
        // Rise −3: the board runs down to the right, so its (u max, v min) corner is lowest.
        var brace = Brace(minY: -0.5m) with { Rotation = new InPlaneRotation(4m, -3m) };
        Assert.Single(PlanResultChecker.Check(OnlyThe(brace)));

        var clippedWrongEnd = brace with { Cuts = [new Clip(ClipCorner.UMinVMin, 1.5m, 2m)] };
        AssertOnlyProblem(CheckRule.AboveFloor, OnlyThe(clippedWrongEnd));

        var clippedLowEnd = brace with { Cuts = [new Clip(ClipCorner.UMaxVMin, 1.5m, 2m)] };
        Assert.Empty(PlanResultChecker.Check(OnlyThe(clippedLowEnd)));
    }

    [Fact]
    public void CRA_Rule26_PaperTestBraceWithPlumbEndsSitsOnTheFloor()
    {
        // Paper test §5.5: 124 1/2 brace across a 91 1/2 × 84 1/2 section, behind the frame.
        // Its centre is (A/2, H/2, −3/4); the lowest finished corner is at Y = 0 (to ~1e-26").
        var brace = new Part
        {
            Id = "brace-1",
            PartNumber = "X-01",
            Name = "Back brace",
            Role = PartRole.Cut,
            Stock = "2x4",
            Length = 124.5m,
            Width = 3.5m,
            Thickness = 1.5m,
            Orientation = FlatInXY,
            Rotation = new InPlaneRotation(11687.5m, 10200m),
            Min = new Vec3(0m, 0m, 0m), // replaced below from the centre
            Cuts = [new Clip(ClipCorner.UMinVMax, 3.0625m, 3.5m), new Clip(ClipCorner.UMaxVMin, 3.0625m, 3.5m)],
            Appearance = Appearance.Lumber,
            Assemble = AssembleStyle.Drop,
            Step = 1,
        };
        var size = brace.Size;
        brace = brace with { Min = new Vec3(45.75m - size.X / 2, 42.25m - size.Y / 2, -0.75m - size.Z / 2) };

        Assert.Equal(-2.30m, Math.Round(brace.Min.X, 2));
        Assert.Empty(PlanResultChecker.Check(OnlyThe(brace)));

        // A hair lower than the tolerance and it fails.
        var lowered = brace with { Min = brace.Min with { Y = brace.Min.Y - 1e-18m } };
        AssertOnlyProblem(CheckRule.AboveFloor, OnlyThe(lowered));
    }

    [Fact]
    public void CRA_Rule26_TurnedFlatPartUsesItsMinY()
    {
        // Thickness along Y: turned in the X–Z plane, so it never dips below Min.Y.
        var flat = Brace() with { Orientation = new Orientation(Length, Thickness, Width), Min = new Vec3(0m, 0m, 0m) };
        Assert.Empty(PlanResultChecker.Check(OnlyThe(flat)));

        AssertOnlyProblem(CheckRule.AboveFloor, OnlyThe(flat with { Min = new Vec3(0m, -0.25m, 0m) }));
    }

    [Fact]
    public void CRA_Rule26_TurnedAboutXUsesTheUAxisForHeight()
    {
        // Thickness along X: face (Y, Z), so u = Y and v = Z. Turning u toward +Z puts the
        // (u 0, v max) corner lowest, at Min.Y.
        var turned = Brace() with { Orientation = new Orientation(Thickness, Length, Width), Min = new Vec3(0m, 0m, 0m) };
        Assert.Empty(PlanResultChecker.Check(OnlyThe(turned)));

        AssertOnlyProblem(CheckRule.AboveFloor, OnlyThe(turned with { Min = new Vec3(0m, -0.1m, 0m) }));
    }

    [Fact]
    public void CRA_RotationIsNotPartOfIdentity()
    {
        var notTurned = Brace() with { Id = "brace-2", Rotation = null, Min = new Vec3(150m, 0m, -1.5m) };
        var result = Valid().WithParts(notTurned);

        Assert.Empty(PlanResultChecker.Check(result));
    }

    // ---- CR-B: reference groups ------------------------------------------------------------

    [Fact]
    public void CRB_SixThreeBoxDrillsPassAndCountAsSix()
    {
        var result = new PlanResult
        {
            Parts = Enumerable.Range(1, 6).SelectMany(k => Drill(k)).ToList(),
            Steps = [Step(1, ["T-01"], [])],
        };
        result = result with { Parts = result.Parts.Select(p => p with { Step = 1 }).ToList() };

        Assert.Equal(18, result.Parts.Count);
        Assert.Empty(PlanResultChecker.Check(result));
        Assert.Equal(6, result.QuantityOf("T-01"));
    }

    [Fact]
    public void CRB_GroupMissingItsBatteryFails()
    {
        var result = new PlanResult
        {
            Parts = Enumerable.Range(1, 6).SelectMany(k => Drill(k)).Where(p => p.Id != "drill-4-battery").ToList(),
            Steps = [Step(1, [], []), Step(2, [], []), Step(3, ["T-01"], [])],
        };

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void CRB_GroupBoxesComparedInOutputOrder()
    {
        var drill = Drill(2);
        var reordered = Valid() with
        {
            Parts = Valid().Parts.Where(p => p.Group != "drill-2").Concat([drill[1], drill[0], drill[2]]).ToList(),
        };

        AssertOnlyProblem(CheckRule.PartNumberIdentity, reordered);
    }

    [Fact]
    public void CRB_IdenticalGroupsWithDifferentNumbersFail()
    {
        var result = Valid()
            .WithParts(Drill(3).Select(p => p with { PartNumber = "T-02" }).ToArray())
            .WithStep(3, s => s with { PartNumbers = [.. s.PartNumbers, "T-02"] });

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void CRB_GroupOnACutPartFails()
    {
        var result = Valid().WithPart("brace-1", p => p with { Group = "brace" });

        AssertOnlyProblem(CheckRule.GroupConsistency, result);
    }

    [Fact]
    public void CRB_GroupMembersMustShareStock()
    {
        var result = Valid().WithPart("drill-2-battery", p => p with { Stock = "battery" });

        AssertOnlyProblem(CheckRule.GroupConsistency, result);
    }

    [Fact]
    public void CRB_GroupMembersMustSharePartNumberAndStep()
    {
        var differentNumber = Valid()
            .WithPart("drill-2-battery", p => p with { PartNumber = "T-09" })
            .WithStep(3, s => s with { PartNumbers = [.. s.PartNumbers, "T-09"] });
        AssertOnlyProblem(CheckRule.GroupConsistency, differentNumber);

        var differentStep = Valid()
            .WithPart("drill-2-battery", p => p with { Step = 2 })
            .WithStep(2, s => s with { PartNumbers = [.. s.PartNumbers, "T-01"] });
        AssertOnlyProblem(CheckRule.GroupConsistency, differentStep);
    }

    [Fact]
    public void CRB_GroupedAndUngroupedPartsCannotShareANumber()
    {
        var loose = DrillBox("loose-head", "x", 6.5m, 2.5m, 2.75m, new Vec3(200m, 8m, 0m), Appearance.ReferenceBody) with { Group = null };
        var result = Valid().WithParts(loose);

        AssertOnlyProblem(CheckRule.PartNumberIdentity, result);
    }

    [Fact]
    public void CRB_QuantityCountsGroupsOnceAndOtherPartsEach()
    {
        var result = Valid();

        Assert.Equal(2, result.QuantityOf("T-01"));
        Assert.Equal(2, result.QuantityOf("U-01"));
        Assert.Equal(1, result.QuantityOf("B-01"));
        Assert.Equal(0, result.QuantityOf("Z-99"));
    }

    // ---- CR-C: checker and model clarifications --------------------------------------------

    [Fact]
    public void CRC_Rule26_ReferencePartBelowTheFloorFails()
    {
        var result = Valid().WithPart("tote-b0-r1", p => p with { Min = p.Min with { Y = -1m } });

        AssertOnlyProblem(CheckRule.AboveFloor, result);
    }

    [Fact]
    public void CRC_Rule27_PartNumberNotListedByItsOwnStep()
    {
        var result = Valid().WithStep(2, s => s with { PartNumbers = ["R-01"] }); // K-01 dropped

        AssertOnlyProblem(CheckRule.StepCrossCheck, result);
    }

    [Fact]
    public void CRC_Rule27_StepListsANumberWithNoPartInThatStep()
    {
        var result = Valid().WithStep(3, s => s with { PartNumbers = [.. s.PartNumbers, "R-01"] });

        AssertOnlyProblem(CheckRule.StepCrossCheck, result);
    }

    [Fact]
    public void CRC_Rule27_StepHardwareCodeNotInHardware()
    {
        var result = Valid().WithStep(3, s => s with { HardwareCodes = ["lag-bolt"] });

        AssertOnlyProblem(CheckRule.StepCrossCheck, result);
    }

    [Fact]
    public void CRC_Rule27_APartNumberMayAppearInTwoSteps()
    {
        // Organizer: Shelf 2 (step 1) and Shelf 1 (step 2) are both H-01.
        var shelf2 = Lumber("shelf-2", "H-01", 29.25m, AlongX_FlatOnFloor, new Vec3(0m, 10m, 40m), 1);
        var shelf1 = shelf2 with { Id = "shelf-1", Min = new Vec3(0m, 20m, 40m), Step = 2 };
        var result = Valid()
            .WithParts(shelf2, shelf1)
            .WithStep(1, s => s with { PartNumbers = [.. s.PartNumbers, "H-01"] })
            .WithStep(2, s => s with { PartNumbers = [.. s.PartNumbers, "H-01"] });

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void CRC_StepWithNoPartsIsAllowed()
    {
        // Tote wall step 4, "Attach the rack to the wall": hardware only.
        var result = Valid() with
        {
            Hardware = [.. Valid().Hardware, new HardwareItem("wall-screw", "1/4 x 3 1/2 in structural screws", 8, HardwareUnit.Each)],
            Steps = [.. Valid().Steps, Step(4, [], ["wall-screw"])],
        };

        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void CRC_ContainerHintsOnASidewaysContainerFail()
    {
        // Height (thickness) along Z instead of Y.
        var result = Valid().WithPart("tote-b0-r1", p => p with { Orientation = new Orientation(Width, Length, Thickness) });

        AssertOnlyProblem(CheckRule.ContainerHintsUpright, result);
    }
}
