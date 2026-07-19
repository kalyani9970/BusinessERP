using Application;
using Infrastructure;
using WebAPI.Middleware;

namespace WebAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // FIX: Added "https://localhost:3000" alongside "http://localhost:3000".
            // The Vite dev server at port 3000 may be accessed over HTTPS in some
            // configurations, and the browser treats http/https as different origins.
            // Both are allowed here so API calls succeed regardless of the protocol
            // the developer uses to open the frontend.
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("ViteFrontendPolicy", policy =>
                {
                    policy.WithOrigins(
                              "http://localhost:3000",
                              "https://localhost:3000",
                              "http://localhost:7296",
                              "https://localhost:7296"
                          )
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            builder.Services.AddControllers().AddJsonOptions(
                options =>
                    options.JsonSerializerOptions.PropertyNamingPolicy = null  // keeps PascalCase
            );

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseCors("ViteFrontendPolicy");

            app.UseHttpsRedirection();

            //app.UseAuthentication();
            //app.UseAuthorization();

            app.UseMiddleware<PermissionMiddleware>();

            app.MapControllers();

            app.Run();
        }
    }
}