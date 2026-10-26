using System.Collections.Concurrent;
using System.ComponentModel;
using Autofac;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using TripleSix.Core.Exceptions;
using TripleSix.Core.Validation;

namespace TripleSix.Core.Types
{
    /// <summary>
    /// DTO cơ bản.
    /// </summary>
    public abstract class BaseDto : IDto
    {
        // Validator chỉ đọc sau khi dựng nên dùng chung theo kiểu DTO, tránh quét assembly + dựng lại rule mỗi request.
        private static readonly ConcurrentDictionary<Type, IValidator?> _defaultValidators = new();

        private readonly HashSet<string> _propertyTracking = new();

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Occurs when a property value changes.
        /// </summary>
        /// <param name="propertyName">Name of property.</param>
        public virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            SetPropertyChanged(propertyName, true);
        }

        /// <inheritdoc/>
        public ValidationResult Validate(HttpContext? httpContext = default, IValidator? validator = default, bool throwOnFailures = true)
        {
            validator ??= GetDefaultValidator();
            if (validator == null) return new ValidationResult();

            var context = ValidationContext<IDto>.CreateWithOptions(this, options => { if (throwOnFailures) options.ThrowOnFailures(); });
            context.RootContextData[nameof(HttpContext)] = httpContext;

            var result = validator.Validate(context);
            if (!result.IsValid) return result;

            result = new ValidationResult();
            OnValidate(ref result, httpContext);
            if (!result.IsValid && throwOnFailures)
            {
                throw new InputInvalidException(result.Errors.Select(x => new InputInvalidItem
                {
                    ErrorCode = x.ErrorCode,
                    FieldName = x.PropertyName,
                    ErrorMessage = x.ErrorMessage,
                }));
            }

            return result;
        }

        /// <inheritdoc/>
        public virtual bool IsAnyPropertyChanged()
        {
            return _propertyTracking.Any();
        }

        /// <inheritdoc/>
        public virtual bool IsPropertyChanged(string name)
        {
            return _propertyTracking.Any(x => x == name);
        }

        /// <inheritdoc/>
        public virtual string[] PropertiesChanged()
        {
            return _propertyTracking.ToArray();
        }

        /// <inheritdoc/>
        public virtual void SetPropertyChanged(string name, bool value)
        {
            if (value) _propertyTracking.Add(name);
            else _propertyTracking.RemoveWhere(x => x == name);
        }

        /// <summary>
        /// Lấy IValidator mặc định.
        /// </summary>
        /// <returns><see cref="IValidator"/>.</returns>
        internal IValidator? GetDefaultValidator()
        {
            return _defaultValidators.GetOrAdd(GetType(), CreateDefaultValidator);
        }

        /// <summary>
        /// Hàm kiểm tra và xử lý dữ liệu DTO.
        /// </summary>
        /// <param name="validationResult"><see cref="ValidationResult"/>.</param>
        /// <param name="httpContext"><see cref="HttpContext"/>.</param>
        protected virtual void OnValidate(ref ValidationResult validationResult, HttpContext? httpContext)
        {
        }

        private static IValidator? CreateDefaultValidator(Type dtoType)
        {
            var validatorTypes = dtoType.Assembly
                .GetExportedTypes()
                .Where(x => !x.IsAbstract)
                .Where(x => x.GetInterfaces().Any(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IValidator<>) &&
                    i.GetGenericArguments()[0] == dtoType));
            if (validatorTypes.Count() > 1)
                throw new Exception($"More than one validator found for {dtoType.Name}");

            var validatorType = !validatorTypes.Any()
                ? typeof(BaseValidator<>).MakeGenericType(dtoType)
                : validatorTypes.First();

            return Activator.CreateInstance(validatorType) as IValidator;
        }
    }
}
