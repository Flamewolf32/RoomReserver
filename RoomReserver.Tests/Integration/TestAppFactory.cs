using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoomReserver.Data;

namespace RoomReserver.Tests.Integration;

public class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "RoomReserverTests-" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var sqlServerOptions = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (sqlServerOptions is not null)
            {
                services.Remove(sqlServerOptions);
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName).UseLazyLoadingProxies());
        });
    }
}
