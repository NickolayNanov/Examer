using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using OnlineExamer.Tests;
using OnlineExamer.Web.Features.Exams;
using static Microsoft.Playwright.Assertions;

namespace OnlineExamer.EndToEndTests;

/// <summary>A real browser against the running app. Set CHROMIUM_PATH to use a browser that Playwright did not install.</summary>
public sealed class BrowserTests(ExamerApp app) : IAsyncLifetime
{
    private IPlaywright playwright = null!;
    private IBrowser browser = null!;

    private string Address => app.ClientOptions.BaseAddress.ToString();

    public async ValueTask InitializeAsync()
    {
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new() { ExecutablePath = Environment.GetEnvironmentVariable("CHROMIUM_PATH") });
    }

    public async ValueTask DisposeAsync()
    {
        await browser.DisposeAsync();
        playwright.Dispose();
    }

    [Fact]
    public async Task Two_students_solve_the_same_exam_at_the_same_time()
    {
        var first = await SignInAsync(await app.CreateUserAsync());
        var second = await SignInAsync(await app.CreateUserAsync());
        await Task.WhenAll(OpenExamAsync(first), OpenExamAsync(second));

        // They take turns, which is when the old site mixed up their answers.
        for (var question = 0; question < 4; question++)
        {
            await Task.WhenAll(PickAsync(first, question, option: 0), PickAsync(second, question, option: 2));
        }

        foreach (var (page, option) in new[] { (first, 0), (second, 2) })
        {
            await Expect(page.GetByText("Всичко е запазено").First).ToBeVisibleAsync();
            await page.ReloadAsync();
            await Expect(page.GetByText("Отговорени 4 от")).ToBeVisibleAsync();
            for (var question = 0; question < 4; question++)
            {
                await Expect(Option(page, question, option)).ToBeCheckedAsync();
            }
        }

        await SubmitAsync(first);
        await Expect(first.GetByText(new Regex(@"от \d+ точки"))).ToBeVisibleAsync();

        // The second student is still solving after the first one is done.
        await PickAsync(second, 4, option: 2);
        await Expect(second.GetByText("Отговорени 5 от")).ToBeVisibleAsync();
        await SubmitAsync(second);
        await second.GetByText("Прегледай отговорите").ClickAsync();
        await Expect(second.GetByText("Вашият отговор")).ToHaveCountAsync(5);
    }

    [Fact]
    public async Task A_student_writes_answers_and_gives_points_for_the_long_ones()
    {
        var page = await SignInAsync(await app.CreateUserAsync());
        await page.GotoAsync(Address + "izpiti/balgarski-ezik/2025/reshi");
        var checkedBySite = Question(page, "запишете правилната за изречението форма на думата");
        var checkedByStudent = Question(page, "заглавието „Хаджи Серафимовата внука“");
        await Expect(checkedBySite.GetByRole(AriaRole.Textbox)).ToBeEnabledAsync();

        // Saved although the student is still in the box.
        await checkedBySite.GetByRole(AriaRole.Textbox).PressSequentiallyAsync("Свежестта");
        await Expect(page.GetByText("Всичко е запазено").First).ToBeVisibleAsync();
        await page.ReloadAsync();
        await Expect(checkedBySite.GetByRole(AriaRole.Textbox)).ToHaveValueAsync("Свежестта");
        await Expect(checkedByStudent.GetByRole(AriaRole.Textbox)).ToBeEnabledAsync();

        await checkedByStudent.GetByRole(AriaRole.Textbox).FillAsync("Връзката с рода");
        await checkedByStudent.GetByRole(AriaRole.Textbox).BlurAsync();
        await Expect(page.GetByText("Отговорени 2 от")).ToBeVisibleAsync();
        await Expect(page.GetByText("Всичко е запазено").First).ToBeVisibleAsync();
        await page.ReloadAsync();
        await Expect(checkedByStudent.GetByRole(AriaRole.Textbox)).ToHaveValueAsync("Връзката с рода");

        // The last answer is still being written when the exam is submitted.
        await Expect(checkedByStudent.GetByRole(AriaRole.Textbox)).ToBeEnabledAsync();
        await checkedByStudent.GetByRole(AriaRole.Textbox).FillAsync("Връзката с рода и патриархалния свят");
        await SubmitAsync(page);
        await page.GetByText("Сравни отговорите").ClickAsync();

        await Expect(checkedBySite.GetByText("Верен", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(checkedByStudent.GetByText("Връзката с рода и патриархалния свят")).ToBeVisibleAsync();
        await Expect(page.GetByText("1 отговор за сравняване")).ToBeVisibleAsync();
        await checkedByStudent.GetByRole(AriaRole.Button, new() { Name = "2 точки" }).ClickAsync();
        await Expect(checkedByStudent.GetByText("2 от 2 точки, собствена оценка")).ToBeVisibleAsync();
        await Expect(page.GetByText("2 точки по собствена оценка")).ToBeVisibleAsync();

        await checkedByStudent.GetByText("Промени точките").ClickAsync();
        await checkedByStudent.GetByRole(AriaRole.Button, new() { Name = "1 точка" }).ClickAsync();
        await Expect(checkedByStudent.GetByText("Частично верен")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task An_admin_uploads_an_exam_and_creates_one_by_hand()
    {
        var page = await SignInAsync(await app.CreateUserAsync(isAdmin: true));

        await page.GotoAsync(Address + "Admin/UploadExam");
        var input = page.Locator("input[type=file]");
        await Expect(input).ToBeEnabledAsync();
        await input.SetInputFilesAsync(new FilePayload { Name = "География_2000.xlsx", MimeType = "", Buffer = SeedFile("География_2019.xlsx") });
        await Expect(page.GetByText("Изпитът по География за 2000 г. беше качен.")).ToBeVisibleAsync();

        await page.GotoAsync(Address + "Admin/Create");
        await AddOpenQuestionAsync(page);
        await AddOpenQuestionAsync(page);
        await page.GetByText("Добави въпрос").ClickAsync();
        await page.GetByLabel("Текст", new() { Exact = true }).FillAsync("2 + 2 = ?");
        foreach (var (letter, text) in new[] { ("А", "3"), ("Б", "4"), ("В", "5"), ("Г", "6") })
        {
            await page.GetByLabel($"Отговор {letter}", new() { Exact = true }).FillAsync(text);
        }

        await page.GetByLabel("Отговор Б е верен").CheckAsync();
        await page.GetByText("Запиши").ClickAsync();
        await Expect(page.GetByText("Въпроси (3)")).ToBeVisibleAsync();
        await page.GetByLabel("Предмет").SelectOptionAsync("Математика");
        await page.GetByLabel("Година").FillAsync("2001");
        await page.GetByText("Създай изпита").ClickAsync();
        await Expect(page.GetByText("Изпитът по Математика за 2001 г. беше създаден.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_browser_that_connects_too_late_waits_for_a_seat()
    {
        await using var small = app.WithWebHostBuilder(builder => builder.UseSetting("OpenExams:Limit", "1"));
        small.UseKestrel(0);
        small.StartServer();
        var address = small.ClientOptions.BaseAddress.ToString();
        var room = small.Services.GetRequiredService<ExamRoom>();
        var user = await app.CreateUserAsync();
        var page = await SignInAsync(user, address);

        // The script that connects the browser arrives only after another tab took the seat.
        var seatIsTaken = new TaskCompletionSource();
        await page.RouteAsync("**/blazor.web*.js", async route =>
        {
            await seatIsTaken.Task;
            await route.ContinueAsync();
        });
        await page.GotoAsync(address + "izpiti/geografia/2017/reshi", new() { WaitUntil = WaitUntilState.Commit });
        await Expect(Option(page, 0, 0)).ToBeDisabledAsync();
        Assert.True(room.TryEnter(user.Id));
        seatIsTaken.SetResult();
        await Expect(page.GetByText("В момента няма свободни места")).ToBeVisibleAsync();

        room.Leave();
        await page.GetByRole(AriaRole.Link, new() { Name = "Опитай отново" }).ClickAsync();
        await Expect(Option(page, 0, 0)).ToBeEnabledAsync();
    }

    [Fact]
    public async Task Answers_survive_a_connection_that_was_gone_for_long()
    {
        var page = await SignInAsync(await app.CreateUserAsync());
        await OpenExamAsync(page);
        await PickAsync(page, 0, option: 1);
        await Expect(page.GetByText("Всичко е запазено").First).ToBeVisibleAsync();

        // What Blazor does by itself after a long disconnect. The page is drawn again shortly after that, and a click on the old one would be lost.
        await page.EvaluateAsync("""
            async () => {
                document.querySelector('fieldset').dataset.old = '';
                await Blazor.pauseCircuit();
                await Blazor.resumeCircuit();
            }
            """);
        await Expect(page.Locator("fieldset[data-old]")).ToHaveCountAsync(0);
        await Expect(Option(page, 1, 1)).ToBeEnabledAsync();
        await PickAsync(page, 1, option: 1);

        await Expect(page.GetByText("Отговорени 2 от")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(360, 740)]
    [InlineData(820, 1180)]
    [InlineData(1440, 900)]
    public async Task No_page_scrolls_sideways_or_logs_an_error(int width, int height)
    {
        var page = await SignInAsync(await app.CreateUserAsync(isAdmin: true));
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, message) =>
        {
            // Images come from another site, which a test machine may not reach. Only debug builds ask for the hot reload file.
            if (message.Type == "error"
                && !message.Text.Contains("net::", StringComparison.Ordinal)
                && !message.Location.Contains("hot-reload", StringComparison.Ordinal))
            {
                errors.Add($"{page.Url}: {message.Text} {message.Location}");
            }
        };
        await page.SetViewportSizeAsync(width, height);

        foreach (var address in new[]
        {
            "", "izpiti", "izpiti/geografia", "izpiti/balgarski-ezik/2018", "izpiti/balgarski-ezik/2018/reshi", "SolvedExams", "kontakti",
            "Admin", "Admin/AllExams", "Admin/Users", "Admin/Create", "Admin/CreateSubject", "Admin/UploadExam",
        })
        {
            await page.GotoAsync(Address + address);
            await Expect(page.Locator("h1")).ToBeVisibleAsync();
            var overflow = await page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
            Assert.True(overflow <= 0, $"/{address} is {overflow} pixels too wide at {width}.");
        }

        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    private async Task<IPage> SignInAsync(TestUser user, string? address = null)
    {
        var context = await browser.NewContextAsync();
        context.SetDefaultTimeout(10_000);
        var page = await context.NewPageAsync();
        await page.GotoAsync((address ?? Address) + "Authentication/Login");
        await page.GetByLabel("Потребителско име").FillAsync(user.Name);
        await page.GetByLabel("Парола").FillAsync(ExamerApp.Password);
        await page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Button, new() { Name = "Вход" }).ClickAsync();
        await Expect(page.GetByText("Здравейте").First).ToBeVisibleAsync();
        return page;
    }

    private static async Task AddOpenQuestionAsync(IPage page)
    {
        await page.GetByText("Добави въпрос").ClickAsync();
        await page.GetByLabel("Вид въпрос").SelectOptionAsync("Open");
        await page.GetByLabel("Текст", new() { Exact = true }).FillAsync("Напишете есе.");
        await page.GetByText("Запиши").ClickAsync();
        await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
    }

    private async Task OpenExamAsync(IPage page)
    {
        await page.GotoAsync(Address + "izpiti/geografia/2017/reshi");
        await Expect(Option(page, 0, 0)).ToBeEnabledAsync();
    }

    private static ILocator Question(IPage page, string text) =>
        page.Locator("section").Filter(new() { HasText = text }).First;

    private static ILocator Option(IPage page, int question, int option) =>
        page.GetByRole(AriaRole.Radiogroup).Nth(question).GetByRole(AriaRole.Radio).Nth(option);

    private static Task PickAsync(IPage page, int question, int option) => Option(page, question, option).CheckAsync();

    private static async Task SubmitAsync(IPage page)
    {
        await page.GetByText("Предай изпита").ClickAsync();
        await page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Предай" }).ClickAsync();
        await Expect(page.GetByText("Вашият резултат")).ToBeVisibleAsync();
    }

    private static byte[] SeedFile(string name) => File.ReadAllBytes(ExamFolder.File(name));
}
