using Plans.Core.Engine;

namespace Plans.Core.Tests.Engine;

/// <summary>CR-15: a plan's views, checked at registration and by the view check.</summary>
public class ViewTests
{
    private static PlanView View(string id = "front", string title = "Front elevation", ViewHeightMarks? marks = null) => new()
    {
        Id = id, Title = title, Direction = ViewDirection.Front, ShowReference = true, HeightMarks = marks,
    };

    private static string RegistrationError(params PlanView[] views) =>
        Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new TestShelfPlan { Views = views }])).Message;

    [Fact]
    public void CR15_AC2_APlanHasNoViewsUnlessItSaysSo()
    {
        IPlanGenerator plan = new StubPlan("stub", 1);

        Assert.Empty(plan.Views);
    }

    [Fact]
    public void CR15_AC3_FourViewsWithA24CharacterIdAnda40CharacterTitleRegister()
    {
        var catalog = new PlanCatalog([new TestShelfPlan
        {
            Views = [View(new string('a', 24), new string('T', 40)), View("back"), View("a1-b"), View("d")],
        }]);

        Assert.Equal(4, catalog.Get("test-shelf")!.Views.Count);
    }

    [Fact]
    public void CR15_AC3_FiveViewsFailNamingThePlanAndProblem()
    {
        var message = RegistrationError(View("a"), View("b"), View("c"), View("d"), View("e"));

        Assert.Contains("test-shelf@1: Views has 5 views; the most is 4.", message);
    }

    [Fact]
    public void CR15_AC3_ARepeatedIdFailsNamingThePlanAndProblem()
    {
        var message = RegistrationError(View("front"), View("front", "Again"));

        Assert.Contains("test-shelf@1: view id \"front\" is used more than once.", message);
    }

    [Theory]
    [InlineData("Front")]
    [InlineData("1st")]
    [InlineData("-front")]
    [InlineData("front_view")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("aaaaaaaaaabbbbbbbbbbccccccccccd")]
    public void CR15_AC3_ABadIdFailsNamingThePlanAndProblem(string? id)
    {
        var message = RegistrationError(View(id!));

        Assert.Contains("test-shelf@1: view 1 needs an id of 1 to 24 characters", message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("aaaaaaaaaabbbbbbbbbbccccccccccddddddddddE")]
    public void CR15_AC3_ABlankOr41CharacterTitleFailsNamingThePlanAndProblem(string? title)
    {
        var message = RegistrationError(View(title: title!));

        Assert.Contains("test-shelf@1: view \"front\" needs a title of 1 to 40 characters", message);
    }

    [Fact]
    public void CR15_AC3_MissingListsViewsAndMarksFailRegistration()
    {
        Assert.Contains("test-shelf@1: Views is null.",
            Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new TestShelfPlan { Views = null! }])).Message);
        Assert.Contains("test-shelf@1: view 1 is null.", RegistrationError([null!]));
        Assert.Contains("test-shelf@1: view \"front\" has height marks without both a table key and a column.",
            RegistrationError(View(marks: new ViewHeightMarks("shelfTops", " "))));
    }

    [Fact]
    public void CR15_AC3_AnUnknownDirectionFailsRegistration()
    {
        var view = View() with { Direction = (ViewDirection)99 };

        Assert.Contains("test-shelf@1: view \"front\" has a direction", RegistrationError(view));
    }

    [Fact]
    public void CR15_AC4_ATableOfLengthsPasses()
    {
        var problems = ViewCheck.Problems(
            [new TestShelfPlan { Views = [View(marks: new ViewHeightMarks("shelfTops", "Top"))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Empty(problems);
    }

    [Fact]
    public void CR15_AC4_APlanWithNoMarksPassesWithoutConfiguring()
    {
        Assert.Empty(ViewCheck.Problems([new TestShelfPlan { Views = [View()] }], InMemoryReferenceDataProvider.Default()));
        Assert.Empty(ViewCheck.Problems([new StubPlan("stub", 1)], InMemoryReferenceDataProvider.Default()));
    }

    [Theory]
    [InlineData("width", "Top", "which is a single value, not a table")]
    [InlineData("nothing", "Top", "which isn't in the summary")]
    [InlineData("shelfTops", "Height", "has no column \"Height\"")]
    [InlineData("shelfTops", "Shelf", "isn't a number in inches")]
    public void CR15_AC4_BadHeightMarksFailNamingThePlanAndView(string table, string column, string reason)
    {
        var problems = ViewCheck.Problems(
            [new TestShelfPlan { Views = [View(marks: new ViewHeightMarks(table, column))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Contains("test-shelf@1 view \"front\": ", problems[0]);
        Assert.Contains(reason, problems[0]);
    }
}
