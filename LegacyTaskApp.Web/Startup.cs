using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Data.Modern.Users;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Web.Infrastructure;
using LegacyTaskApp.Web.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LegacyTaskApp.Web
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            // EF Core — SQL Server connection string from appsettings (Req 4.2)
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

            // Identity 3.1 with password policy — stored in SQL Server (Req 4.3)
            services.AddDefaultIdentity<AppUser>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
            })
            .AddEntityFrameworkStores<AppDbContext>();

            // Pitfall: Newtonsoft.Json as global formatter — STJ is default in .NET 8 (Req 7.1)
            services.AddControllersWithViews().AddNewtonsoftJson();

            services.AddScoped<IUsersService, UsersService>();

            // Pitfall: concrete type registration, no interface — untestable (Req 16.2)
            services.AddScoped<TaskManagerService>();

            // MongoDB context as singleton (Req 4.5)
            services.AddSingleton<MongoDbContext>();

            // Required for IHttpContextAccessor middleware pitfall (Req 6.3)
            services.AddHttpContextAccessor();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // Error handling branch (Req 4.4)
            if (env.IsDevelopment())
                app.UseDeveloperExceptionPage();
            else
                app.UseExceptionHandler("/Home/Error");

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            // Pitfall: synchronous middleware registration (Req 5.1–5.3)
            app.UseMiddleware<RequestLoggingMiddleware>();

            // Pitfall: IHttpContextAccessor injected into middleware constructor (Req 6.1–6.3)
            app.UseMiddleware<UserContextMiddleware>();

            // Pitfall: service locator anti-pattern — initialized here (Req 12.2)
            ServiceLocator.Current = app.ApplicationServices;

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapRazorPages();
            });
        }
    }
}
