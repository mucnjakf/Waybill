using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Waybill.Analysis;

/// <summary>
/// Reads the type-level dependencies between modules from compiled assemblies: from base types, interfaces, members, signatures,
/// generic arguments and constraints, attributes, local variables and the instructions of every method.
/// </summary>
public sealed class DependencyReader(ModuleMap modules)
{
    /// <summary>The namespaces of code that tools generate, left out as for churn (docs/deviations.md, 17 Dec).</summary>
    private static readonly string[] Generated = ["Internal.Generated", ".Migrations"];

    public IReadOnlyList<TypeDependency> Read(IReadOnlyList<string> assemblyFiles)
    {
        // Decoding an attribute needs the enums it is given, also those of packages, which lie beside the hosts.
        using var resolver = new DefaultAssemblyResolver();
        foreach (var folder in assemblyFiles.Select(Path.GetDirectoryName).Distinct())
        {
            resolver.AddSearchDirectory(folder);
        }

        foreach (var framework in Frameworks())
        {
            resolver.AddSearchDirectory(framework);
        }

        HashSet<TypeDependency> found = [];
        foreach (var file in assemblyFiles)
        {
            using var assembly = AssemblyDefinition.ReadAssembly(
                file,
                new ReaderParameters { AssemblyResolver = resolver }
            );
            foreach (var type in assembly.MainModule.GetTypes())
            {
                var source = Owner(type);
                if (
                    IsGenerated(source)
                    || modules.ModuleOf(assembly.Name.Name, NamespaceOf(source), source.Name)
                        is not { } from
                )
                {
                    continue;
                }

                foreach (var reference in ReferencesOf(type).SelectMany(Parts))
                {
                    var target = Owner(reference);
                    var home = AssemblyOf(target);
                    if (
                        !IsGenerated(target)
                        && modules.ModuleOf(home, NamespaceOf(target), target.Name) is { } to
                        && to != from
                    )
                    {
                        found.Add(
                            new TypeDependency(
                                from,
                                source.FullName,
                                to,
                                target.FullName,
                                modules.IsContracts(home)
                            )
                        );
                    }
                }
            }
        }

        return
        [
            .. found
                .OrderBy(one => one.FromType, StringComparer.Ordinal)
                .ThenBy(one => one.ToType, StringComparer.Ordinal),
        ];
    }

