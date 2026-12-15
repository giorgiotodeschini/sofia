using IdentityAndStaff.Domain.Accounts;
using FluentValidation;
using IdentityAndStaff.Infrastructure.Bootstrap;
using IdentityAndStaff.Infrastructure.Configuration;
using IdentityAndStaff.Infrastructure.Endpoints;
using IdentityAndStaff.Infrastructure.Http;
using IdentityAndStaff.Infrastructure.Identity;
using IdentityAndStaff.Infrastructure.Invitations;
using IdentityAndStaff.Infrastructure.Persistence;
using IdentityAndStaff.Infrastructure.Validation;
using Mediator;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace IdentityAndStaff;

/// <summary>Composition root of the Identity &amp; Staff module. The host calls <see cref="AddIdentityAndStaff"/> only.</summary>
public static class IdentityAndStaffModule
{
    /// <summary>Name of the connection string under <c>ConnectionStrings</c>.</summary>
    public const string ConnectionStringName = "Sofia";

    public static IServiceCollection AddIdentityAndStaff(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        return services
            .AddStaffPersistence(configuration)
            .AddStaffIdentity()
            .AddStaffAuthorization()
            .AddStaffInvitations(configuration, environment)
            .AddStaffBootstrap(configuration)
            .AddStaffFeatures()
            .AddStaffHttp();
    }

    /// <summary>Registers Mediator dispatch, the validation pipeline, and FluentValidation validators.</summary>
    public static IServiceCollection AddStaffFeatures(this IServiceCollection services)
    {
        services.AddMediator((MediatorOptions options) =>
        {
            options.Assemblies = [typeof(IdentityAndStaffModule)];
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
            // Handlers depend on scoped Identity and DbContext services, so they are resolved per request.
            options.ServiceLifetime = ServiceLifetime.Scoped;
        });

        services.AddValidatorsFromAssembly(typeof(IdentityAndStaffModule).Assembly, ServiceLifetime.Scoped);

        // Public contract for other bounded contexts.
        services.AddScoped<IdentityAndStaff.Contracts.IOperatorQualificationQuery, IdentityAndStaff.Infrastructure.Queries.OperatorQualificationQuery>();

        return services;
    }

    /// <summary>Registers the problem-details exception mapping used by the module's endpoints.</summary>
    public static IServiceCollection AddStaffHttp(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<StaffExceptionHandler>();
        return services;
    }

    /// <summary>
    /// Maps every endpoint of the module. The host calls this once; each endpoint declares its own route and policy.
    /// </summary>
    public static IEndpointRouteBuilder MapIdentityAndStaffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var endpointTypes = typeof(IdentityAndStaffModule).Assembly.GetTypes()
            .Where(type => typeof(IEndpoint).IsAssignableFrom(type) && type is { IsAbstract: false, IsInterface: false });

        foreach (var endpointType in endpointTypes)
        {
            ((IEndpoint)Activator.CreateInstance(endpointType)!).MapEndpoint(endpoints);
        }

        return endpoints;
    }

    /// <summary>
    /// Registers the DbContext and validates the staff connection string at startup. The DbContext reads the
    /// connection string when it is created, so hosts may finish configuring the application after this call.
    /// </summary>
    public static IServiceCollection AddStaffPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StaffConnectionStringOptions>()
            .Bind(configuration.GetSection(StaffConnectionStringOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<StaffConnectionStringOptions>, StaffConnectionStringOptionsValidator>());

        services.AddDbContext<StaffDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"ConnectionStrings:{ConnectionStringName} is not configured.");

            options.UseNpgsql(connectionString, UseStaffMigrationsSettings);
        });

        return services;
    }

    /// <summary>Registers the DbContext with an explicit connection string.</summary>
    public static IServiceCollection AddStaffPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<StaffDbContext>(options => options.UseNpgsql(connectionString, UseStaffMigrationsSettings));

        return services;
    }

    private static void UseStaffMigrationsSettings(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", StaffDbContext.SchemaName);

    public static IServiceCollection AddStaffIdentity(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        // SignInManager issues and reads cookies through the current HttpContext.
        services.AddHttpContextAccessor();

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                // Password policy (design D4, spec access-control).
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 1;

                options.User.RequireUniqueEmail = true;

                // Pending accounts cannot sign in: they have no password and an unconfirmed email (design D2).
                options.SignIn.RequireConfirmedEmail = true;

                // Repeated failures lock the account for a while (design D4).
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<StaffDbContext>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<EmailAndLengthPasswordValidator>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;

            // API semantics: unauthenticated -> 401, authenticated but not allowed -> 403, never a redirect.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        return services;
    }

    public static IServiceCollection AddStaffAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(StaffPolicies.HealthDirectorOnly, policy => policy.RequireRole(StaffRoles.HealthDirector));

        return services;
    }

    public static IServiceCollection AddStaffInvitations(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<InvitationOptions>()
            .Bind(configuration.GetSection(InvitationOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<InvitationOptions>, InvitationOptionsValidator>());

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<OperatorInvitationIssuer>();

        if (environment.IsDevelopment())
        {
            services.AddScoped<IInvitationDelivery, LoggingInvitationDelivery>();
        }
        else
        {
            services.AddScoped<IInvitationDelivery, NotConfiguredInvitationDelivery>();
        }

        return services;
    }

    public static IServiceCollection AddStaffBootstrap(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BootstrapOptions>()
            .Bind(configuration.GetSection(BootstrapOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<BootstrapOptions>, BootstrapOptionsValidator>());

        services.AddScoped<StaffBootstrapper>();
        services.AddHostedService<StaffBootstrapHostedService>();

        return services;
    }
}
