using System.Net.Mail;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using BurnerEmail.Infrastructure.Auth;
using BurnerEmail.Infrastructure.Caching;
using BurnerEmail.Infrastructure.Email;
using BurnerEmail.Infrastructure.Export;
using BurnerEmail.Infrastructure.Persistance;
using BurnerEmail.Infrastructure.Persistance.Repositories;
using BurnerEmail.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BurnerEmail.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddSingleton<ICacheService,RedisCacheService>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IMfaService,MfaService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IBlobStorage, AzureBlobStorage>();
        services.AddScoped<IAccountDataExporter, AccountDataExporter>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        services.AddTransient<IEncryptionService, AesEncryptionService>();

        services.AddSingleton<IBurnerAddressGenerator, BurnerAddressGenerator>();
        services.AddScoped<IBurnerAddressRepository,BurnerAddressRepository>();

        return services;
    }
}
