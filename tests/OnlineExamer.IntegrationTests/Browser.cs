using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

/// <summary>Submits the static forms over HTTP with the hidden fields that the page gave.</summary>
internal static partial class Browser
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static HttpClient Open(WebApplicationFactory<Program> app) =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = app.ClientOptions.BaseAddress };

    public static async Task<HttpClient> SignInAsync(ExamerApp app, TestUser user)
    {
        var client = Open(app);
        var response = await SignInAsync(client, user.Name, ExamerApp.Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public static Task<HttpResponseMessage> SignInAsync(HttpClient client, string name, string password, string query = "") =>
        SubmitAsync(client, $"/Authentication/Login{query}", "login", new() { ["Input.Username"] = name, ["Input.Password"] = password });

    public static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string name, string email, string query = "") =>
        SubmitAsync(client, $"/Authentication/Register{query}", "register", new()
        {
            ["Input.Email"] = email,
            ["Input.Username"] = name,
            ["Input.Password"] = ExamerApp.Password,
            ["Input.ConfirmPassword"] = ExamerApp.Password,
        });

    public static async Task<string> TextAsync(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation));

    public static async Task<HttpResponseMessage> SubmitAsync(
        HttpClient client, string page, string form, Dictionary<string, string> fields, string? target = null)
    {
        var html = await client.GetStringAsync(page, Cancellation);
        fields["_handler"] = form;
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(Token().Match(html).Groups[1].Value);
        return await client.PostAsync(target ?? page, new FormUrlEncodedContent(fields), Cancellation);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex Token();
}
