using System;
using System.Configuration;
using System.Data.SqlClient;

public static class ConsentUploadService
{
    public static bool IsOutdated(int formVersion, int signedVersion)
    {
        int signedAs = signedVersion > 0 ? signedVersion : 1;
        return formVersion > signedAs;
    }

    public static void GetConsentInfo(int venueId, out int acceptanceId, out int latestVersion, out int signedVersion)
    {
        acceptanceId = 0;
        latestVersion = 0;
        signedVersion = 0;

        try
        {
            using (SqlConnection conn = new SqlConnection(ConnString()))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP 1
                         ISNULL(cs.Last_Acceptance_ID, (SELECT MAX(a.ID) FROM dbo.Venue_ES_Acceptance a WHERE a.venue_id = @v)) AS acc_id,
                         ISNULL(cs.Form_Version, 0)   AS form_ver,
                         ISNULL(cs.Signed_Version, 0) AS signed_ver
                  FROM (SELECT 1 AS x) d
                  LEFT JOIN dbo.Exam_Venue_Consent_Submit cs ON cs.Venue_ID = @v
                  ORDER BY cs.Last_Submit_On DESC", conn))
            {
                cmd.Parameters.AddWithValue("@v", venueId);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        if (reader["acc_id"] != DBNull.Value)
                            int.TryParse(reader["acc_id"].ToString(), out acceptanceId);
                        latestVersion = Convert.ToInt32(reader["form_ver"]);
                        signedVersion = Convert.ToInt32(reader["signed_ver"]);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentUploadService.GetConsentInfo: " + ex);
            latestVersion = 0;
            signedVersion = 0;

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString()))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT MAX(ID) FROM dbo.Venue_ES_Acceptance WHERE venue_id = @v", conn))
                {
                    cmd.Parameters.AddWithValue("@v", venueId);
                    conn.Open();
                    object value = cmd.ExecuteScalar();
                    if (value != null && value != DBNull.Value)
                        int.TryParse(value.ToString(), out acceptanceId);
                }
            }
            catch
            {
                acceptanceId = 0;
            }
        }
    }

    private static string ConnString()
    {
        return ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString;
    }
}

public static class ConsentFreezeGuard
{
    public const string FrozenMessage = "Venues are frozen by HO. You cannot make any further changes. The consent link is closed until HO unfreezes the venue. Contact HO if a change is needed.";

    public static bool IsBlocked(int venueId, out string message)
    {
        message = string.Empty;
        if (venueId <= 0)
            return false;

        try
        {
            using (SqlConnection conn = new SqlConnection(
                ConfigurationManager.ConnectionStrings["EConnectContext"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT CASE WHEN EXISTS
                  (
                      SELECT 1
                      FROM dbo.Exam_Venues v
                      WHERE v.Venue_ID = @venue_id
                        AND (
                            ISNULL(v.Freeze_Status, 0) = 1
                            OR EXISTS
                            (
                                SELECT 1
                                FROM dbo.OABC_History h
                                WHERE h.Action_Type = 'FREEZE_CONFIRM'
                                  AND h.Exam_Month = v.Exam_Month
                                  AND h.Exam_Year = v.Exam_Year
                            )
                            OR EXISTS
                            (
                                SELECT 1
                                FROM dbo.OABC_RC_Freeze f
                                WHERE f.Rc_ID = v.Rc_ID
                                  AND f.Exam_Month = v.Exam_Month
                                  AND f.Exam_Year = v.Exam_Year
                                  AND f.Is_Frozen = 1
                            )
                        )
                  ) THEN 1 ELSE 0 END", conn))
            {
                cmd.Parameters.AddWithValue("@venue_id", venueId);
                conn.Open();
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                {
                    message = FrozenMessage;
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("ConsentFreezeGuard.IsBlocked: " + ex);
        }

        return false;
    }
}
