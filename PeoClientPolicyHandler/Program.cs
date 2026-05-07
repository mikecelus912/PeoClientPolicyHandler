using Microsoft.EntityFrameworkCore;
using PeoClientPolicyHandler.Data;
using PeoClientPolicyHandler.Services;

namespace PeoClientPolicyHandler
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // EF Core – SQL Server
            builder.Services.AddDbContext<InsuredDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("InsuredDb")));

            // Application services
            builder.Services.AddScoped<PolicyService>();

            // Blazor Server + Razor Pages (for _Host)
            builder.Services.AddRazorPages();
            builder.Services.AddServerSideBlazor();

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            app.MapBlazorHub();
            app.MapRazorPages();
            app.MapFallbackToPage("/_Host");

            app.Run();
        }
    }
}
