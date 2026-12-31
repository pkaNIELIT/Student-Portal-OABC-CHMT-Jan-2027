using System;
using EConnect.DAL;
using EConnect.NIELIT;

public class apaarResponse
{
    public string status { get; set; }
    public string statuscode { get; set; }
    public string status_code { get; set; }
    public string message { get; set; }
    public string cname { get; set; }
    public string dob { get; set; }
    public string gender { get; set; }

    public static int saveResponse(string apaarId, string status, string errorCode, string message, string cname, string responseContent)
    {
        bool parsedStatus = status == "1";

        using (EConnectContext context = new EConnectContext())
        {
            apaarResponseRecd record = new apaarResponseRecd();
            record.abc_account_id = apaarId;
            record.cname = cname;
            record.status = parsedStatus;
            record.statuscode = errorCode;
            record.status_code = errorCode;
            record.message = message;
            record.responseContent = responseContent;
            record.messageCode = errorCode;
            record.nameMatch = false;
            record.birthYearMatch = false;
            record.genderMatch = false;
            record.enterByID = 1;
            record.enterDate = DateTime.Now;

            context.apaarResponseRecd.Add(record);
            return context.SaveChanges();
        }
    }
}
