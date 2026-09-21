using AutoMapper;
using TripleSix.Core.Entities;
using TripleSix.Core.Types;

namespace TripleSix.Core.Helpers
{
    /// <summary>
    /// Helper xử lý Mapper.
    /// </summary>
    public static class MapperHelper
    {
        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options.
        /// </summary>
        /// <typeparam name="TDestination">Destination type to create.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static TDestination MapData<TDestination>(
            this IMapper mapper,
            object source,
            Action<IMappingOperationOptions<object, TDestination>>? opts = null)
            where TDestination : class
        {
            if (source.GetType() == typeof(TDestination))
                return (TDestination)source;

            opts ??= _ => { };
            return mapper.Map(source, opts);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options.
        /// </summary>
        /// <typeparam name="TSource">Source type to map.</typeparam>
        /// <typeparam name="TDestination">Destination type to create.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static TDestination MapData<TSource, TDestination>(
            this IMapper mapper,
            TSource source,
            Action<IMappingOperationOptions<TSource, TDestination>>? opts = null)
            where TDestination : class
        {
#pragma warning disable CS8603 // Possible null reference return.
            if (typeof(TSource) == typeof(TDestination))
                return source as TDestination;
#pragma warning restore CS8603 // Possible null reference return.

            opts ??= _ => { };
            return mapper.Map(source, opts);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with FromEntity support if available.
        /// </summary>
        /// <typeparam name="TSource">Source type to map from.</typeparam>
        /// <typeparam name="TDestination">Destination type to create.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="serviceProvider">Service provider.</param>
        /// <returns>Mapped destination object.</returns>
        public static async Task<TDestination> MapData<TSource, TDestination>(
            this IMapper mapper,
            TSource source,
            IServiceProvider serviceProvider)
            where TDestination : class
        {
            if (source == null) return null!;

            if (typeof(IEntity).IsAssignableFrom(typeof(TSource)))
            {
                var mapInterface = typeof(IMapFromEntityDto<>).MakeGenericType(typeof(TSource));
                if (mapInterface.IsAssignableFrom(typeof(TDestination)))
                {
                    var mapMethod = mapInterface.GetMethod(nameof(IMapFromEntityDto<IEntity>.FromEntity));
                    if (mapMethod != null)
                    {
                        var result = Activator.CreateInstance<TDestination>();
                        var task = mapMethod.Invoke(result, [serviceProvider, source]) as Task;
                        if (task != null)
                        {
                            await task;
                            return result;
                        }
                    }
                }
            }

            return mapper.MapData<TDestination>(source);
        }

        /// <summary>
        /// Execute a mapping from the source enumerable to a new list of destination objects with FromEntity support if available.
        /// </summary>
        /// <typeparam name="TSource">Source type to map from.</typeparam>
        /// <typeparam name="TDestination">Destination type to create.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source objects to map from.</param>
        /// <param name="serviceProvider">Service provider.</param>
        /// <returns>Mapped destination list.</returns>
        public static async Task<List<TDestination>> MapData<TSource, TDestination>(
            this IMapper mapper,
            IEnumerable<TSource> source,
            IServiceProvider serviceProvider)
            where TDestination : class
        {
            if (source == null) return [];

            if (typeof(IEntity).IsAssignableFrom(typeof(TSource)))
            {
                var mapInterface = typeof(IMapFromEntityDto<>).MakeGenericType(typeof(TSource));
                if (mapInterface.IsAssignableFrom(typeof(TDestination)))
                {
                    var mapMethod = mapInterface.GetMethod(nameof(IMapFromEntityDto<IEntity>.FromEntity));
                    if (mapMethod != null)
                    {
                        var items = new List<TDestination>();
                        foreach (var entity in source)
                        {
                            var item = Activator.CreateInstance<TDestination>();
                            var task = mapMethod.Invoke(item, [serviceProvider, entity]) as Task;
                            if (task != null) await task;
                            items.Add(item);
                        }

                        return items;
                    }
                }
            }

            return mapper.MapData<List<TDestination>>(source);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options.
        /// </summary>
        /// <typeparam name="TSource">Source type to map.</typeparam>
        /// <typeparam name="TDestination">Destination type to create.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="destination">Destination object to create.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static TDestination MapData<TSource, TDestination>(
            this IMapper mapper,
            TSource source,
            TDestination destination,
            Action<IMappingOperationOptions<TSource, TDestination>>? opts = null)
            where TDestination : class
        {
#pragma warning disable CS8603 // Possible null reference return.
            if (typeof(TSource) == typeof(TDestination))
                return source as TDestination;
#pragma warning restore CS8603 // Possible null reference return.

            opts ??= _ => { };
            return mapper.Map(source, destination, opts);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options.
        /// </summary>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="sourceType">Source type to map from.</param>
        /// <param name="destinationType">Destination type to create.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static object MapData(
            this IMapper mapper,
            object source,
            Type sourceType,
            Type destinationType,
            Action<IMappingOperationOptions<object, object>>? opts = null)
        {
            if (sourceType == destinationType)
                return source;

            opts ??= _ => { };
            return mapper.Map(source, sourceType, destinationType, opts);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options.
        /// </summary>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="destination">Destination object to create.</param>
        /// <param name="sourceType">Source type to map from.</param>
        /// <param name="destinationType">Destination type to create.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static object MapData(
            this IMapper mapper,
            object source,
            object destination,
            Type sourceType,
            Type destinationType,
            Action<IMappingOperationOptions<object, object>>? opts = null)
        {
            if (sourceType == destinationType) return source;

            opts ??= _ => { };
            return mapper.Map(source, destination, sourceType, destinationType, opts);
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options, only map property changed.
        /// </summary>
        /// <typeparam name="TDestination">Destination type to update.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="destination">Destination object to update.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static TDestination MapUpdate<TDestination>(
            this IMapper mapper,
            object source,
            TDestination destination,
            Action<IMappingOperationOptions<object, TDestination>>? opts = null)
            where TDestination : class
        {
            return mapper.Map(source, destination, context =>
            {
                context.Items["mapPropertyChangedOnly"] = "true";
                opts?.Invoke(context);
            });
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options, only map property changed.
        /// </summary>
        /// <typeparam name="TSource">Source type to map.</typeparam>
        /// <typeparam name="TDestination">Destination type to update.</typeparam>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="destination">Destination object to update.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static TDestination MapUpdate<TSource, TDestination>(
            this IMapper mapper,
            TSource source,
            TDestination destination,
            Action<IMappingOperationOptions<TSource, TDestination>>? opts = null)
            where TSource : class, IDto
            where TDestination : class
        {
            return mapper.Map(source, destination, context =>
            {
                context.Items["mapPropertyChangedOnly"] = "true";
                opts?.Invoke(context);
            });
        }

        /// <summary>
        /// Execute a mapping from the source object to a new destination object with supplied mapping options, only map property changed.
        /// </summary>
        /// <param name="mapper"><see cref="IMapper"/>.</param>
        /// <param name="source">Source object to map from.</param>
        /// <param name="destination">Destination object to update.</param>
        /// <param name="sourceType">Source type to map from.</param>
        /// <param name="destinationType">Destination type to create.</param>
        /// <param name="opts">Mapping options.</param>
        /// <returns>Mapped destination object.</returns>
        public static object MapUpdate(
            this IMapper mapper,
            object source,
            object destination,
            Type sourceType,
            Type destinationType,
            Action<IMappingOperationOptions<object, object>>? opts = null)
        {
            return mapper.Map(source, destination, sourceType, destinationType, context =>
            {
                context.Items["mapPropertyChangedOnly"] = "true";
                opts?.Invoke(context);
            });
        }
    }
}