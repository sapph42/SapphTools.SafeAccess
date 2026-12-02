using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace SapphTools.SafeAccess; 
internal static class ManagementReflectionHelper {
    private static readonly Assembly? _managementAssembly;

    private static readonly Type? _managementObjectType;
    private static readonly Type? _propertyDataCollectionType;
    private static readonly Type? _propertyDataType;

    private static readonly PropertyInfo? _managementObjectPropertiesProperty;
    private static readonly PropertyInfo? _propertyDataNameProperty;
    private static readonly PropertyInfo? _propertyDataValueProperty;

    static ManagementReflectionHelper() {
        try {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            _managementAssembly ??= loaded.Where(a => a.FullName.StartsWith("System.Management")).FirstOrDefault();
            _managementAssembly = Assembly.Load("System.Management, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");

            _managementObjectType = _managementAssembly?.GetType("System.Management.ManagementObject");
            _propertyDataCollectionType = _managementAssembly?.GetType("System.Management.PropertyDataCollection");
            _propertyDataType = _managementAssembly?.GetType("System.Management.PropertyData");

            _managementObjectPropertiesProperty = _managementObjectType?.GetProperty("Properties");
            _propertyDataNameProperty = _propertyDataType?.GetProperty("Name");
            _propertyDataValueProperty = _propertyDataType?.GetProperty("Value");
        } catch (Exception ex) {
            if (Safe.WriteErrorsToConsole) {
                Console.WriteLine("Failed to load System.Management types via reflection: " + ex.Message);
            }
        }
    }

    public static bool IsManagementObject(object? obj) => 
        obj is not null && (_managementObjectType?.IsInstanceOfType(obj) ?? false);
    public static object? GetManagementObjectProperties(object? mo) {
        if (mo is null) {
            return null;
        }
        try { 
            return _managementObjectPropertiesProperty?.GetValue(mo, null);
        } catch { }
        return null;
    }

    public static bool IsPropertyDataCollection(object obj) =>
        obj is not null && (_propertyDataCollectionType?.IsInstanceOfType(obj) ?? false);
    public static IEnumerable? GetPropertyDataCollectionEnumerator(object pdc) {
        if (IsPropertyDataCollection(pdc)) {
            return pdc as IEnumerable;
        }
        return null;
    }
    public static string? GetPropertyDataName(object? pd) {
        if (pd is null) {
            return null;
        }
        try { 
            return _propertyDataNameProperty?.GetValue(pd, null) as string; 
        } catch { }
        return null;
    }
    public static object? GetPropertyDataValue(object? pd) {
        if (pd is null) {
            return null;
        }
        try { 
            return _propertyDataValueProperty?.GetValue(pd, null); 
        } catch { }
        return null;
    }
}
