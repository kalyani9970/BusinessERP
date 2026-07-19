using Application.Interfaces;
using FluentValidation;
using Infrastructure.BackgroundJobs;
using Infrastructure.Data;
using Infrastructure.Security;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // 1. Core database registration
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            // 2. Direct mapping of the Application DB context contract
            services.AddScoped<IApplicationDbContext>(provider =>
                provider.GetRequiredService<ApplicationDbContext>());

            // 3. Register your storage concrete implementation (Uncommented & Active!)
            services.AddScoped<IStorageService, LocalStorageService>();

            //4. File Validations
            services.AddTransient<IFileValidationService, FileValidationService>();

            //5. File Audit Service
            services.AddTransient<IFileAuditService, FileAuditService>();

            services.AddScoped<LocalStorageService>();

            services.AddScoped<AmazonS3StorageService>();

            services.AddTransient<Func<string, IStorageService>>(serviceProvider => providerKey =>
            {
                return providerKey.ToUpper() switch
                {
                    "AWS" => serviceProvider.GetRequiredService<AmazonS3StorageService>(),
                    "LOCAL" => serviceProvider.GetRequiredService<LocalStorageService>(),
                    _ => serviceProvider.GetRequiredService<LocalStorageService>()
                };
            });
            services.AddScoped<IQuotaService, QuotaService>();

            services.AddSingleton<IEncryptionService, AesEncryptionService>();

            services.AddHostedService<FileCleanupWorker>();

            return services;
        }
    }
}
