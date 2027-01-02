using OnlineExamer.Application.Common;
using OnlineExamer.Application.Users;
using OnlineExamer.Application.Users.Models;
using OnlineExamer.Web.Components.Ui;
using OnlineExamer.Web.Features.Admin.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class Users(IUserAdminService userAdmin, ICurrentUser currentUser)
{
    private PagedList<UserSummary>? users;
    private CurrentUser? me;
    private UserSummary? selected;
    private UserAction action;
    private StatusMessage status = null!;
    private string? search;
    private bool admins;
    private bool confirming;

    private string DialogTitle => action == UserAction.Delete ? "Изтриване на потребител"
        : selected?.IsAdmin == true ? "Отнемане на права" : "Даване на права";

    protected override async Task OnInitializedAsync()
    {
        me = await currentUser.GetAsync();
        await LoadAsync(1);
    }

    private async Task LoadAsync(int page) => users = await userAdmin.ListAsync(search, admins, page);

    private Task SearchAsync(string? text)
    {
        search = text;
        return LoadAsync(1);
    }

    private Task ShowAsync(bool showAdmins)
    {
        admins = showAdmins;
        return LoadAsync(1);
    }

    private void Ask(UserSummary user, UserAction requested)
    {
        selected = user;
        action = requested;
        confirming = true;
    }

    private async Task ConfirmAsync()
    {
        var user = selected!;
        if (action == UserAction.Delete)
        {
            status.Show(await userAdmin.DeleteAsync(user.Id), $"Потребителят {user.UserName} беше изтрит.");
        }
        else
        {
            var result = await userAdmin.SetAdminAsync(user.Id, !user.IsAdmin);
            status.Show(result, user.IsAdmin ? $"{user.UserName} вече не е администратор." : $"{user.UserName} вече е администратор.");
        }

        await LoadAsync(users!.Page);
    }
}
