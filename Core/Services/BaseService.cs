using System.Diagnostics;
using System.Runtime.CompilerServices;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TripleSix.Core.Helpers;

namespace TripleSix.Core.Services
{
    /// <summary>
    /// Service cơ bản.
    /// </summary>
    public abstract class BaseService
        : IService
    {
        /// <summary>
        /// <see cref="IConfiguration"/>.
        /// </summary>
        public IConfiguration Configuration { get; set; }

        /// <summary>
        /// <see cref="IMapper"/>.
        /// </summary>
        public IMapper Mapper { get; set; }

        /// <summary>
        /// <see cref="IHttpContextAccessor"/>.
        /// </summary>
        public IHttpContextAccessor? HttpContextAccessor { get; set; }

        /// <summary>
        /// <see cref="ILogger"/>.
        /// </summary>
        public ILogger<IService> Logger { get; set; }

        /// <summary>
        /// Service Provider.
        /// </summary>
        public IServiceProvider ServiceProvider { get; set; }

        /// <summary>
        /// Map đối tượng sang DTO đích (tự động gọi FromEntity nếu DTO triển khai IMapFromEntityDto).
        /// </summary>
        /// <typeparam name="TSource">Kiểu thực thể nguồn.</typeparam>
        /// <typeparam name="TResult">Kiểu DTO đích.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <returns>Đối tượng DTO kết quả.</returns>
        public virtual Task<TResult> MapData<TSource, TResult>(TSource source)
            where TResult : class
        {
            return Mapper.MapData<TSource, TResult>(source, ServiceProvider);
        }

        /// <summary>
        /// Map danh sách đối tượng sang danh sách DTO đích (tự động gọi FromEntity nếu DTO triển khai IMapFromEntityDto).
        /// </summary>
        /// <typeparam name="TSource">Kiểu thực thể nguồn.</typeparam>
        /// <typeparam name="TResult">Kiểu DTO đích.</typeparam>
        /// <param name="source">Danh sách dữ liệu nguồn.</param>
        /// <returns>Danh sách DTO kết quả.</returns>
        public virtual Task<List<TResult>> MapData<TSource, TResult>(IEnumerable<TSource> source)
            where TResult : class
        {
            return Mapper.MapData<TSource, TResult>(source, ServiceProvider);
        }

        /// <summary>
        /// Tạo activity để trace cho method hiện tại.
        /// </summary>
        /// <param name="callerName">Tên hàm đang xử lý.</param>
        /// <returns><see cref="Activity"/>.</returns>
        internal static Activity? StartTraceMethodActivity([CallerMemberName] string callerName = "")
        {
            return Activity.Current?.Source.StartActivity($"Core.{callerName}");
        }
    }
}
