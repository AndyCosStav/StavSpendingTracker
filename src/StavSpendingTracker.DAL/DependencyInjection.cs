using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StavSpendingTracker.DAL.Repositories;
using StavSpendingTracker.Domain.Repositories;

namespace StavSpendingTracker.DAL;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SpendingDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IPayPeriodRepository, PayPeriodRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();
        return services;
    }
}
