using Microsoft.Extensions.DependencyInjection;
using Bunit;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Web.Components.Pages;

namespace Werkwoorden.Tests.Components;

public class KiezenTests : BunitContext
{
    private readonly InMemoryProgressStore _progress;

    public KiezenTests()
    {
        _progress = this.AddWerkwoorden("/kiezen?thema=beweging&seed=11");
    }

    private static AngleSharp.Dom.IElement Option(IRenderedComponent<Kiezen> cut, bool correct, string answer) =>
        cut.FindAll(".option").First(o => (o.TextContent.Contains(answer) && o.TextContent.Replace(answer, "").Trim().Length <= 1) == correct);

    private static readonly IReadOnlyList<KiezenQuestion> Series = TestServices.KiezenSeries("/kiezen?thema=beweging&seed=11");

    private static string CorrectAnswer(IRenderedComponent<Kiezen> cut) => cut.CorrectNow(Series);

    [Fact]
    public void Shows_a_sentence_with_a_gap_and_four_options()
    {
        var cut = Render<Kiezen>();

        Assert.Single(cut.FindAll(".sentence .gap"));
        Assert.Equal(4, cut.FindAll(".option").Count);
        Assert.StartsWith("1 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public void Correct_answer_is_green_with_a_point_and_a_timer()
    {
        this.Timing().AutoNextDelayMs = 60_000;
        var cut = Render<Kiezen>();

        Option(cut, true, CorrectAnswer(cut)).Click();

        Assert.Contains("is-correct", cut.Find(".option.is-correct").ClassList);
        Assert.Contains("✓", cut.Find(".option.is-correct").TextContent);
        Assert.Contains("+1", cut.Find(".verdict").TextContent);
        Assert.NotNull(cut.Find(".timer"));
        Assert.Equal(1, _progress.Saved.Points);
    }

    [Fact]
    public void Correct_answer_moves_on_automatically()
    {
        this.Timing().AutoNextDelayMs = 10;
        var cut = Render<Kiezen>();

        Option(cut, true, CorrectAnswer(cut)).Click();

        cut.WaitForAssertion(() => Assert.StartsWith("2 / 10", cut.Find(".exercise-count").TextContent.Trim()));
    }

    [Fact]
    public void Wrong_answer_shows_the_correct_one_and_waits_for_next()
    {
        this.Timing().AutoNextDelayMs = 10;
        var cut = Render<Kiezen>();
        var correct = CorrectAnswer(cut);

        cut.FindAll(".option").First(o => !o.TextContent.Contains(correct)).Click();

        Assert.Contains("✗", cut.Find(".option.is-wrong").TextContent);
        Assert.Contains(correct, cut.Find(".verdict").TextContent);
        Assert.Empty(cut.FindAll(".timer"));
        Assert.Single(_progress.Saved.Mistakes);
        Assert.StartsWith("1 / 10", cut.Find(".exercise-count").TextContent.Trim());

        cut.Find("#next").Click();
        Assert.StartsWith("2 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public void Why_shows_the_explanation_and_the_rule_link_without_taking_points()
    {
        var cut = Render<Kiezen>();
        var correct = CorrectAnswer(cut);
        cut.FindAll(".option").First(o => !o.TextContent.Contains(correct)).Click();

        cut.Find("#why").Click();

        Assert.StartsWith("/uitleg/", cut.Find(".rule-link").GetAttribute("href"));
        Assert.Equal("nl", cut.Find(".explanation p").GetAttribute("lang"));
        cut.Find(".explanation button").Click();
        Assert.Equal("en", cut.Find(".explanation p").GetAttribute("lang"));
        Assert.Equal(0, _progress.Saved.Points);
    }

    [Fact]
    public void Keys_1_to_4_choose_and_enter_goes_on()
    {
        this.Timing().AutoNextDelayMs = 60_000;
        var cut = Render<Kiezen>();

        cut.InvokeAsync(() => cut.Instance.OnKey("2"));
        Assert.NotEmpty(cut.FindAll(".feedback"));

        cut.InvokeAsync(() => cut.Instance.OnKey("Enter"));
        Assert.StartsWith("2 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public async Task Double_click_on_next_does_not_skip_a_question()
    {
        this.Timing().AutoNextDelayMs = 10;
        var cut = Render<Kiezen>();
        var correct = CorrectAnswer(cut);
        cut.FindAll(".option").First(o => !o.TextContent.Contains(correct)).Click();

        cut.Find("#next").Click();
        await TestServices.SecondClick(cut, "Next");

        Assert.StartsWith("2 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public void A_link_without_seed_gets_one_in_the_address()
    {
        var navigation = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
            .GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>(Services);
        navigation.NavigateTo("/kiezen?thema=beweging");
        var cut = Render<Kiezen>();

        Assert.Matches(@"[?&]seed=\d+", navigation.Uri);
        var first = cut.Find(".sentence").TextContent;

        // Opening the new address again (the interactive render after prerender) shows the same question.
        var again = Render<Kiezen>();
        Assert.Equal(first, again.Find(".sentence").TextContent);
    }

    [Fact]
    public async Task Again_puts_the_new_seed_in_the_address()
    {
        var cut = Render<Kiezen>();
        await TestServices.SecondClick(cut, "NewRound");

        var address = Services.GetRequiredService<RecordingAddressBar>().Last;
        Assert.NotNull(address);
        Assert.StartsWith("/kiezen?thema=beweging&seed=", address, StringComparison.Ordinal);
        Assert.DoesNotContain("seed=11", address, StringComparison.Ordinal);
    }

    [Fact]
    public void The_gap_is_read_out_by_screen_readers()
    {
        var cut = Render<Kiezen>();

        var gap = cut.Find(".sentence .gap");
        Assert.Null(gap.GetAttribute("aria-label"));
        Assert.Equal("gap", gap.QuerySelector(".visually-hidden")!.TextContent.Trim().ToLowerInvariant());
    }

    [Fact]
    public void Auto_next_can_be_switched_off()
    {
        this.Timing().AutoNextDelayMs = 10;
        var cut = Render<Kiezen>();
        cut.Find("#auto-next").Change(false);

        Option(cut, true, CorrectAnswer(cut)).Click();

        Assert.Empty(cut.FindAll(".timer"));
        Thread.Sleep(50);
        Assert.StartsWith("1 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public void Series_is_ten_questions()
    {
        this.Timing().AutoNextDelayMs = 60_000;
        var cut = Render<Kiezen>();

        for (var i = 0; i < 10; i++)
        {
            cut.FindAll(".option")[0].Click();
            cut.Find(".feedback .btn-primary").Click();
        }

        Assert.NotNull(cut.Find(".summary"));
    }
}

public class KiezenSummaryTests : BunitContext
{
    private static readonly IReadOnlyList<KiezenQuestion> Series = TestServices.KiezenSeries("/kiezen?thema=beweging&seed=11");

    public KiezenSummaryTests()
    {
        this.AddWerkwoorden("/kiezen?thema=beweging&seed=11");
    }

    [Fact]
    public void Summary_shows_score_points_and_mistakes_with_correct_answers()
    {
        this.Timing().AutoNextDelayMs = 60_000;
        var cut = Render<Kiezen>();
        var wrong = new List<string>();

        for (var i = 0; i < 10; i++)
        {
            var correct = cut.CorrectNow(Series);
            if (i < 3)
            {
                cut.FindAll(".option").First(o => !o.TextContent.Contains(correct)).Click();
                wrong.Add(correct);
            }
            else
            {
                cut.FindAll(".option").First(o => o.TextContent[1..] == correct).Click();
            }

            cut.Find(".feedback .btn-primary").Click();
        }

        Assert.Equal("7 of 10 correct", cut.Find(".summary h2").TextContent);
        Assert.Contains("+", cut.Find(".summary-points").TextContent);
        var items = cut.FindAll(".mistake-list li");
        Assert.Equal(3, items.Count);
        Assert.All(items.Zip(wrong), x => Assert.Equal(x.Second, x.First.QuerySelector("strong")!.TextContent));
        Assert.Equal("/oefenen?mode=kiezen", cut.Find("#other-theme").GetAttribute("href"));
    }

    [Fact]
    public void Again_starts_a_new_series()
    {
        this.Timing().AutoNextDelayMs = 60_000;
        var cut = Render<Kiezen>();
        for (var i = 0; i < 10; i++)
        {
            cut.FindAll(".option")[0].Click();
            cut.Find(".feedback .btn-primary").Click();
        }

        cut.Find("#again").Click();

        Assert.StartsWith("1 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }
}

public class KiezenDisposeTests : BunitContext
{
    private static readonly IReadOnlyList<KiezenQuestion> Series = TestServices.KiezenSeries("/kiezen?thema=beweging&seed=11");

    public KiezenDisposeTests()
    {
        this.AddWerkwoorden("/kiezen?thema=beweging&seed=11");
    }

    [Fact]
    public async Task Leaving_the_page_during_auto_next_does_not_throw()
    {
        this.Timing().AutoNextDelayMs = 30;
        var cut = Render<Kiezen>();
        cut.FindAll(".option").First(o => o.TextContent[1..] == cut.CorrectNow(Series)).Click();

        var unobserved = new List<Exception>();
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, e) => unobserved.Add(e.Exception);
        TaskScheduler.UnobservedTaskException += handler;
        try
        {
            await DisposeComponentsAsync();
            await Task.Delay(150);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }

        Assert.Empty(unobserved);
    }
}
