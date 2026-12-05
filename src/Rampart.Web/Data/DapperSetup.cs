using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using Dapper;

namespace Rampart.Web.Data;

// SQLite stores 556 as an integer and 91.80 as a decimal in the same NUMERIC column.
// Dapper prepares the read for the type of the first row and then fails on the others:
// this converter always turns the value into a decimal.
internal static class DapperSetup
{
    [ModuleInitializer]
    internal static void Configure()
    {
        SqlMapper.RemoveTypeMap(typeof(decimal));
        SqlMapper.RemoveTypeMap(typeof(decimal?));
        SqlMapper.AddTypeHandler(new DecimalHandler());
    }

    private sealed class DecimalHandler : SqlMapper.TypeHandler<decimal>
    {
        public override void SetValue(IDbDataParameter parameter, decimal value)
        {
            parameter.DbType = DbType.Decimal;
            parameter.Value = value;
        }

        public override decimal Parse(object value) => Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }
}
