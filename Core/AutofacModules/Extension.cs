using System.Reflection;
using Autofac;
using Autofac.Builder;
using Autofac.Core;
using Autofac.Extras.DynamicProxy;
using Autofac.Features.Scanning;
using AutoMapper;
using AutoMapper.Extensions.ExpressionMapping;
using Microsoft.AspNetCore.Http;
using TripleSix.Core.Appsettings;
using TripleSix.Core.DataContext;
using TripleSix.Core.Hangfire;
using TripleSix.Core.Helpers;
using TripleSix.Core.Identity;
using TripleSix.Core.Mappers;
using TripleSix.Core.Repositories;
using TripleSix.Core.Services;
using TripleSix.Core.Types;
using TripleSix.Core.WebApi;

namespace TripleSix.Core.AutofacModules
{
    /// <summary>
    /// Extension.
    /// </summary>
    public static class Extension
    {
        // Khóa metadata Autofac.Extras.DynamicProxy (7.1.0) dùng cho interceptor khai báo bằng [Intercept].
        // Có khóa này thì thư viện không đọc lại attribute mỗi lần tạo service; khóa đổi tên thì chỉ quay về cách cũ.
        private const string AttributeInterceptorsMetadataKey = "Autofac.Extras.DynamicProxy.RegistrationExtensions.AttributeInterceptorsPropertyName";

        /// <summary>
        /// Đăng ký các auto injection dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các service để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllAutoInjection(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<IAutoInjection>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces();
        }

        /// <summary>
        /// Đăng ký các Identity Context dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <typeparam name="TIdentityContext">Class Identity Context sử dụng.</typeparam>
        /// <param name="builder">Container builder.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<TIdentityContext, ConcreteReflectionActivatorData, SingleRegistrationStyle> RegisterIdentityContext<TIdentityContext>(
            this ContainerBuilder builder)
            where TIdentityContext : IIdentityContext
        {
            return builder.RegisterType<TIdentityContext>()
                .WithParameter(new ResolvedParameter(
                    (p, c) => p.ParameterType == typeof(HttpContext),
                    (p, c) => c.Resolve<IHttpContextAccessor>().HttpContext!))
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces()
                .AsSelf();
        }

        /// <summary>
        /// Đăng ký các appsetting dưới dạng SingleInstance.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các appsetting để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllAppsetting(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            return builder.RegisterAssemblyTypes(assembly, Assembly.GetExecutingAssembly())
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<BaseAppsetting>())
                .SingleInstance()
                .AsSelf();
        }

        /// <summary>
        /// Đăng ký các mapper dưới dạng InstancePerLifetimeScope với IMapper.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các mapper và dto để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<IMapper, SimpleActivatorData, SingleRegistrationStyle> RegisterAllMapper(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<BaseMapper>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .SingleInstance()
                .AsSelf();

            builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableToGenericType(typeof(IMappingAction<,>)))
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .AsSelf();

            builder.Register(c => new MapperConfiguration(
                config =>
                {
                    config.AddExpressionMapping();

                    config.AddProfile(new DefaultMapper(assembly));
                    var mappers = assembly.GetExportedTypes()
                        .Where(x => !x.IsAbstract)
                        .Where(x => x.IsAssignableTo<BaseMapper>());
                    config.AddProfiles(mappers.Select(t => c.Resolve(t) as Profile));
                })).SingleInstance().AsSelf();

            return builder.Register(c =>
            {
                var context = c.Resolve<IComponentContext>();
                var config = context.Resolve<MapperConfiguration>();
                return config.CreateMapper(context.Resolve);
            }).InstancePerLifetimeScope()
                .As<IMapper>();
        }

        /// <summary>
        /// Đăng ký các repository dưới dạng InstancePerLifetimeScope với class khai báo.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các repository để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllRepository(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<IRepository>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces();
        }

        /// <summary>
        /// Đăng ký các service dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các service để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllService(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            builder.Register(c => new ServiceInterceptor())
                .SingleInstance();

            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<IService>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .EnableInterfaceInterceptors()
                .InterceptedBy(typeof(ServiceInterceptor))
                .WithMetadata(AttributeInterceptorsMetadataKey, t => GetAttributeInterceptorServices(t))
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces();
        }

        /// <summary>
        /// Đăng ký các DbContext dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <typeparam name="TDbContext">Kiểu DbContext.</typeparam>
        /// <param name="builder">Container builder.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<TDbContext, ConcreteReflectionActivatorData, SingleRegistrationStyle> RegisterDbContext<TDbContext>(
            this ContainerBuilder builder)
            where TDbContext : notnull, BaseDbContext
        {
            return builder.RegisterType<TDbContext>()
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces();
        }

        /// <summary>
        /// Đăng ký các controller dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các controller để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllController(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            builder.RegisterAssemblyOpenGenericTypes(assembly)
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableToGenericType(typeof(IControllerEndpoint<,>)))
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true);
            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<BaseController>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope();
        }

        /// <summary>
        /// Đăng ký các core của hangfire.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        public static void RegisterHangfireCore(
            this ContainerBuilder builder)
        {
            builder.Register(c => new HangfireExternalCaller())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope();
        }

        /// <summary>
        /// Đăng ký startup của hangfire.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các controller để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterHangfireStartup(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            builder.RegisterType<HangfireServerManager>()
               .As<IHangfireServerManager>()
               .SingleInstance()
               .PropertiesAutowired();

            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<HangfireBaseStartup>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .As<HangfireBaseStartup>();
        }

        /// <summary>
        /// Đăng ký các data initializer dưới dạng InstancePerLifetimeScope.
        /// </summary>
        /// <param name="builder">Container builder.</param>
        /// <param name="assembly">Assembly chứa các data initializer để scan.</param>
        /// <returns>Registration builder cho phép tiếp tục cấu hình.</returns>
        public static IRegistrationBuilder<object, ScanningActivatorData, DynamicRegistrationStyle> RegisterAllDataInitializer(
            this ContainerBuilder builder,
            Assembly assembly)
        {
            return builder.RegisterAssemblyTypes(assembly)
                .PublicOnly()
                .Where(x => !x.IsAbstract)
                .Where(x => x.IsAssignableTo<BaseDataInitializer>())
                .PropertiesAutowired(CachedPropertySelector.Instance, allowCircularDependencies: true)
                .InstancePerLifetimeScope()
                .AsSelf();
        }

        /// <summary>
        /// Lấy interceptor khai báo bằng [Intercept] trên class và các interface, cùng thứ tự Autofac.Extras.DynamicProxy.
        /// </summary>
        /// <param name="implType">Kiểu service.</param>
        /// <returns>Danh sách interceptor service.</returns>
        private static object GetAttributeInterceptorServices(Type implType)
        {
            if (!implType.IsClass) return Array.Empty<Service>();

            return implType.GetCustomAttributes(typeof(InterceptAttribute), inherit: true)
                .Concat(implType.GetInterfaces().SelectMany(i => i.GetCustomAttributes(typeof(InterceptAttribute), inherit: true)))
                .Cast<InterceptAttribute>()
                .Select(x => x.InterceptorService)
                .ToArray();
        }
    }
}