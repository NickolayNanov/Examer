using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Contact;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Users;
using OnlineExamer.Infrastructure.Email;
using OnlineExamer.Infrastructure.Excel;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Infrastructure.Images;
using OnlineExamer.Infrastructure.Persistence;
using OnlineExamer.Infrastructure.Seeding;
using SendGrid;

namespace OnlineExamer.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Read late, so that tests can set the connection string after the services are registered.
        services.AddDbContextFactory<ExamerDbContext>((provider, options) => options
            .UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("The connection string 'DefaultConnection' is missing."))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IExamerDbContextFactory, ExamerDbContextFactory>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ExamerDbContext>()
            .AddErrorDescriber<BulgarianIdentityErrorDescriber>()
            .AddSignInManager();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<DatabaseInitializer>();

        services.AddSingleton<IExamWorkbookReader, ExamWorkbookReader>();

        services.Configure<SendGridOptions>(configuration.GetSection("SendGrid"));
        services.AddSingleton<ISendGridClient>(provider =>
            new SendGridClient(provider.GetRequiredService<IOptions<SendGridOptions>>().Value.ApiKey));
        services.AddScoped<IContactService, SendGridContactService>();

        services.Configure<CloudinaryOptions>(configuration.GetSection("Cloudinary"));
        services.AddSingleton<IImageUploader, CloudinaryImageUploader>();
        return services;
    }
}
