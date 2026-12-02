using System;
using System.Linq;
using System.Reflection;

namespace SapphTools.SafeAccess {
    internal static class DataReflectionHelper {
        private static readonly Assembly? _dataAssembly;
        private static readonly Assembly? _sqlAssembly;

        private static readonly Type? _sqlDataReaderType;
        private static readonly Type? _dataSetType;
        private static readonly Type? _dataTableType;
        private static readonly Type? _dataRowType;
        private static readonly Type? _sqlParameterType;
        private static readonly Type? _sqlDbType; // Enum type

        // Cache MethodInfo for performance
        private static readonly MethodInfo? _sqlDataReaderGetItemStringMethod;
        private static readonly MethodInfo? _sqlDataReaderGetSchemaTableMethod;
        private static readonly MethodInfo? _dataTableColumnsContainsMethod;
        private static readonly MethodInfo? _dataRowGetItemStringMethod;
        private static readonly MethodInfo? _dataSetTablesContainsMethod;
        private static readonly MethodInfo? _dataSetTablesGetItemStringMethod;
        private static readonly MethodInfo? _dataSetTablesGetItemIntMethod;
        private static readonly ConstructorInfo? _sqlParameterConstructor;
        private static readonly PropertyInfo? _sqlParameterValueProperty;

        static DataReflectionHelper() {
            try {
                string sqlPrefix;
                Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
                _sqlAssembly = loaded.Where(a => a.FullName.StartsWith("Microsoft.Data")).FirstOrDefault();
                if (_sqlAssembly is not null) {
                    sqlPrefix = "Microsoft.Data";
                } else {
                    sqlPrefix = "System.Data";
                }
                _sqlAssembly ??= loaded.Where(a => a.FullName.StartsWith("System.Data")).FirstOrDefault();
                _dataAssembly = loaded.Where(a => a.FullName.StartsWith("System.Data")).FirstOrDefault();
                _dataAssembly ??= Assembly.Load("System.Data, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");

                _sqlDataReaderType = _sqlAssembly?.GetType($"{sqlPrefix}.SqlClient.SqlDataReader");
                _dataSetType = _dataAssembly?.GetType("System.Data.DataSet");
                _dataTableType = _dataAssembly?.GetType("System.Data.DataTable");
                _dataRowType = _dataAssembly?.GetType("System.Data.DataRow");
                _sqlParameterType = _sqlAssembly?.GetType($"{sqlPrefix}.SqlClient.SqlParameter");
                _sqlDbType = _dataAssembly?.GetType("System.Data.SqlDbType");

                _sqlDataReaderGetItemStringMethod = _sqlDataReaderType?.GetMethod("get_Item", [typeof(string)]);
                _sqlDataReaderGetSchemaTableMethod = _sqlDataReaderType?.GetMethod("GetSchemaTable");
                Type? dataColumnCollectionType = _dataTableType?.GetProperty("Columns")?.PropertyType;
                _dataTableColumnsContainsMethod = dataColumnCollectionType?.GetMethod("Contains", [typeof(string)]);
                _dataRowGetItemStringMethod = _dataRowType?.GetMethod("get_Item", [typeof(string)]);
                Type? dataTableCollectionType = _dataSetType?.GetProperty("Tables")?.PropertyType;
                _dataSetTablesContainsMethod = dataTableCollectionType?.GetMethod("Contains", [typeof(string)]);
                _dataSetTablesGetItemStringMethod = dataTableCollectionType?.GetMethod("get_Item", [typeof(string)]);
                _dataSetTablesGetItemIntMethod = dataTableCollectionType?.GetMethod("get_Item", [typeof(int)]);
                _sqlParameterConstructor = _sqlParameterType?.GetConstructor([typeof(string), _sqlDbType]);
                _sqlParameterValueProperty = _sqlParameterType?.GetProperty("Value");
            } catch (Exception ex) {
                // Log or handle assembly loading failures
                if (Safe.WriteErrorsToConsole) {
                    Console.WriteLine("Failed to load System.Data or SqlClient types via reflection: " + ex.Message);
                }
            }
        }

