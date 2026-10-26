using System.Collections.Concurrent;
using System.Reflection;
using Autofac.Core;

namespace TripleSix.Core.AutofacModules
{
    /// <summary>
    /// <see cref="DefaultPropertySelector"/> (ghi đè giá trị đã gán) có cache kết quả theo property.
    /// Autofac đọc CustomAttributeData của từng property mỗi lần tạo instance, trong khi kết quả chỉ phụ thuộc property.
    /// </summary>
    internal sealed class CachedPropertySelector : DefaultPropertySelector
    {
        private static readonly ConcurrentDictionary<PropertyInfo, bool> _injectPropertyCache = new();

        private CachedPropertySelector()
            : base(preserveSetValues: false)
        {
        }

        /// <summary>
        /// Instance dùng chung.
        /// </summary>
        public static CachedPropertySelector Instance { get; } = new();

        /// <inheritdoc/>
        public override bool InjectProperty(PropertyInfo propertyInfo, object instance)
        {
            if (propertyInfo == null) return false;
            if (_injectPropertyCache.TryGetValue(propertyInfo, out var inject)) return inject;

            // preserveSetValues = false nên lớp cha không đọc instance, kết quả cache được theo property
            inject = base.InjectProperty(propertyInfo, instance);
            _injectPropertyCache.TryAdd(propertyInfo, inject);
            return inject;
        }
    }
}
