using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ConsultasPlan.Configuration;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using ConsultasPlan.Security;
using ConsultasPlan.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace ConsultasPlan.Web;

public static class ConfiguracionServicios
{
    public static IServiceCollection AgregarOpciones(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AgregarOpcionesValidadas<PersistenciaOptions>(configuration, PersistenciaOptions.Seccion)
            .AgregarOpcionesValidadas<JwtOptions>(configuration, JwtOptions.Seccion)
            .AgregarOpcionesValidadas<CorsOptions>(configuration, CorsOptions.Seccion)
            .AgregarOpcionesValidadas<AgendaOptions>(configuration, AgendaOptions.Seccion)
            .AgregarOpcionesValidadas<CupoConsultasOptions>(configuration, CupoConsultasOptions.Seccion)
            .AgregarOpcionesValidadas<LimiteLoginOptions>(configuration, LimiteLoginOptions.Seccion)
            .AgregarOpcionesValidadas<LimitesApiOptions>(configuration, LimitesApiOptions.Seccion)
            .AgregarOpcionesValidadas<ProxyOptions>(configuration, ProxyOptions.Seccion)
            .AgregarOpcionesValidadas<UsuariosInicialesOptions>(configuration, UsuariosInicialesOptions.Seccion);

    public static IServiceCollection AgregarPersistencia(this IServiceCollection services, IConfiguration configuration)
    {
        var persistencia = configuration.ObtenerOpcionesValidadas<PersistenciaOptions>(PersistenciaOptions.Seccion);
        services.AddDbContext<AppDbContext>(options => options
            .UseSqlite(persistencia.CadenaConexion)
            .EnableSensitiveDataLogging(false)
            .EnableDetailedErrors(false));
        services.AddScoped<InicializadorBaseDeDatos>();
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
        return services;
    }

    public static IServiceCollection AgregarServiciosDeNegocio(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRelojNegocio, RelojNegocio>();
        services.AddScoped<ICupoConsultasService, CupoConsultasService>();
        services.AddScoped<IConsultaService, ConsultaService>();
        services.AddScoped<IAfiliadoService, AfiliadoService>();
        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddValidatorsFromAssemblyContaining<Program>();
        return services;
    }

    public static IServiceCollection AgregarSeguridad(this IServiceCollection services, IConfiguration configuration, IHostEnvironment entorno)
    {
        var jwt = configuration.ObtenerOpcionesValidadas<JwtOptions>(JwtOptions.Seccion);

        services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
        services.AddSingleton<IGeneradorTokenJwt, GeneradorTokenJwt>();
        services.AddMemoryCache();
        services.AddSingleton<IControlIntentosLogin, ControlIntentosLogin>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = !entorno.IsDevelopment();
                options.IncludeErrorDetails = false;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = GeneradorTokenJwt.CrearClave(jwt.SigningKey),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimsJwt.NombreUsuario,
                    RoleClaimType = ClaimsJwt.Rol
                };
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async contexto =>
                    {
                        contexto.HandleResponse();
                        await FabricaProblemas.EscribirAsync(contexto.HttpContext, StatusCodes.Status401Unauthorized,
                            TitulosProblema.NoAutenticado, MensajesHttp.NoAutenticado, CodigosHttp.NoAutenticado);
                    },
                    OnForbidden = contexto => FabricaProblemas.EscribirAsync(contexto.HttpContext, StatusCodes.Status403Forbidden,
                        TitulosProblema.SinPermisos, MensajesHttp.SinPermisos, CodigosHttp.SinPermisos)
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(PoliticasAutorizacion.SoloAdministrador, policy => policy.RequireRole(Roles.Administrador));

        return services;
    }

    public static IServiceCollection AgregarCors(this IServiceCollection services, IConfiguration configuration)
    {
        var cors = configuration.ObtenerOpcionesValidadas<CorsOptions>(CorsOptions.Seccion);
        services.AddCors(options => options.AddPolicy(CorsOptions.NombrePolitica, policy => policy
            .WithOrigins(cors.OrigenesPermitidos)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
            .WithHeaders("Authorization", "Content-Type", "Accept")
            .SetPreflightMaxAge(TimeSpan.FromSeconds(cors.SegundosCachePreflight))));
        return services;
    }

    public static IServiceCollection AgregarLimiteDeSolicitudes(this IServiceCollection services, IConfiguration configuration)
    {
        var limite = configuration.ObtenerOpcionesValidadas<LimiteLoginOptions>(LimiteLoginOptions.Seccion);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (contexto, _) => new ValueTask(FabricaProblemas.EscribirAsync(contexto.HttpContext,
                StatusCodes.Status429TooManyRequests, TitulosProblema.DemasiadasSolicitudes,
                MensajesHttp.DemasiadasSolicitudes, CodigosHttp.DemasiadasSolicitudes));
            options.AddPolicy(LimiteLoginOptions.NombrePolitica, contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limite.IntentosPorVentana,
                    Window = TimeSpan.FromSeconds(limite.VentanaSegundos),
                    QueueLimit = 0
                }));
        });
        return services;
    }

    public static IServiceCollection AgregarSoporteDeProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var proxy = configuration.ObtenerOpcionesValidadas<ProxyOptions>(ProxyOptions.Seccion);
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            foreach (var direccion in proxy.Direcciones)
            {
                options.KnownProxies.Add(direccion);
            }
        });
        return services;
    }

    public static IServiceCollection AgregarApi(this IServiceCollection services)
    {
        services.AddRouting(options => options.LowercaseUrls = true);
        services.AddProblemDetails(options => options.CustomizeProblemDetails = contexto =>
            contexto.ProblemDetails.Extensions[ExtensionesProblema.TraceId] =
                System.Diagnostics.Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<ManejadorGlobalDeExcepciones>();

        services.AddControllers(options =>
            {
                options.Filters.Add<FiltroDeValidacion>();
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                var mensajes = options.ModelBindingMessageProvider;
                mensajes.SetAttemptedValueIsInvalidAccessor((_, _) => MensajesHttp.FormatoInvalido);
                mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => MensajesHttp.FormatoInvalido);
                mensajes.SetValueIsInvalidAccessor(_ => MensajesHttp.FormatoInvalido);
                mensajes.SetValueMustBeANumberAccessor(_ => MensajesHttp.FormatoInvalido);
                mensajes.SetValueMustNotBeNullAccessor(_ => MensajesHttp.FormatoInvalido);
                mensajes.SetMissingRequestBodyRequiredValueAccessor(() => MensajesHttp.CuerpoObligatorio);
            })
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = RespuestasDeValidacion.Crear)
            .AddJsonOptions(options =>
            {
                options.AllowInputFormatterExceptionMessages = false;
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            });

        return services;
    }

    public static IServiceCollection AgregarDocumentacionApi(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Consultas de Afiliados API", Version = "v1" });
            var esquema = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = JwtBearerDefaults.AuthenticationScheme.ToLowerInvariant(),
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Token JWT obtenido en POST /auth/login",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme }
            };
            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, esquema);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = [] });
        });
        return services;
    }
}
