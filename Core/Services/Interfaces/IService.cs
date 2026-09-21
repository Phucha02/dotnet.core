namespace TripleSix.Core.Services
{
    /// <summary>
    /// Service cơ bản.
    /// </summary>
    public interface IService
    {
        /// <summary>
        /// Map đối tượng sang DTO đích (tự động gọi FromEntity nếu DTO triển khai IMapFromEntityDto).
        /// </summary>
        /// <typeparam name="TSource">Kiểu thực thể nguồn.</typeparam>
        /// <typeparam name="TResult">Kiểu DTO đích.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <returns>Đối tượng DTO kết quả.</returns>
        Task<TResult> MapData<TSource, TResult>(TSource source)
            where TResult : class;

        /// <summary>
        /// Map danh sách đối tượng sang danh sách DTO đích (tự động gọi FromEntity nếu DTO triển khai IMapFromEntityDto).
        /// </summary>
        /// <typeparam name="TSource">Kiểu thực thể nguồn.</typeparam>
        /// <typeparam name="TResult">Kiểu DTO đích.</typeparam>
        /// <param name="source">Danh sách dữ liệu nguồn.</param>
        /// <returns>Danh sách DTO kết quả.</returns>
        Task<List<TResult>> MapData<TSource, TResult>(IEnumerable<TSource> source)
            where TResult : class;
    }
}
