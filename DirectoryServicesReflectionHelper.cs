using System;
using System.Linq;
using System.Reflection;

namespace SapphTools.SafeAccess {
    internal static class DirectoryServicesReflectionHelper {
        private static readonly Assembly? _dsAssembly;

        private static readonly Type? _searchResultType;
        private static readonly Type? _resultPropertyCollectionType;
        private static readonly Type? _propertyCollectionType;
        private static readonly Type? _propertyValueCollectionType;
        private static readonly Type? _directoryEntryType;

        private static readonly PropertyInfo? _searchResultPropertiesProperty;
        private static readonly MethodInfo? _resultPropertyCollectionContainsMethod;
        private static readonly MethodInfo? _resultPropertyCollectionGetItemStringMethod;
        private static readonly MethodInfo? _propertyCollectionContainsMethod;
        private static readonly MethodInfo? _propertyCollectionGetItemStringMethod;
        private static readonly PropertyInfo? _propertyValueCollectionCountProperty;
        private static readonly MethodInfo? _propertyValueCollectionGetItemIntMethod;
        private static readonly PropertyInfo? _propertyValueCollectionValueProperty;
        private static readonly PropertyInfo? _directoryEntryPropertiesProperty;
        private static readonly MethodInfo? _directoryEntryInvokeMethod;
        private static readonly MethodInfo? _directoryEntryCommitChangesMethod;
        private static readonly MethodInfo? _directoryEntryDisposeMethod;
        private static readonly PropertyInfo? _directoryEntryPathProperty;
        private static readonly ConstructorInfo? _directoryEntryConstructorString;


        static DirectoryServicesReflectionHelper() {
            try {
                Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
                _dsAssembly ??= loaded.Where(a => a.FullName.StartsWith("System.DirectoryServices")).FirstOrDefault();
                _dsAssembly = Assembly.Load("System.DirectoryServices, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");

                _searchResultType = _dsAssembly?.GetType("System.DirectoryServices.SearchResult");
                _resultPropertyCollectionType = _dsAssembly?.GetType("System.DirectoryServices.ResultPropertyCollection");
                _propertyCollectionType = _dsAssembly?.GetType("System.DirectoryServices.PropertyCollection");
                _propertyValueCollectionType = _dsAssembly?.GetType("System.DirectoryServices.PropertyValueCollection");
                _directoryEntryType = _dsAssembly?.GetType("System.DirectoryServices.DirectoryEntry");

                _searchResultPropertiesProperty = _searchResultType?.GetProperty("Properties");
                _resultPropertyCollectionContainsMethod = _resultPropertyCollectionType?.GetMethod("Contains", [typeof(string)]);
                _resultPropertyCollectionGetItemStringMethod = _resultPropertyCollectionType?.GetMethod("get_Item", [typeof(string)]);
                _propertyCollectionContainsMethod = _propertyCollectionType?.GetMethod("Contains", [typeof(string)]);
                _propertyCollectionGetItemStringMethod = _propertyCollectionType?.GetMethod("get_Item", [typeof(string)]);
                _propertyValueCollectionCountProperty = _propertyValueCollectionType?.GetProperty("Count");
                _propertyValueCollectionGetItemIntMethod = _propertyValueCollectionType?.GetMethod("get_Item", [typeof(int)]);
                _propertyValueCollectionValueProperty = _propertyValueCollectionType?.GetProperty("Value");
                _directoryEntryPropertiesProperty = _directoryEntryType?.GetProperty("Properties");
                _directoryEntryInvokeMethod = _directoryEntryType?.GetMethod("Invoke", [typeof(string), typeof(object[])]);
                _directoryEntryCommitChangesMethod = _directoryEntryType?.GetMethod("CommitChanges");
                _directoryEntryPathProperty = _directoryEntryType?.GetProperty("Path");
                _directoryEntryConstructorString = _directoryEntryType?.GetConstructor([typeof(string)]);
                _directoryEntryDisposeMethod = _directoryEntryType?.GetMethod("Dispose");
            } catch (Exception ex) {
                if (Safe.WriteErrorsToConsole) {
                    Console.WriteLine("Failed to load System.DirectoryServices types via reflection: " + ex.Message);
                }
            }
        }

        public static bool IsSearchResult(object obj) => 
            obj is not null && (_searchResultType?.IsInstanceOfType(obj) ?? false);
        public static object? GetSearchResultProperties(object? searchResult) {
            if (searchResult is null) {
                return null;
            }
            try { 
                return _searchResultPropertiesProperty?.GetValue(searchResult, null); 
            } catch { }
            return null;
        }

