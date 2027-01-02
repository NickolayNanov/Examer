using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineExamer.Application.Admin;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Subjects;

namespace OnlineExamer.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<IExamCatalogService, ExamCatalogService>();
        services.AddScoped<IExamAdminService, ExamAdminService>();
        services.AddScoped<IAttemptService, AttemptService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
