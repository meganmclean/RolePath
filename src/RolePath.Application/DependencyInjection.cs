using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RolePath.Application.Companies.Validation;

namespace RolePath.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateCompanyCommandValidator>();
        
        return services;
    }
}