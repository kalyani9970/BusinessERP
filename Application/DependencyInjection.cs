using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            var assembly = typeof(DependencyInjection).Assembly;

            // Register MediatR handlers from this assembly
            services.AddMediatR(configuration =>
                configuration.RegisterServicesFromAssembly(assembly));

            // Register all FluentValidation validators from this assembly
            services.AddValidatorsFromAssembly(assembly);

            return services;
        }
    }
}
