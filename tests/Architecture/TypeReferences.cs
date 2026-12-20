// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Testing.Architecture;

/// <summary>
/// The types a type uses: in its signatures, its attributes and the IL of its methods. The architecture tests check
/// with it which namespaces a layer depends on. Compiler-generated types (lambdas, async state machines) are types of
/// their own in the assembly, so a check over every type of an assembly covers their bodies too.
/// </summary>
internal static class TypeReferences
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(opCode => opCode.Value);

    /// <summary>Whether the type is in the namespace or in one below it.</summary>
    public static bool IsIn(Type type, string ns)
        => type.Namespace != null && (type.Namespace == ns || type.Namespace.StartsWith(ns + ".", StringComparison.Ordinal));

    /// <summary>The types the type uses.</summary>
    public static IReadOnlySet<Type> Of(Type type)
    {
        var found = new HashSet<Type>();

        Add(found, type.BaseType);
        foreach (var item in type.GetInterfaces()) Add(found, item);
        foreach (var attribute in type.GetCustomAttributesData()) Add(found, attribute.AttributeType);

        foreach (var field in type.GetFields(Declared)) Add(found, field.FieldType);
        foreach (var property in type.GetProperties(Declared)) Add(found, property.PropertyType);
        foreach (var evt in type.GetEvents(Declared)) Add(found, evt.EventHandlerType);

        foreach (var method in type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
        {
            if (method is MethodInfo info) Add(found, info.ReturnType);
            foreach (var parameter in method.GetParameters()) Add(found, parameter.ParameterType);

            var body = method.GetMethodBody();
            if (body == null) continue;

            foreach (var local in body.LocalVariables) Add(found, local.LocalType);
            foreach (var member in MembersUsedBy(method, body.GetILAsByteArray()!)) AddMember(found, member);
        }

        return found;
    }

    private static IEnumerable<MemberInfo> MembersUsedBy(MethodBase method, byte[] il)
    {
        var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;

        var position = 0;
        while (position < il.Length)
        {
            short value = il[position] == 0xFE ? unchecked((short)(0xFE00 | il[position + 1])) : il[position];
            position += il[position] == 0xFE ? 2 : 1;
            var opCode = OpCodesByValue[value];

            switch (opCode.OperandType)
            {
                case OperandType.InlineType:
                case OperandType.InlineTok:
                case OperandType.InlineMethod:
                case OperandType.InlineField:
                    yield return method.Module.ResolveMember(BitConverter.ToInt32(il, position), typeArguments, methodArguments)!;
                    position += 4;
                    break;
                case OperandType.InlineSwitch:
                    position += 4 + (4 * BitConverter.ToInt32(il, position));
                    break;
                default:
                    position += OperandSize(opCode.OperandType);
                    break;
            }
        }
    }

    private static int OperandSize(OperandType operandType) => operandType switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        _ => 4,
    };

    private static void AddMember(HashSet<Type> found, MemberInfo member)
    {
        switch (member)
        {
            case Type type:
                Add(found, type);
                break;
            case FieldInfo field:
                Add(found, field.DeclaringType);
                Add(found, field.FieldType);
                break;
            case MethodBase method:
                Add(found, method.DeclaringType);
                if (method is MethodInfo info)
                {
                    Add(found, info.ReturnType);
                    if (info.IsGenericMethod)
                    {
                        foreach (var argument in info.GetGenericArguments()) Add(found, argument);
                    }
                }
                foreach (var parameter in method.GetParameters()) Add(found, parameter.ParameterType);
                break;
        }
    }

    private static void Add(HashSet<Type> found, Type? type)
    {
        if (type == null || type.IsGenericParameter) return;

        if (type.HasElementType)
        {
            Add(found, type.GetElementType());
            return;
        }

        if (!found.Add(type) || !type.IsGenericType) return;

        foreach (var argument in type.GetGenericArguments()) Add(found, argument);
    }
}
