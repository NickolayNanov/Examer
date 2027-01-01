using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using OnlineExamer.Web.Infrastructure.Security;

namespace OnlineExamer.UnitTests;

/// <summary>Fails when someone adds an admin page outside the locked folder, or a page in the folder that is not locked.</summary>
public class AdminPagesTests
{
    private static readonly Type[] Pages =
        [.. typeof(Policies).Assembly.GetTypes().Where(type => type.IsDefined(typeof(RouteAttribute)))];

    [Fact]
    public void Every_admin_page_needs_the_admin_role()
    {
        var adminPages = Pages
            .Where(page => page.Namespace!.Contains(".Features.Admin", StringComparison.Ordinal) || Routes(page).Any(IsAdminRoute))
            .ToList();

        Assert.Equal(8, adminPages.Count);
        Assert.All(adminPages, page =>
        {
            Assert.All(Routes(page), route => Assert.True(IsAdminRoute(route), $"{route} should start with /Admin."));
            Assert.Contains(page.GetCustomAttributes<AuthorizeAttribute>(), attribute => attribute.Policy == Policies.Admin);
            Assert.False(page.IsDefined(typeof(AllowAnonymousAttribute)));
        });
    }

    private static IEnumerable<string> Routes(Type page) => page.GetCustomAttributes<RouteAttribute>().Select(route => route.Template);

    private static bool IsAdminRoute(string route) =>
        route.Equals("/Admin", StringComparison.OrdinalIgnoreCase) || route.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase);
}
