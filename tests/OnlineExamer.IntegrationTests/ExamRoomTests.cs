using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class ExamRoomTests(ExamerApp app)
{
    private const string Subject = "balgarski-ezik";
    private const string Exam = "2019";
    private const string Page = $"/izpiti/{Subject}/{Exam}/reshi";
    private const string FullMessage = "няма свободни места";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_student_waits_when_the_room_is_full_and_a_returning_one_gets_in()
    {
        await using var small = app.WithWebHostBuilder(builder => builder.UseSetting("OpenExams:Limit", "10"));
        small.UseKestrel(0);
        small.StartServer();

        // Nobody connects with a browser here, so each of these keeps a reservation.
        for (var i = 0; i < 10; i++)
        {
            Assert.DoesNotContain(FullMessage, await OpenExamAsync(await app.CreateUserAsync()));
        }

        Assert.Contains(FullMessage, await OpenExamAsync(await app.CreateUserAsync()));

        var returning = await app.CreateUserAsync();
        await app.AsAsync<IAttemptService, OpenAttempt?>(
            returning, service => service.StartOrResumeAsync(Subject, Exam, Cancellation));
        Assert.DoesNotContain(FullMessage, await OpenExamAsync(returning));

        async Task<string> OpenExamAsync(TestUser user)
        {
            using var client = Browser.Open(small);
            await Browser.SignInAsync(client, user.Name, ExamerApp.Password);
            return await Browser.TextAsync(await client.GetAsync(Page, Cancellation));
        }
    }
}
