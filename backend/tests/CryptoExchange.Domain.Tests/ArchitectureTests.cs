using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using CryptoExchange.Api.Controllers;
using CryptoExchange.Application;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Orders;
using Xunit;

namespace CryptoExchange.Domain.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void DomainAssembly_ShouldNotReferenceInfrastructureFrameworks()
    {
        Assembly domainAssembly = typeof(Order).Assembly;
        string[] referencedNames = domainAssembly
            .GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Npgsql", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("CryptoExchange.Application", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("CryptoExchange.Infrastructure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ApplicationAssembly_ShouldNotReferenceInfrastructureOrApi()
    {
        Assembly applicationAssembly = typeof(DependencyInjection).Assembly;
        string[] referencedNames = applicationAssembly
            .GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedNames, name => name.StartsWith("CryptoExchange.Infrastructure", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("CryptoExchange.Api", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(referencedNames, name => name.StartsWith("Npgsql", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ApiControllers_ShouldNotReferenceInfrastructureOrEfCore()
    {
        Assembly apiAssembly = typeof(WalletsController).Assembly;
        Type[] controllerTypes = apiAssembly
            .GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract &&
                typeof(ControllerBase).IsAssignableFrom(type))
            .ToArray();

        Assert.NotEmpty(controllerTypes);

        List<string> violations = [];
        foreach (Type controllerType in controllerTypes)
        {
            foreach (Type referencedType in CollectReferencedTypes(controllerType))
            {
                string fullName = referencedType.FullName ?? string.Empty;
                bool isForbidden = fullName.StartsWith("CryptoExchange.Infrastructure", StringComparison.OrdinalIgnoreCase)
                    || fullName.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase);

                if (isForbidden)
                {
                    violations.Add($"{controllerType.Name} -> {fullName}");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            $"Api Controllers 禁止直接依賴 Infrastructure 或 EF Core：{string.Join("; ", violations)}");
    }

    [Fact]
    public void DomainAggregateRoots_ShouldNotExposePublicPropertySetters()
    {
        Assembly domainAssembly = typeof(AggregateRoot).Assembly;
        Type[] aggregateTypes = domainAssembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(AggregateRoot).IsAssignableFrom(type))
            .ToArray();

        Assert.NotEmpty(aggregateTypes);

        foreach (Type aggregateType in aggregateTypes)
        {
            PropertyInfo[] publicSetterProperties = aggregateType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod is not null && property.SetMethod.IsPublic)
                .ToArray();

            Assert.True(
                publicSetterProperties.Length == 0,
                $"聚合根 {aggregateType.Name} 不得暴露 public setter：{string.Join(", ", publicSetterProperties.Select(p => p.Name))}");
        }
    }

    [Fact]
    public void ApplicationFeatureServices_ShouldAllBeRegisteredInAddApplication()
    {
        Assembly applicationAssembly = typeof(DependencyInjection).Assembly;
        Type[] featureServices = applicationAssembly
            .GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract &&
                type.IsPublic &&
                type.Namespace is not null &&
                type.Namespace.StartsWith("CryptoExchange.Application.Features.", StringComparison.Ordinal) &&
                (type.Name.EndsWith("Service", StringComparison.Ordinal) ||
                 type.Name.EndsWith("Coordinator", StringComparison.Ordinal)))
            .ToArray();

        Assert.NotEmpty(featureServices);

        ServiceDescriptorCollector services = [];
        services.AddApplication();

        HashSet<Type> registeredTypes = services
            .Select(descriptor => descriptor.ServiceType)
            .ToHashSet();

        foreach (Type serviceType in featureServices)
        {
            Assert.True(
                registeredTypes.Contains(serviceType),
                $"Application Service {serviceType.FullName} 尚未註冊於 Application/DependencyInjection.cs 的 AddApplication()");
        }
    }

    private static IEnumerable<Type> CollectReferencedTypes(Type targetType)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        HashSet<Type> collected = [];

        void AddWithGenericArguments(Type? type)
        {
            if (type is null || !collected.Add(type))
            {
                return;
            }

            if (type.IsGenericType)
            {
                foreach (Type arg in type.GetGenericArguments())
                {
                    AddWithGenericArguments(arg);
                }
            }

            if (type.HasElementType)
            {
                AddWithGenericArguments(type.GetElementType());
            }
        }

        foreach (ConstructorInfo ctor in targetType.GetConstructors(flags))
        {
            foreach (ParameterInfo parameter in ctor.GetParameters())
            {
                AddWithGenericArguments(parameter.ParameterType);
            }
        }

        foreach (FieldInfo field in targetType.GetFields(flags))
        {
            AddWithGenericArguments(field.FieldType);
        }

        foreach (PropertyInfo property in targetType.GetProperties(flags))
        {
            AddWithGenericArguments(property.PropertyType);
        }

        foreach (MethodInfo method in targetType.GetMethods(flags))
        {
            AddWithGenericArguments(method.ReturnType);
            foreach (ParameterInfo parameter in method.GetParameters())
            {
                AddWithGenericArguments(parameter.ParameterType);
            }
        }

        return collected;
    }

    private sealed class ServiceDescriptorCollector : List<ServiceDescriptor>, IServiceCollection
    {
    }
}
