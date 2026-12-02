using System;
using System.Collections.Generic;
using System.Reflection;

namespace SapphTools.SafeAccess; 
internal static class RegistryReflectionHelper {
    private static readonly Assembly? _registryAssembly;

    private static readonly Type? _registryKeyType;
    private static readonly Type? _registryValueKindType;

    private static readonly MethodInfo? _registryKeyGetValueMethod;
    private static readonly MethodInfo? _registryKeyGetValueKindMethod;

    private static readonly Dictionary<string, Type> _regTypeMap = new() {
            { "String", typeof(string) },
            { "ExpandString", typeof(string) },
            { "MultiString", typeof(string[]) },
            { "Binary",  typeof(byte[])},
            { "DWord", typeof(int) },
            { "QWord", typeof(long) }
        };

    static RegistryReflectionHelper() {
        try {
            _registryAssembly = typeof(object).Assembly;

            _registryKeyType = _registryAssembly?.GetType("Microsoft.Win32.RegistryKey");
            _registryValueKindType = _registryAssembly?.GetType("Microsoft.Win32.RegistryValueKind");

            _registryKeyGetValueMethod = _registryKeyType?.GetMethod("GetValue", [typeof(string)]);
            _registryKeyGetValueKindMethod = _registryKeyType?.GetMethod("GetValueKind", [typeof(string)]);
        } catch (Exception ex) {
            if (Safe.WriteErrorsToConsole) {
                Console.WriteLine("Failed to load Microsoft.Win32.Registry types via reflection: " + ex.Message);
            }
        }
    }

    public static bool IsRegistryKey(object? obj) => 
        obj is not null && (_registryKeyType?.IsInstanceOfType(obj) ?? false);
    public static object? GetRegistryKeyValue(object? key, string valueName) {
        if (key is null) {
            return default;
        }
        try { 
            return _registryKeyGetValueMethod?.Invoke(key, [valueName]); 
        } catch { }
        return null;
    }
    public static object? GetRegistryKeyValueKind(object? key, string valueName) {
        if (key is null) {
            return default;
        }
        try { 
            return _registryKeyGetValueKindMethod?.Invoke(key, [valueName]); 
        } catch { }
        return null;
    }
    public static Type? GetTargetTypeForRegistryValueKind(object registryValueKindEnum) {
        if (_registryValueKindType?.IsInstanceOfType(registryValueKindEnum) ?? false) {
            string kindName = registryValueKindEnum.ToString();
            _ = _regTypeMap.TryGetValue(kindName, out Type? type);
            return type;
        }
        return null;
    }
}