        public static bool IsResultPropertyCollection(object? obj) => 
            obj is not null && (_resultPropertyCollectionType?.IsInstanceOfType(obj) ?? false);
        public static bool ResultPropertyCollectionContains(object? rpc, string propName) {
            if (rpc is null) {
                return false;
            }
            try {
                if (_resultPropertyCollectionContainsMethod?.Invoke(rpc, [propName]) is bool res) {
                    return res;
                }
            } catch { }
            return false;
        }
        public static object? GetResultPropertyCollectionValue(object? rpc, string propName) {
            if (rpc is null) {
                return null;
            }
            try { 
                return _resultPropertyCollectionGetItemStringMethod?.Invoke(rpc, [propName]); 
            } catch { }
            return null;
        }

        public static bool IsPropertyCollection(object obj) => 
            obj is not null && (_propertyCollectionType?.IsInstanceOfType(obj) ?? false);
        public static bool PropertyCollectionContains(object? pc, string propName) {
            if (pc is null) {
                return false;
            }
            try { 
                if (_propertyCollectionContainsMethod?.Invoke(pc, [propName]) is bool res) {
                    return res;
                }
            } catch { }
            return false;
        }
        public static object? GetPropertyCollectionValue(object? pc, string propName) {
            if (pc is null) {
                return null;
            }
            try { 
                return _propertyCollectionGetItemStringMethod?.Invoke(pc, [propName]); 
            } catch { }
            return null;
        }

        public static bool IsPropertyValueCollection(object obj) =>
            obj is not null && (_propertyValueCollectionType?.IsInstanceOfType(obj) ?? false);
        public static int GetPropertyValueCollectionCount(object? pvc) {
            if (pvc is null) {
                return 0;
            }
            try { 
                if (_propertyValueCollectionCountProperty?.GetValue(pvc, null) is int res) {
                    return res;
                }
            } catch { }
            return 0;
        }
        public static object? GetPropertyValueCollectionItem(object? pvc, int index) {
            if (pvc is null) {
                return null;
            }
            try { 
                return _propertyValueCollectionGetItemIntMethod?.Invoke(pvc, [index]); 
            } catch { }
            return null;
        }
        public static object? GetPropertyValueCollectionValue(object? pvc) {
            if (pvc is null) {
                return null;
            }
            try { 
                return _propertyValueCollectionValueProperty?.GetValue(pvc, null); 
            } catch { }
            return null;
        }

        public static bool IsDirectoryEntry(object? obj) =>
            obj is not null && (_directoryEntryType?.IsInstanceOfType(obj) ?? false);
        public static object? GetDirectoryEntryProperties(object? de) {
            if (de is null) {
                return null;
            }
            try { 
                return _directoryEntryPropertiesProperty?.GetValue(de, null); 
            } catch { }
            return null;
        }
        public static object? GetDirectoryEntryPropertyCollectionItem(object? de, string propName) {
            if (de is null) {
                return null;
            }
            try {
                object? properties = _directoryEntryPropertiesProperty?.GetValue(de, null);
                return properties?
                    .GetType()
                    .GetMethod("get_Item", [typeof(string)])
                    .Invoke(properties, [propName]);
            } catch { }
            return null;
        }
        public static int GetDirectoryEntryPropertyCollectionCount(object? dePropertyCollectionItem) {
            if (dePropertyCollectionItem is null) {
                return 0;
            }
            try { 
                if (dePropertyCollectionItem.GetType().GetProperty("Count").GetValue(dePropertyCollectionItem, null) is int res) {
                    return res;
                }
            } catch { }
            return 0;
        }
        public static void DirectoryEntryInvoke(object? de, string methodName, object[] args) {
            if (de is null) {
                return;
            }
            try { 
                _directoryEntryInvokeMethod?.Invoke(de, [methodName, args]); 
            } catch { }
        }
        public static void DirectoryEntryCommitChanges(object? de) {
            if (de is null) {
                return;
            }
            try { 
                _directoryEntryCommitChangesMethod?.Invoke(de, null); 
            } catch { }
        }
        public static string? GetDirectoryEntryPath(object? de) {
            if (de is null) {
                return null;
            }
            try { 
                return _directoryEntryPathProperty?.GetValue(de, null) as string;
            } catch { }
            return null;
        }
        public static object? CreateDirectoryEntry(string path) {
            try { 
                return _directoryEntryConstructorString?.Invoke([path]); 
            } catch { }
            return null;
        }
        public static void DisposeDirectoryEntry(object? de) {
            if (!IsDirectoryEntry(de)) {
                return;
            }
            _directoryEntryDisposeMethod?.Invoke(de, null);
        }
        public static void DirectoryEntryPropertyCollectionSetValue(object? dePropertyCollectionItem, object value) {
            try { 
                dePropertyCollectionItem?
                    .GetType()
                    .GetProperty("Value")
                    .SetValue(dePropertyCollectionItem, value, null); 
            } catch { }
        }
        public static void DirectoryEntryPropertyCollectionClear(object? dePropertyCollectionItem) {
            try { 
                dePropertyCollectionItem?
                    .GetType()
                    .GetMethod("Clear")
                    .Invoke(dePropertyCollectionItem, null); 
            } catch { }
        }
    }
}