    /// <summary>The folders of the .NET and ASP.NET Core runtimes, side by side in the folder shared.</summary>
    private static IEnumerable<string> Frameworks()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var aspNetCore = Path.Combine(
            runtime,
            "..",
            "..",
            "Microsoft.AspNetCore.App",
            Path.GetFileName(runtime)
        );
        return new[] { runtime, aspNetCore }.Where(Directory.Exists);
    }

    /// <summary>Every type a type definition mentions, as written: arrays, generic instances and so on are taken apart later.</summary>
    private static IEnumerable<TypeReference?> ReferencesOf(TypeDefinition type)
    {
        IEnumerable<TypeReference?> declared =
        [
            type.BaseType,
            .. type.Interfaces.Select(implemented => implemented.InterfaceType),
            .. type.Interfaces.SelectMany(AttributesOf),
            .. ConstraintsOf(type),
            .. AttributesOf(type),
            .. type.Fields.Select(field => field.FieldType),
            .. type.Fields.SelectMany(AttributesOf),
            .. type.Properties.Select(property => property.PropertyType),
            .. type.Properties.SelectMany(AttributesOf),
            .. type.Events.Select(happening => happening.EventType),
            .. type.Events.SelectMany(AttributesOf),
        ];
        return declared.Concat(type.Methods.SelectMany(ReferencesOf));
    }

    private static IEnumerable<TypeReference?> ReferencesOf(MethodDefinition method)
    {
        IEnumerable<TypeReference?> signature =
        [
            .. SignatureOf(method),
            .. method.Parameters.SelectMany(AttributesOf),
            .. AttributesOf(method.MethodReturnType),
            .. ConstraintsOf(method),
            .. AttributesOf(method),
            .. method.Overrides.SelectMany(SignatureOf),
        ];
        if (!method.HasBody)
        {
            return signature;
        }

        return
        [
            .. signature,
            .. method.Body.Variables.Select(variable => variable.VariableType),
            .. method.Body.ExceptionHandlers.Select(handler => handler.CatchType),
            .. method.Body.Instructions.SelectMany(ReferencesOf),
        ];
    }

    private static IEnumerable<TypeReference?> ReferencesOf(Instruction instruction) =>
        instruction.Operand switch
        {
            TypeReference type => [type],
            FieldReference field => [field.DeclaringType, field.FieldType],
            MethodReference method => SignatureOf(method),
            _ => [],
        };

    private static IEnumerable<TypeReference?> SignatureOf(MethodReference method) =>
        [
            method.DeclaringType,
            method.ReturnType,
            .. method.Parameters.Select(parameter => parameter.ParameterType),
            .. method is GenericInstanceMethod instance ? instance.GenericArguments : [],
        ];

    private static IEnumerable<TypeReference?> ConstraintsOf(IGenericParameterProvider generic) =>
        generic.GenericParameters.SelectMany(parameter =>
            parameter.Constraints.Select(constraint => constraint.ConstraintType)
        );

    /// <summary>The attributes, and the types given to them.</summary>
    private static IEnumerable<TypeReference?> AttributesOf(ICustomAttributeProvider target) =>
        target.CustomAttributes.SelectMany(attribute =>
            attribute
                .ConstructorArguments.Concat(
                    attribute.Properties.Concat(attribute.Fields).Select(named => named.Argument)
                )
                .SelectMany(TypesIn)
                .Prepend(attribute.AttributeType)
        );

    private static IEnumerable<TypeReference> TypesIn(CustomAttributeArgument argument) =>
        argument.Value switch
        {
            TypeReference type => [argument.Type, type],
            CustomAttributeArgument[] many => many.SelectMany(TypesIn),
            CustomAttributeArgument one => TypesIn(one),
            _ => [argument.Type],
        };

    /// <summary>Takes arrays, references and generic instances apart into the types they are made of.</summary>
    private static IEnumerable<TypeReference> Parts(TypeReference? type) =>
        type switch
        {
            null or GenericParameter => [],
            GenericInstanceType generic =>
            [
                generic.ElementType,
                .. generic.GenericArguments.SelectMany(Parts),
            ],
            RequiredModifierType modified => Parts(modified.ElementType)
                .Concat(Parts(modified.ModifierType)),
            FunctionPointerType pointer => Parts(pointer.ReturnType)
                .Concat(pointer.Parameters.SelectMany(parameter => Parts(parameter.ParameterType))),
            TypeSpecification specification => Parts(specification.ElementType),
            _ => [type],
        };

    /// <summary>The type a person wrote: lambdas, iterators and async methods belong to the type that declares them.</summary>
    private static TypeReference Owner(TypeReference type)
    {
        while (type.DeclaringType is not null && type.Name.StartsWith('<'))
        {
            type = type.DeclaringType;
        }

        return type;
    }

    /// <summary>The namespace, of the outermost type if it is nested.</summary>
    public static string NamespaceOf(TypeReference type) => Outermost(type).Namespace;

    private static string AssemblyOf(TypeReference type) =>
        Outermost(type).Scope switch
        {
            AssemblyNameReference assembly => assembly.Name,
            ModuleDefinition module => module.Assembly.Name.Name,
            var other => other.Name,
        };

    private static TypeReference Outermost(TypeReference type)
    {
        while (type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type;
    }

    /// <summary>Whether a person wrote the type, not the compiler or another tool.</summary>
    public static bool IsWritten(TypeReference type) =>
        !IsGenerated(type) && (type.DeclaringType is null || IsWritten(type.DeclaringType));

    private static bool IsGenerated(TypeReference type) =>
        type.Name.StartsWith('<')
        || Generated.Any(part => NamespaceOf(type).Contains(part, StringComparison.Ordinal));
}
