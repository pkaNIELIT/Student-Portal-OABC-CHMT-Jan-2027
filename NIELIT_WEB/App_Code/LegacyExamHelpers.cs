using System;
using System.Configuration;
using System.Data.SqlClient;

public static class rkUtility
{
    public static SqlConnection getExamConn()
    {
        return new SqlConnection(ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString);
    }

    public static DateTime getServerDate
    {
        get { return DateTime.Now; }
    }
}

public static class doeacc_validation_functions_exam
{
    public static string DateToMMDDYYYY(string value)
    {
        DateTime parsed;
        return DateTime.TryParse(value, out parsed) ? parsed.ToString("MM/dd/yyyy") : value;
    }
}