        public static bool IsSqlDataReader(object obj) => 
            _sqlDataReaderType?.IsInstanceOfType(obj) ?? false;
        public static object? GetSqlDataReaderValue(object reader, string columnName) {
            try { 
                return _sqlDataReaderGetItemStringMethod?.Invoke(reader, [columnName]); 
            } catch { }
            return null;
        }
        public static object? GetSqlDataReaderSchemaTable(object reader) {
            try { 
                return _sqlDataReaderGetSchemaTableMethod?.Invoke(reader, null); 
            } catch { }
            return null;
        }

        public static bool IsDataSet(object obj) => 
            _dataSetType?.IsInstanceOfType(obj) ?? false;
        public static object? GetDataSetTable(object dataSet, string tableName) {
            try {
                object tables = dataSet
                    .GetType()
                    .GetProperty("Tables")
                    .GetValue(dataSet, null);
                if (_dataSetTablesContainsMethod?.Invoke(tables, [tableName]) is bool and true) {
                    return _dataSetTablesGetItemStringMethod?.Invoke(tables, [tableName]);
                }
            } catch { }
            return null;
        }
        public static object? GetDataSetTable(object dataSet, int tableIndex) {
            try {
                object tables = dataSet
                    .GetType()
                    .GetProperty("Tables")
                    .GetValue(dataSet, null);
                int count = (int)tables
                    .GetType()
                    .GetProperty("Count")
                    .GetValue(tables, null);
                if (count > tableIndex) {
                    return _dataSetTablesGetItemIntMethod?.Invoke(tables, [tableIndex]);
                }
            } catch { }
            return null;
        }

        public static bool IsDataTable(object obj) => 
            _dataTableType?.IsInstanceOfType(obj) ?? false;
        public static object? GetDataTableRows(object dataTable) {
            try { 
                return _dataTableType?
                    .GetProperty("Rows")
                    .GetValue(dataTable, null); 
            } catch { }
            return null;
        }
        public static int GetDataTableRowsCount(object dataTable) {
            object? rows = GetDataTableRows(dataTable);
            try { 
                if (rows?.GetType().GetProperty("Count").GetValue(rows, null) is int res)
                return res;
            } catch { }
            return 0;
        }
        public static object? GetDataTableRow(object dataTable, int rowIndex) {
            object? rows = GetDataTableRows(dataTable);
            try { 
                return rows?
                    .GetType()
                    .GetMethod("get_Item", [typeof(int)])
                    .Invoke(rows, [rowIndex]); 
            } catch { }
            return null;
        }

        public static bool IsDataRow(object obj) => 
            _dataRowType?.IsInstanceOfType(obj) ?? false;
        public static bool DataRowContainsColumn(object dataRow, string columnName) {
            try {
                object table = dataRow.GetType().GetProperty("Table").GetValue(dataRow, null);
                object columns = table.GetType().GetProperty("Columns").GetValue(table, null);
                if (_dataTableColumnsContainsMethod?.Invoke(columns, [columnName]) is bool and true) {
                    return true;
                }
            } catch { }
            return false;
        }
        public static object? GetDataRowValue(object dataRow, string columnName) {
            try { 
                return _dataRowGetItemStringMethod?.Invoke(dataRow, [columnName]); 
            } catch { }
            return null;
        }

        public static object? CreateSqlParameter(string paramName, int sqlDbTypeInt, object value) {
            try {
                object dbType = Enum.ToObject(_sqlDbType, sqlDbTypeInt);
                object? param = _sqlParameterConstructor?.Invoke([paramName, dbType]);
                _sqlParameterValueProperty?.SetValue(param, value, null);
                return param;
            } catch (Exception ex) {
                if (Safe.WriteErrorsToConsole) {
                    Console.WriteLine("Failed to create SqlParameter via reflection: " + ex.Message);
                }
            }
            return null;
        }
    }
}
