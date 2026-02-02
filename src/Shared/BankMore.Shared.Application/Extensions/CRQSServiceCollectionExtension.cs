using BankMore.Shared.Application.CQRS;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Reflection;

namespace BankMore.Shared.Application.Extensions;

public static class CRQSServiceCollectionExtension
{
    public static IServiceCollection AddCQRSServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();

        services.AddScoped<IMediator, Mediator>();

        services.AddHandlers(typeof(ICommandHandler<,>), assembly);
        services.AddHandlers(typeof(IQueryHandler<,>), assembly);

        return services;
    }

    private static void AddHandlers(this IServiceCollection services, Type handlerInterfaceType, Assembly assembly)
    {
        var types = assembly.GetTypes()
                            .Where(t => t.IsClass
                                     && !t.IsAbstract)
                            .Where(t => t.GetInterfaces()
                            .Any(i => i.IsGenericType
                                   && i.GetGenericTypeDefinition() == handlerInterfaceType));

        foreach (var type in types)
        {
            var interfaces = type.GetInterfaces()
                                 .Where(i => i.IsGenericType
                                          && i.GetGenericTypeDefinition() == handlerInterfaceType);

            foreach (var @interface in interfaces)
                services.AddScoped(@interface, type);
        }
    }
}
