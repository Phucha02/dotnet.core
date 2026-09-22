#pragma warning disable SA1009 // Closing parenthesis should be spaced correctly

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using TripleSix.Core.Helpers;
using TripleSix.Core.Types;

namespace TripleSix.Core.WebApi
{
    /// <summary>
    /// Describe operation filter.
    /// </summary>
    public class DescribeOperationFilter : IOperationFilter
    {
        /// <inheritdoc/>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.ApiDescription.ActionDescriptor is not ControllerActionDescriptor controllerDescriptor) return;
            var baseController = controllerDescriptor.ControllerTypeInfo.BaseType;
            if (baseController is null) return;
            var methodInfo = controllerDescriptor.MethodInfo;
            if (methodInfo == null) return;

            #region [parameter]

            operation.Parameters.Clear();
            operation.RequestBody = new OpenApiRequestBody();
            foreach (var parameterDescription in context.ApiDescription.ParameterDescriptions)
            {
                if (parameterDescription.Type == null) continue;

                var parameterLocation = parameterDescription.Source.DisplayName;
                if (parameterLocation == "ModelBinding") parameterLocation = "Query";

                if (parameterLocation == "Body")
                {
                    if (!operation.RequestBody.Content.ContainsKey("application/json"))
                        operation.RequestBody.Content.Add("application/json", new OpenApiMediaType());
                    var bodyContent = operation.RequestBody.Content["application/json"];

                    bodyContent.Schema = context.SchemaGenerator.GenerateSchema(parameterDescription.Type, context.SchemaRepository);
                    bodyContent.Schema.Nullable = false;
                }
                else if (parameterLocation == "FormFile")
                {
                    if (!operation.RequestBody.Content.ContainsKey("multipart/form-data"))
                        operation.RequestBody.Content.Add("multipart/form-data", new OpenApiMediaType());
                    var bodyContent = operation.RequestBody.Content["multipart/form-data"];

                    bodyContent.Schema = context.SchemaGenerator.GenerateSchema(parameterDescription.ParameterDescriptor.ParameterType, context.SchemaRepository);
                    bodyContent.Schema.Nullable = false;
                }
                else
                {
                    var location = parameterLocation switch
                    {
                        "Path" => ParameterLocation.Path,
                        "Header" => ParameterLocation.Header,
                        _ => ParameterLocation.Query,
                    };

                    if (parameterDescription.ModelMetadata?.IsComplexType == true)
                    {
                        AddParametersFromComplexType(operation, context, parameterDescription.Type, location);
                    }
                    else
                    {
                        var modelType = parameterDescription.ModelMetadata?.ContainerType;
                        var propertyInfo = parameterDescription.PropertyInfo();
                        var parameterInfo = (parameterDescription.ParameterDescriptor as ControllerParameterDescriptor)?.ParameterInfo;

                        var propertyLocation = location;
                        if (propertyInfo?.GetCustomAttribute<FromHeaderAttribute>() != null || parameterInfo?.GetCustomAttribute<FromHeaderAttribute>() != null)
                            propertyLocation = ParameterLocation.Header;
                        else if (propertyInfo?.GetCustomAttribute<FromQueryAttribute>() != null || parameterInfo?.GetCustomAttribute<FromQueryAttribute>() != null)
                            propertyLocation = ParameterLocation.Query;
                        else if (propertyInfo?.GetCustomAttribute<FromRouteAttribute>() != null || parameterInfo?.GetCustomAttribute<FromRouteAttribute>() != null)
                            propertyLocation = ParameterLocation.Path;

                        var customName = parameterDescription.BindingInfo?.BinderModelName
                            ?? parameterDescription.ModelMetadata?.BinderModelName
                            ?? propertyInfo?.GetCustomAttributes().OfType<IModelNameProvider>().FirstOrDefault(x => x.Name.IsNotNullOrEmpty())?.Name
                            ?? propertyInfo?.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                            ?? propertyInfo?.GetCustomAttribute<Newtonsoft.Json.JsonPropertyAttribute>()?.PropertyName
                            ?? parameterInfo?.GetCustomAttributes().OfType<IModelNameProvider>().FirstOrDefault(x => x.Name.IsNotNullOrEmpty())?.Name;

                        var parameterName = customName.IsNotNullOrEmpty()
                            ? customName
                            : parameterDescription.Name.Split(".").Select(x => x.ToCamelCase()).ToString(".");

                        if (operation.Parameters.Any(p => p.Name == parameterName && p.In == propertyLocation))
                            continue;

                        var parameter = new OpenApiParameter
                        {
                            In = propertyLocation,
                            Name = parameterName,
                            Schema = context.SchemaGenerator.GenerateSchema(parameterDescription.Type, context.SchemaRepository),
                        };

                        parameter.Required = parameter.In == ParameterLocation.Path ||
                                (propertyInfo?.GetCustomAttribute<RequiredAttribute>() != null && parameter.Schema.Default is OpenApiNull) ||
                                (parameterInfo?.GetCustomAttribute<RequiredAttribute>() != null && parameter.Schema.Default is OpenApiNull);

                        if (propertyInfo != null || parameterInfo != null)
                        {
                            var displayName = propertyInfo?.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName.ToTitleCase()
                                ?? parameterInfo?.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName.ToTitleCase();
                            if (displayName.IsNullOrEmpty() && modelType != null && modelType.IsAssignableToGenericType(typeof(IEntityQueryableDto<>)) && propertyInfo != null)
                            {
                                displayName = modelType.GetInterfaces()
                                    .FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEntityQueryableDto<>))?
                                    .GenericTypeArguments[0].GetProperty(propertyInfo.Name)?
                                    .GetCustomAttribute<CommentAttribute>()?.Comment;
                                if (displayName.IsNotNullOrEmpty()) displayName = "Lọc theo " + displayName;
                            }

                            var description = propertyInfo?.GetCustomAttribute<DescriptionAttribute>()?.Description.ToTitleCase()
                                ?? parameterInfo?.GetCustomAttribute<DescriptionAttribute>()?.Description.ToTitleCase();
                            var docDesc = new[] { displayName, description }.Where(x => x.IsNotNullOrEmpty()).ToString("<br/>");
                            if (docDesc.IsNotNullOrEmpty())
                                parameter.Description = docDesc;
                        }

                        operation.Parameters.Add(parameter);
                    }
                }
            }

            if (operation.RequestBody.Content.Count == 0)
                operation.RequestBody = null;
            else
                operation.RequestBody.Required = true;

            #endregion

            #region [response]

            var returnType = methodInfo.ReturnType;
            returnType = returnType != null && returnType.IsSubclassOfOpenGeneric(typeof(Task<>))
                ? returnType.GetGenericArguments()[0]
                : typeof(SuccessResult);

            var responseType = new OpenApiMediaType();
            responseType.Schema = context.SchemaGenerator.GenerateSchema(returnType, context.SchemaRepository);

            var successResponse = new OpenApiResponse { Description = "Success" };
            successResponse.Content.Add("application/json", responseType);
            operation.Responses["200"] = successResponse;

            #endregion

            #region [authorization]

            var authorizeAttr = methodInfo.GetCustomAttribute<AuthorizeAttribute>(true)
                ?? controllerDescriptor.ControllerTypeInfo.GetCustomAttribute<AuthorizeAttribute>(true);

            if (authorizeAttr != null)
            {
                var requireScopes = new HashSet<string>();
                var requireIssuers = new HashSet<string>();

                var requireScopeAttrs = methodInfo.GetCustomAttributes<RequireScope>(true).ToList();
                requireScopeAttrs.AddRange(controllerDescriptor.ControllerTypeInfo.GetCustomAttributes<RequireScope>(true));
                foreach (var requireScopeAttr in requireScopeAttrs)
                {
                    var scope = requireScopeAttr.Arguments?[0].ToString();
                    if (scope.IsNullOrEmpty()) continue;
                    requireScopes.Add(scope);
                }

                var requireScopeTransformerAttrs = methodInfo.GetCustomAttributes(typeof(RequireScope<>), true).ToList();
                foreach (var requireScopeTransformerAttr in requireScopeTransformerAttrs)
                {
                    var typeFilter = requireScopeTransformerAttr as TypeFilterAttribute;
                    var inputScope = typeFilter?.Arguments?[0] as string;
                    if (inputScope.IsNullOrEmpty()) continue;
                    if (Activator.CreateInstance(requireScopeTransformerAttr.GetType().GetGenericArguments()[0]) is not IScopeTransformer transformer)
                        continue;

                    requireScopes.Add(transformer.Transform(inputScope, controllerDescriptor));
                }

                var requireAnyScopeAttrs = methodInfo.GetCustomAttributes<RequireAnyScope>(true).ToList();
                requireAnyScopeAttrs.AddRange(controllerDescriptor.ControllerTypeInfo.GetCustomAttributes<RequireAnyScope>(true));
                foreach (var requireScopeAttr in requireAnyScopeAttrs)
                {
                    var scopes = requireScopeAttr.Arguments?.SelectMany(x => (string[])x);
                    if (scopes.IsNullOrEmpty()) continue;

                    if (scopes.Count() == 1) requireScopes.Add(scopes.First());
                    else requireScopes.Add($"[{scopes.ToString(", ")}]");
                }

                var requireAnyScopeTransformerAttrs = methodInfo.GetCustomAttributes(typeof(RequireAnyScope<>), true).ToList();
                foreach (var requireAnyScopeTransformerAttr in requireAnyScopeTransformerAttrs)
                {
                    var typeFilter = requireAnyScopeTransformerAttr as TypeFilterAttribute;
                    var inputScopes = typeFilter?.Arguments?.SelectMany(x => (string[])x);
                    if (inputScopes.IsNullOrEmpty()) continue;
                    if (Activator.CreateInstance(requireAnyScopeTransformerAttr.GetType().GetGenericArguments()[0]) is not IScopeTransformer transformer)
                        continue;

                    var scopes = inputScopes.Select(inputScope => transformer.Transform(inputScope, controllerDescriptor));
                    if (scopes.Count() == 1) requireScopes.Add(scopes.First());
                    else requireScopes.Add($"[{scopes.ToString(", ")}]");
                }

                var requireIssuerAttrs = methodInfo.GetCustomAttributes<RequireIssuer>(true).ToList();
                requireIssuerAttrs.AddRange(controllerDescriptor.ControllerTypeInfo.GetCustomAttributes<RequireIssuer>(true));
                foreach (var requireScopeAttr in requireIssuerAttrs)
                {
                    var issuer = requireScopeAttr.Arguments?[0].ToString();
                    if (issuer.IsNullOrEmpty()) continue;
                    requireIssuers.Add(issuer);
                }

                var requireAnyIssuerAttrs = methodInfo.GetCustomAttributes<RequireAnyIssuer>(true).ToList();
                requireAnyIssuerAttrs.AddRange(controllerDescriptor.ControllerTypeInfo.GetCustomAttributes<RequireAnyIssuer>(true));
                foreach (var requireIssuerAttr in requireAnyIssuerAttrs)
                {
                    var issuers = requireIssuerAttr.Arguments?.SelectMany(x => (string[])x);
                    if (issuers.IsNullOrEmpty()) continue;

                    if (issuers.Count() == 1) requireIssuers.Add(issuers.First());
                    else requireIssuers.Add($"[{issuers.ToString(", ")}]");
                }

                if (controllerDescriptor.ControllerTypeInfo.IsAssignableToGenericType(typeof(IControllerEndpoint<,>)))
                {
                    var genericArguments = controllerDescriptor.ControllerTypeInfo.GetGenericArguments(typeof(IControllerEndpoint<,>));
                    var controllerType = genericArguments[0];
                    if (controllerType.GetCustomAttribute(genericArguments[1]) is IControllerEndpointAttribute endpointAttribute)
                    {
                        if (endpointAttribute.RequiredAnyScopes.IsNotNullOrEmpty())
                        {
                            if (endpointAttribute.RequiredAnyScopes.Length == 1) requireScopes.Add(endpointAttribute.RequiredAnyScopes.First());
                            else requireScopes.Add($"[{endpointAttribute.RequiredAnyScopes.ToString(", ")}]");
                        }

                        if (endpointAttribute.RequiredAnyIssuers.IsNotNullOrEmpty())
                        {
                            if (endpointAttribute.RequiredAnyIssuers.Length == 1) requireIssuers.Add(endpointAttribute.RequiredAnyIssuers.First());
                            else requireIssuers.Add($"[{endpointAttribute.RequiredAnyIssuers.ToString(", ")}]");
                        }
                    }
                }

                operation.Security.Add(new OpenApiSecurityRequirement()
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "AccessToken",
                            },
                        },
                        requireScopes.ToList()
                    }
                });

                if (requireIssuers.IsNotNullOrEmpty())
                {
                    operation.Description = "<b>Required issuers:</b> " +
                        requireIssuers.Select(x => $"`{x}`").ToString(" ") + "<br/>" +
                        operation.Description;
                }
            }

            #endregion

            #region [tag]

            var groupName = baseController.GetCustomAttribute<SwaggerTagGroupAttribute>()?.Name;
            if (groupName.IsNullOrEmpty())
            {
                groupName = baseController.Name;
                if (groupName.EndsWith("Controller")) groupName = groupName[..^10];
            }

            if (operation.Tags.IsNullOrEmpty())
            {
                var tag = new OpenApiTag();
                tag.Name = groupName + tag.Name;
                tag.Extensions.Add("x-tagGroup", new OpenApiString(groupName));
                operation.Tags = new List<OpenApiTag> { tag };
            }
            else
            {
                foreach (var tag in operation.Tags)
                {
                    tag.Name = groupName + tag.Name;
                    tag.Extensions.Add("x-tagGroup", new OpenApiString(groupName));
                }
            }

            #endregion

            operation.OperationId = groupName + controllerDescriptor.ControllerName + controllerDescriptor.ActionName;
        }

        private static void AddParametersFromComplexType(
            OpenApiOperation operation,
            OperationFilterContext context,
            Type type,
            ParameterLocation location,
            string? prefix = null)
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var propertyInfo in properties)
            {
                if (propertyInfo.GetCustomAttribute<JsonIgnoreAttribute>(true) != null
                    || propertyInfo.GetCustomAttribute<Newtonsoft.Json.JsonIgnoreAttribute>(true) != null
                    || propertyInfo.GetCustomAttribute<SwaggerHideAttribute>(true) != null)
                {
                    continue;
                }

                var propertyType = propertyInfo.PropertyType;
                if (propertyType.IsClass && propertyType != typeof(string) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(propertyType))
                {
                    var nestedPrefix = prefix.IsNotNullOrEmpty() ? $"{prefix}.{propertyInfo.Name}" : propertyInfo.Name;
                    AddParametersFromComplexType(operation, context, propertyType, location, nestedPrefix);
                    continue;
                }

                var propertyLocation = location;
                if (propertyInfo.GetCustomAttribute<FromHeaderAttribute>() != null)
                    propertyLocation = ParameterLocation.Header;
                else if (propertyInfo.GetCustomAttribute<FromQueryAttribute>() != null)
                    propertyLocation = ParameterLocation.Query;
                else if (propertyInfo.GetCustomAttribute<FromRouteAttribute>() != null)
                    propertyLocation = ParameterLocation.Path;

                var customName = propertyInfo.GetCustomAttributes().OfType<IModelNameProvider>().FirstOrDefault(x => x.Name.IsNotNullOrEmpty())?.Name
                    ?? propertyInfo.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                    ?? propertyInfo.GetCustomAttribute<Newtonsoft.Json.JsonPropertyAttribute>()?.PropertyName;

                var parameterName = customName.IsNotNullOrEmpty()
                    ? customName
                    : (prefix.IsNotNullOrEmpty() ? $"{prefix}.{propertyInfo.Name}" : propertyInfo.Name)
                        .Split(".").Select(x => x.ToCamelCase()).ToString(".");

                if (operation.Parameters.Any(p => p.Name == parameterName && p.In == propertyLocation))
                    continue;

                var parameter = new OpenApiParameter
                {
                    In = propertyLocation,
                    Name = parameterName,
                    Schema = context.SchemaGenerator.GenerateSchema(propertyType, context.SchemaRepository),
                };

                parameter.Required = propertyLocation == ParameterLocation.Path ||
                    (propertyInfo.GetCustomAttribute<RequiredAttribute>() != null && parameter.Schema.Default is OpenApiNull);

                var displayName = propertyInfo.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName.ToTitleCase();
                if (displayName.IsNullOrEmpty() && type.IsAssignableToGenericType(typeof(IEntityQueryableDto<>)))
                {
                    displayName = type.GetInterfaces()
                        .FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEntityQueryableDto<>))?
                        .GenericTypeArguments[0].GetProperty(propertyInfo.Name)?
                        .GetCustomAttribute<CommentAttribute>()?.Comment;
                    if (displayName.IsNotNullOrEmpty()) displayName = "Lọc theo " + displayName;
                }

                var description = propertyInfo.GetCustomAttribute<DescriptionAttribute>()?.Description.ToTitleCase();
                var docDesc = new[] { displayName, description }.Where(x => x.IsNotNullOrEmpty()).ToString("<br/>");
                if (docDesc.IsNotNullOrEmpty())
                    parameter.Description = docDesc;

                operation.Parameters.Add(parameter);
            }
        }
    }
}
