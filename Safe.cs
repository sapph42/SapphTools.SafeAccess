using SapphTools.ResultWrapper;
using System;
using System.Collections;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace SapphTools.SafeAccess {
    public static class Safe {
        public static bool WriteErrorsToConsole { get; set; } = true;
        #region Public Dispatcher SafeGet Overloads

        /// <summary>
        /// The primary public SafeGet method that dispatches to private overloads based on the container type.
        /// This method attempts to safely retrieve a value of type T from various data sources.
        /// </summary>
        /// <typeparam name="T">The target type to convert the value to.</typeparam>
        /// <param name="container">The object containing the data (e.g., SqlDataReader, DataRow, SearchResult).</param>
        /// <param name="propName">The name of the property or column to retrieve (can be null if getting from the container directly).</param>
        /// <param name="index">An optional index or identifier (e.g., row index, table name/index, property index).</param>
        /// <param name="innerIndex">An optional inner index, typically for nested collections (e.g., for DataSet).</param>
        /// <returns>The retrieved value converted to type T, or default if not found or conversion fails.</returns>
        public static T? SafeGet<T>(object? container, string? propName, object? index, int? innerIndex) {
            if (container is null) {
                return default;
            }

            int idx = 0;
            if (index is int v) {
                idx = v;
            }
            int innerIdx = innerIndex ?? 0; 
            if (propName is null) {
                if (DirectoryServicesReflectionHelper.IsPropertyValueCollection(container)) {
                    return SafeGetPropertyValueCollection<T>(container, idx); 
                } else if (container is Func<T> func) {
                    return SafeGet(func);
                } else if (container is JsonElement j) {
                    return SafeGetJsonElement<T>(j, propName, index as int?);
                }
                return SafeGetInternal<T>(container); 
            } else {
                if (DataReflectionHelper.IsSqlDataReader(container)) {
                    return SafeGetReader<T>(container, propName);
                } else if (DataReflectionHelper.IsDataSet(container)) {
                    index ??= 0;
                    return SafeGetDataSet<T>(container, propName, index, innerIdx);
                } else if (DataReflectionHelper.IsDataTable(container)) {
                    return SafeGetDataTable<T>(container, propName, idx);
                } else if (DataReflectionHelper.IsDataRow(container)) {
                    return SafeGetDataRow<T>(container, propName);
                } else if (DirectoryServicesReflectionHelper.IsSearchResult(container)) {
                    return SafeGetSearchResult<T>(container, propName, idx);
                } else if (DirectoryServicesReflectionHelper.IsPropertyCollection(container)) {
                    return SafeGetPropertyCollection<T>(container, propName, idx);
                } else if (ManagementReflectionHelper.IsManagementObject(container)) {
                    return SafeGetManagementObject<T>(container, propName);
                } else if (ManagementReflectionHelper.IsPropertyDataCollection(container)) {
                    return SafeGetPropertyDataCollection<T>(container, propName);
                } else if (RegistryReflectionHelper.IsRegistryKey(container)) {
                    return SafeGetRegistryKey<T>(container, propName);
                } else if (container is Hashtable h) {
                    return SafeGetHashtable<T>(h, propName, index, innerIdx);
                } else if (container is JsonElement j) {
                    return SafeGetJsonElement<T>(j, propName, index as int?);
                } else {
                    return SafeGetInternal<T>(container, index);
                }
            }
        }

        /// <summary>
        /// Safely retrieves a value of type T directly from an object.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="container">The object to convert.</param>
        /// <returns>The converted value, or default on failure.</returns>
        public static T? SafeGet<T>(object container) {
            return SafeGet<T>(container, null, null, 0);
        }

        /// <summary>
        /// Safely retrieves a named property of type T from a container.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="container">The object containing the property.</param>
        /// <param name="propName">The name of the property.</param>
        /// <returns>The converted value, or default on failure.</returns>
        public static T? SafeGet<T>(object container, string propName) {
            return SafeGet<T>(container, propName, null, 0);
        }

        /// <summary>
        /// Safely retrieves an indexed or named property of type T from a container.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="container">The object containing the property.</param>
        /// <param name="propName">The name of the property.</param>
        /// <param name="index">An index or identifier for the property.</param>
        /// <returns>The converted value, or default on failure.</returns>
        public static T? SafeGet<T>(object container, string propName, object index) {
            return SafeGet<T>(container, propName, index, 0);
        }

        /// <summary>
        /// Safely executes a function and returns its result, handling exceptions.
        /// This overload is for functions that take one argument.
        /// </summary>
        /// <typeparam name="T1">The type of the function's argument.</typeparam>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="f">The function to execute.</param>
        /// <param name="arg">The argument for the function.</param>
        /// <returns>The result of the function, or default if an exception occurs.</returns>
        public static T? SafeGet<T1, T>(Func<T1, T> f, T1 arg) {
            try {
                return f(arg);
            } catch {
                return default;
            }
        }

        public static async Task<T?> SafeGet<T>(Func<Task<object?>> asyncMethod) {
            object? ret = await asyncMethod();
            return SafeGetInternal<T>(ret);
        }
        #endregion Public Dispatcher SafeGet Overloads

        #region Private SafeGet Overloads (now using reflection helpers)

        /// <summary>
        /// The most general private SafeGet method, handling direct object conversion, DBNull, Enums, and Arrays.
        /// This method is now called SafeGetInternal to distinguish from reflection-based overloads.
        /// </summary>
        private static T? SafeGetInternal<T>(object? data, object? index = null) {
            if (data is null || data is DBNull) {
                return default;
            }

            if (data is T t) {
                return t;
            }

            if (typeof(T).IsEnum) {
                if (data is string v) {
                    return (T)Enum.Parse(typeof(T), v, true); // ignoreCase: true
                }
                return (T)Enum.ToObject(typeof(T), data);
            }

            if (data.GetType().IsArray) {
                return SafeGetArray<T>(data, index as int?);
            }

            try {
                Type underlying = Nullable.GetUnderlyingType(typeof(T));
                if (underlying is not null) {
                    return (T)Convert.ChangeType(data, underlying);
                } else {
                    return (T)Convert.ChangeType(data, typeof(T));
                }
            } catch {
                return default;
            }
        }
        private static T? SafeGetArray<T>(object? data, int? index) {
            if (data is null || data is DBNull) {
                return default;
            }
            if (!data.GetType().IsArray) {
                return default;
            }
            Type sourceElement = data.GetType().GetElementType();
            if (sourceElement is null) {
                return default;
            }
            if (typeof(T).IsArray) {
                Type targetElement = typeof(T).GetElementType();
                if (targetElement is null) {
                    return default;
                }
                Array sourceArray = (Array)data;
                Type underlying = Nullable.GetUnderlyingType(targetElement);

                try {
                    Array converted = Array.CreateInstance(targetElement, sourceArray.Length);
                    for (int i = 0; i < sourceArray.Length; i++) {
                        object thisElement = sourceArray.GetValue(i);
                        if (thisElement is null) {
                            converted.SetValue(default, i);
                            continue;
                        }

                        try {
                            object element;
                            if (underlying is not null) {
                                element = Convert.ChangeType(thisElement, underlying);
                            } else {
                                element = Convert.ChangeType(thisElement, targetElement);
                            }
                            converted.SetValue(element, i);
                        } catch {
                            return default;
                        }
                    }

                    if (converted is T t1) {
                        return t1;
                    }
                    return default;
                } catch {
                    return default;
                }
            }
            return SafeGetArrayElement<T>(data, index);
        }
        private static T? SafeGetArrayElement<T>(object? array, int? index) {
            if (array is null || index is null || !array.GetType().IsArray) {
                return default;
            }
            Array sourceArray = (Array)array;
            return SafeGet<T>(sourceArray.GetValue(index.Value));
        }

        /// <summary>
        /// Safely retrieves a column value from a SqlDataReader using reflection.
        /// </summary>
        private static T? SafeGetReader<T>(object? reader, string columnName) {
            if (reader is null)
                return default;

            object? schemaTable = DataReflectionHelper.GetSqlDataReaderSchemaTable(reader);
            if (schemaTable is null)
                return default;

            bool columnExists = false;
            object rows = schemaTable.GetType().GetProperty("Rows").GetValue(schemaTable, null);
            if (rows is not null) {
                foreach (object r in (IEnumerable)rows) {
                    string? rColumnName = null;
                    object columnNameObj = r.GetType().GetMethod("get_Item", [typeof(string)]).Invoke(r, ["ColumnName"]);
                    if (columnNameObj is not null) {
                        rColumnName = columnNameObj.ToString();
                    }

                    if (string.Equals(rColumnName, columnName, StringComparison.OrdinalIgnoreCase)) {
                        columnExists = true;
                        break;
                    }
                }
            }

            if (!columnExists)
                return default;

            object? value = DataReflectionHelper.GetSqlDataReaderValue(reader, columnName);
            return SafeGetInternal<T>(value);
        }

        /// <summary>
        /// Safely retrieves a column value from a DataSet, specifying the table by name or index, using reflection.
        /// </summary>
        private static T? SafeGetDataSet<T>(object? set, string columnName, object tableId, int rowIndex) {
            if (set is null)
                return default;

            object tables = set.GetType().GetProperty("Tables").GetValue(set, null);
            if (tables is null)
                return default;
            int tableCount = (int)tables.GetType().GetProperty("Count").GetValue(tables, null);
            if (tableCount == 0)
                return default;

            object? table = null;
            if (tableId is string tableName) {
                table = DataReflectionHelper.GetDataSetTable(set, tableName);
            } else if (tableId is int tableIdx) {
                table = DataReflectionHelper.GetDataSetTable(set, tableIdx);
            }

            if (table is null)
                return default;

            if (table.GetType() == typeof(T)) {
                return (T)table;
            } else {
                return SafeGetDataTable<T>(table, columnName, rowIndex);
            }
        }

        private static T? SafeGetDataTable<T>(object? table, string columnName, int rowIndex) {
            if (table is null)
                return default;

            int rowCount = DataReflectionHelper.GetDataTableRowsCount(table);
            if (rowCount <= rowIndex)
                return default;

            object? row = DataReflectionHelper.GetDataTableRow(table, rowIndex);
            return SafeGetDataRow<T>(row, columnName); 
        }

        private static T? SafeGetDataRow<T>(object? row, string columnName) {
            if (row is null)
                return default;
            if (!DataReflectionHelper.DataRowContainsColumn(row, columnName))
                return default;

            object? value = DataReflectionHelper.GetDataRowValue(row, columnName);
            return SafeGetInternal<T>(value);
        }

        private static T? SafeGetHashtable<T>(Hashtable container, string propName, object? index, int innerIndex = 0) {
            if (!container.ContainsKey(propName)) {
                return default;
            }
            return SafeGet<T>(container[propName], null, index, innerIndex);
        }
        private static T? SafeGetJsonElement<T>(JsonElement? container, string? propName, int? index) {
            if (container is not JsonElement je) {
                return default;
            }
            if (propName is not null) {
                if (je.TryGetProperty(propName, out JsonElement jProp)) {
                    je = jProp;
                } else {
                    return default;
                }
            }
            if (je.ValueKind == JsonValueKind.Array && index is int idx) {
                je = je[idx];
            }
            if (je is T t1) {
                return t1;
            }
            return je.ValueKind switch {
                JsonValueKind.Undefined => default,
                JsonValueKind.Object => je.Deserialize<T>(),
                JsonValueKind.Array => SafeGetJsonArray<T>(je, index),
                JsonValueKind.String => SafeGetInternal<T>(je.GetString()),
                JsonValueKind.Number => je.Deserialize<T>(),
                JsonValueKind.True => SafeGetInternal<T>(true),
                JsonValueKind.False => SafeGetInternal<T>(false),
                JsonValueKind.Null => default,
                _ => default,
            };
        }

        private static T? SafeGetJsonArray<T>(JsonElement? container, int? index) {
            if (container is not JsonElement je) {
                return default;
            }
            int len = je.GetArrayLength();
            if (typeof(T).IsArray) {
                Array converted = Array.CreateInstance(typeof(T).GetElementType(), len);
                using JsonElement.ArrayEnumerator enumerator = je.EnumerateArray();
                int idx = 0;
                while (enumerator.MoveNext()) {
                    converted.SetValue(SafeGetJsonElement<T>(enumerator.Current, null, idx), idx++);
                }
                if (converted is T t1) {
                    return t1;
                }
                return default;
            }
            try {
                if (index is int i) {
                    return SafeGet<T>(je[i]);
                }
                return SafeGet<T>(je[0]);
            } catch {
                return default;
            }
        }

        private static T? SafeGetSearchResult<T>(object? result, string propName, int propIndex) {
            if (result is null)
                return default;
            object? properties = DirectoryServicesReflectionHelper.GetSearchResultProperties(result);
            return SafeGetPropertyCollection<T>(properties, propName, propIndex);
        }

        private static T? SafeGetPropertyCollection<T>(object? props, string propName, int propIndex) {
            if (props is null)
                return default;
            if (!DirectoryServicesReflectionHelper.PropertyCollectionContains(props, propName))
                return default;

            object? propValueCollection = DirectoryServicesReflectionHelper.GetPropertyCollectionValue(props, propName);
            return SafeGetPropertyValueCollection<T>(propValueCollection, propIndex);
        }

        private static T? SafeGetPropertyValueCollection<T>(object? prop, int propIndex) {
            if (typeof(T).IsArray) {
                return SafeGetInternal<T>(DirectoryServicesReflectionHelper.GetPropertyValueCollectionValue(prop));
            }

            if (DirectoryServicesReflectionHelper.GetPropertyValueCollectionCount(prop) <= propIndex) {
                return default;
            }
            object? value = DirectoryServicesReflectionHelper.GetPropertyValueCollectionItem(prop, propIndex);
            return SafeGetInternal<T>(value);
        }

        private static T? SafeGetManagementObject<T>(object? managementObject, string propName) {
            object? properties = ManagementReflectionHelper.GetManagementObjectProperties(managementObject);
            if (properties is null) {
                return default;
            }
            object? foundProp = null;
            IEnumerable? propEnumerator = ManagementReflectionHelper.GetPropertyDataCollectionEnumerator(properties);
            if (propEnumerator is not null) {
                foreach (object prop in propEnumerator) {
                    if (string.Equals(ManagementReflectionHelper.GetPropertyDataName(prop), propName, StringComparison.OrdinalIgnoreCase)) {
                        foundProp = prop;
                        break;
                    }
                }
            }

            if (foundProp is not null) {
                return SafeGetInternal<T>(ManagementReflectionHelper.GetPropertyDataValue(foundProp));
            }
            return default;
        }

        private static T? SafeGetPropertyDataCollection<T>(object? props, string propName) {
            if (props is null) {
                return default;
            }
            object? prop = null;
            IEnumerable? propEnumerator = ManagementReflectionHelper.GetPropertyDataCollectionEnumerator(props);
            if (propEnumerator is not null) {
                foreach (object p in propEnumerator) {
                    if (string.Equals(ManagementReflectionHelper.GetPropertyDataName(p), propName, StringComparison.OrdinalIgnoreCase)) {
                        prop = p;
                        break;
                    }
                }
            }

            if (prop is null) {
                return default;
            }
            return SafeGetInternal<T>(ManagementReflectionHelper.GetPropertyDataValue(prop));
        }

        private static T? SafeGetRegistryKey<T>(object? key, string valueName) {
            if (key is null) { 
                return default; 
            }
            try {
                object? val = RegistryReflectionHelper.GetRegistryKeyValue(key, valueName);
                if (val is null) { 
                    return default; 
                }
                object? valKindEnum = RegistryReflectionHelper.GetRegistryKeyValueKind(key, valueName);
                if (valKindEnum is null) {
                    return SafeGetInternal<T>(val);
                }

                Type? mappedType = RegistryReflectionHelper.GetTargetTypeForRegistryValueKind(valKindEnum);
                if (mappedType is null) {
                    return SafeGetInternal<T>(val); // Fallback if kind not mapped or reflection failed
                }

                Type nullTarget = Nullable.GetUnderlyingType(typeof(T));
                Type target = nullTarget ?? typeof(T);

                if (target != mappedType) {
                    return SafeGetInternal<T>(val); // Fallback if target type doesn't match registry kind's default type
                }

                if (nullTarget is not null) {
                    return (T)Convert.ChangeType(val, nullTarget);
                } else {
                    return (T)Convert.ChangeType(val, typeof(T));
                }
            } catch {
                return default;
            }
        }

        private static T? SafeGet<T>(Func<T> f) {
            try {
                return SafeGetInternal<T>(f());
            } catch {
                return default;
            }
        }

        #endregion Private SafeGet Overloads

        #region SafeSet Overloads (now using reflection helpers)

        /// <summary>
        /// Safely sets an Active Directory property on a DirectoryEntry, using reflection.
        /// </summary>
        /// <typeparam name="T">The type of the data to set.</typeparam>
        /// <param name="recipient">The DirectoryEntry to modify.</param>
        /// <param name="propName">The name of the property to set.</param>
        /// <param name="data">The data to set.</param>
        /// <returns>A Result object indicating success or failure.</returns>
        public static Result SafeSet<T>(object recipient, string propName, object data) {
            if (!DirectoryServicesReflectionHelper.IsDirectoryEntry(recipient)) {
                return new Result(new ArgumentException("Recipient is not a DirectoryEntry type."));
            }

            string[] deProps = ["member", "manager", "managedBy"];
            object? transformedData;
            T? castData = default;

            if (data is not null) {
                castData = SafeGetInternal<T>(data);
                if (castData is null && !typeof(T).IsValueType && data is not null) {
                    return new Result(new InvalidCastException("Failed to cast data to " + typeof(T).Name));
                }
            }

            bool isDeProp = false;
            for (int i = 0; i < deProps.Length; i++) {
                if (deProps[i] == propName) {
                    isDeProp = true;
                    break;
                }
            }

            if (isDeProp) {
                if (castData is string path) {
                    object? tempDe = null;
                    try {
                        tempDe = DirectoryServicesReflectionHelper.CreateDirectoryEntry(path);
                        if (tempDe is not null) {
                            transformedData = DirectoryServicesReflectionHelper.GetDirectoryEntryPath(tempDe);
                        } else {
                            transformedData = path;
                        }
                    } catch (Exception ex) {
                        return new Result(ex);
                    } finally {
                        DirectoryServicesReflectionHelper.DisposeDirectoryEntry(tempDe);
                    }
                } else if (DirectoryServicesReflectionHelper.IsDirectoryEntry(data)) {
                    transformedData = DirectoryServicesReflectionHelper.GetDirectoryEntryPath(data);
                } else {
                    transformedData = castData;
                }
            } else {
                transformedData = castData;
            }

            try {
                object? dePropertyCollectionItem = DirectoryServicesReflectionHelper.GetDirectoryEntryPropertyCollectionItem(recipient, propName);
                if (dePropertyCollectionItem is null) {
                    return new Result(new InvalidOperationException("DirectoryEntry property '" + propName + "' not found or inaccessible."));
                }

                if (transformedData is null || (transformedData is string v && string.IsNullOrEmpty(v))) {
                    DirectoryServicesReflectionHelper.DirectoryEntryPropertyCollectionClear(dePropertyCollectionItem);
                } else {
                    if (DirectoryServicesReflectionHelper.GetDirectoryEntryPropertyCollectionCount(dePropertyCollectionItem) > 1) {
                        DirectoryServicesReflectionHelper.DirectoryEntryInvoke(recipient, "Add", [transformedData]);
                        DirectoryServicesReflectionHelper.DirectoryEntryCommitChanges(recipient);
                        return new Result();
                    }
                    DirectoryServicesReflectionHelper.DirectoryEntryPropertyCollectionSetValue(dePropertyCollectionItem, transformedData);
                }

                DirectoryServicesReflectionHelper.DirectoryEntryCommitChanges(recipient);
                return new Result();
            } catch (Exception ex) {
                return new Result(ex);
            }
        }

        /// <summary>
        /// Prepares an object for database insertion by converting null to DBNull.Value
        /// and handling Stream objects.
        /// </summary>
        /// <param name="data">The object to prepare.</param>
        /// <returns>DBNull.Value if data is null or an empty stream, otherwise the original data.</returns>
        public static object SafeSetForDb(object? data) {
            if (data is null) {
                return DBNull.Value;
            }
            if (data is Stream stream) {
                if (stream.Length == 0) {
                    return DBNull.Value;
                }
                stream.Position = 0;
                return stream;
            }
            return data;
        }

        /// <summary>
        /// Creates a SqlParameter with a safely prepared value, using reflection.
        /// </summary>
        /// <param name="paramName">The name of the parameter (will be prefixed with '@' if missing).</param>
        /// <param name="sqlDbTypeInt">The integer value of the SqlDbType enum.</param>
        /// <param name="value">The value for the parameter.</param>
        /// <returns>A configured SqlParameter object, or null if reflection fails.</returns>
        public static object? SafeParameterFactory(string paramName, int sqlDbTypeInt, object? value) {
            if (!paramName.StartsWith("@")) {
                paramName = "@" + paramName;
            }
            object preparedValue = SafeSetForDb(value);
            return DataReflectionHelper.CreateSqlParameter(paramName, sqlDbTypeInt, preparedValue);
        }
        public static T? SafeParameterFactory<T>(string paramName, int sqlDbTypeInt, object? value) {
            object? param = SafeParameterFactory(paramName, sqlDbTypeInt, value);
            return SafeGetInternal<T>(param);
        }
        #endregion SafeSet Overloads
    }
}