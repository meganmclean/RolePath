using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RolePath.Application.Common.Time;
using RolePath.Application.Companies.Validation;

namespace RolePath.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateCompanyCommandValidator>();
        
        return services;
    }

    public static IServiceCollection AddUserClock<TSource>(this IServiceCollection services)
        where TSource : class, IUserTimeZoneSource
    {
        services.TryAddSingleton(TimeProvider.System);
        
        services.TryAddScoped<TSource>();
        services.TryAddScoped<IUserTimeZoneSource>(sp => sp.GetRequiredService<TSource>());
        services.TryAddScoped<IUserClock, UserClock>();
            
        services.AddOptions<UserClockOptions>()
            .BindConfiguration(UserClockOptions.SectionName)
            .Validate(options => UserTimeZones.TryResolve(options.DefaultTimeZoneId, out _),
                $"{UserClockOptions.SectionName}:DefaultTimeZoneId must be a valid IANA time zone id.")
            .ValidateOnStart();
        
        return services;
    }
}