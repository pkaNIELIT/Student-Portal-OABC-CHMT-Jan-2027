using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;

/// <summary>
/// Hindi (HIN) text for Annexure 13 - ExamSuperintendentAcceptance.aspx and ExamSuperintendentAcceptance_Pdf.aspx.
/// ONE dictionary is used by both: the page gets it as JSON (var ES_HI), the PDF code calls Tr().
///
/// Language choice: the ENG / HIN buttons on the form store the choice in the cookie "esLang" (en | hi).
///   - ExamSuperintendentAcceptance.aspx resets it to "en" every time the form is opened fresh (after the OTP step).
///   - ExamSuperintendentAcceptance_Pdf.aspx reads it (or ?lang=hi / ?lang=en, which wins over the cookie).
///
/// Keys are stored normalised (see Norm): upper case, single spaces, en/em dash = "-".
/// A leading section number ("4.1." / "6.10." / "1-2.") is NOT part of the key; Tr() / the page script put it back.
/// </summary>
public static class ExamAcceptanceHindi
{
    public const string CookieName = "esLang";

    private static readonly Regex NumberPrefix =
        new Regex(@"^(\d+(?:[-.]\d+)*\.?)\s+(.+)$", RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Dictionary<string, string> Map = new Dictionary<string, string>(StringComparer.Ordinal);

    // ---------------------------------------------------------------- helpers
    public static string Norm(string s)
    {
        if (s == null) return "";
        s = s.Replace('\u2013', '-').Replace('\u2014', '-');
        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s.ToUpperInvariant();
    }

    private static void A(string english, string hindi) { Map[Norm(english)] = hindi; }

    /// <summary>Hindi text for an English label / sentence. Unknown text is returned unchanged.</summary>
    public static string Tr(string english)
    {
        if (string.IsNullOrEmpty(english)) return english;
        string n = Norm(english), hi;
        if (Map.TryGetValue(n, out hi)) return hi;
        Match m = NumberPrefix.Match(n);
        if (m.Success && Map.TryGetValue(m.Groups[2].Value, out hi)) return m.Groups[1].Value + " " + hi;
        return english;
    }

    /// <summary>The whole dictionary as a JSON object (written into the page as var ES_HI).</summary>
    public static string ToJson()
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = int.MaxValue;
        return js.Serialize(Map);
    }

    /// <summary>true = Hindi. ?lang=hi / ?lang=en in the address wins; otherwise the cookie set by the ENG / HIN buttons.</summary>
    public static bool IsHindi(HttpRequest r)
    {
        string q = (r.QueryString["lang"] ?? "").Trim().ToLowerInvariant();
        if (q == "hi") return true;
        if (q == "en") return false;
        HttpCookie c = r.Cookies[CookieName];
        return c != null && string.Equals(c.Value, "hi", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Writes the language cookie ("hi" or anything else = "en"). Session cookie, readable by the page script.</summary>
    public static void SetLang(HttpContext ctx, string lang)
    {
        HttpCookie c = new HttpCookie(CookieName, string.Equals(lang, "hi", StringComparison.OrdinalIgnoreCase) ? "hi" : "en");
        c.Path = "/";
        c.HttpOnly = false;                       // the ENG / HIN buttons change it in the browser
        c.Secure = ctx.Request.IsSecureConnection;
        ctx.Response.Cookies.Add(c);
    }

    // ---------------------------------------------------------------- the words
    static ExamAcceptanceHindi()
    {
        // ===== page title / headings =====
        A("ANNEXURE 13 - ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", "अनुलग्नक 13 — परीक्षा अधीक्षक (ES) द्वारा स्वीकृति");
        A("\u2B07 DOWNLOAD BLANK FORM", "\u2B07 खाली फॉर्म डाउनलोड करें");
        A("ANNEXURE 13", "अनुलग्नक 13");
        A("ANNEXURE 13 - PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", "अनुलग्नक 13 – परीक्षा अधीक्षक (ES) द्वारा स्वीकृति हेतु प्रोफार्मा");
        A("PROFORMA FOR ACCEPTANCE BY EXAMINATION SUPERINTENDENT (ES)", "परीक्षा अधीक्षक (ES) द्वारा स्वीकृति हेतु प्रोफार्मा");
        A("NIELIT O | A | B | C & CHMT - O LEVEL EXAMINATION", "NIELIT O | A | B | C एवं CHMT - O लेवल परीक्षा");

        // ===== 1-3 =====
        A("CITY NAME & CENTRE CODE", "शहर का नाम एवं केंद्र कोड");
        A("CITY NAME", "शहर का नाम");
        A("CENTRE CODE", "केंद्र कोड");
        A("NAME OF NIELIT REGIONAL CENTRE", "NIELIT क्षेत्रीय केंद्र का नाम");

        // ===== 4 : ES =====
        A("EXAMINATION SUPERINTENDENT (ES) DETAILS", "परीक्षा अधीक्षक (ES) का विवरण");
        A("NAME OF EXAMINATION SUPERINTENDENT (ES)", "परीक्षा अधीक्षक (ES) का नाम");
        A("NAME OF EXAMINATION SUPERINTENDENT", "परीक्षा अधीक्षक का नाम");
        A("DESIGNATION OF ES", "ES का पदनाम");
        A("NAME AND NUMBER OF ES IDENTITY CARD", "ES के पहचान पत्र का नाम एवं संख्या");
        A("MOBILE OF ES", "ES का मोबाइल नंबर");
        A("ALTERNATE MOBILE OF ES", "ES का वैकल्पिक मोबाइल नंबर");
        A("WHATSAPP NUMBER OF ES", "ES का व्हाट्सऐप नंबर");
        A("EMAIL OF ES", "ES का ईमेल");
        A("ALTERNATE EMAIL OF ES", "ES का वैकल्पिक ईमेल");
        A("ES IDENTITY CARD NAME", "ES के पहचान पत्र का नाम");
        A("ES IDENTITY CARD NUMBER", "ES के पहचान पत्र की संख्या");

        // ===== 5 : AES =====
        A("NAME OF THE ASSISTANT EXAMINATION SUPERINTENDENT (AES) WHO WILL BE LOOKING AFTER EXAMINATION IN THE ABSENCE OF THE EXAMINATION SUPERINTENDENT.",
          "सहायक परीक्षा अधीक्षक (AES) का नाम, जो परीक्षा अधीक्षक की अनुपस्थिति में परीक्षा का कार्य देखेंगे।");
        A("NAME OF AES", "AES का नाम");
        A("DESIGNATION OF AES", "AES का पदनाम");
        A("ID CARD NAME AND ID CARD NUMBER OF AES", "AES के पहचान पत्र का नाम एवं संख्या");
        A("MOBILE OF AES", "AES का मोबाइल नंबर");
        A("ALTERNATE MOBILE OF AES", "AES का वैकल्पिक मोबाइल नंबर");
        A("WHATSAPP NUMBER OF AES", "AES का व्हाट्सऐप नंबर");
        A("EMAIL OF AES", "AES का ईमेल");
        A("ALTERNATE EMAIL OF AES", "AES का वैकल्पिक ईमेल");
        A("AES ID CARD NAME", "AES के पहचान पत्र का नाम");
        A("AES ID CARD NUMBER", "AES के पहचान पत्र की संख्या");

        // ===== 6 : dispatch address =====
        A("FOR COMMUNICATION WHERE EXAMINATION MATERIAL ARE TO BE DISPATCHED (PERMANENT DETAILS)",
          "पत्राचार हेतु, जहाँ परीक्षा सामग्री भेजी जानी है (स्थायी विवरण)");
        A("NAME TO ES", "ES का नाम");
        A("DESIGNATION", "पदनाम");
        A("EXAM CENTER NAME", "परीक्षा केंद्र का नाम");
        A("CONTACT NUMBER", "संपर्क नंबर");
        A("EMAIL ID", "ईमेल आईडी");
        A("ADDRESS LINE 1", "पता पंक्ति 1");
        A("ADDRESS LINE 2", "पता पंक्ति 2");
        A("PERMANENT LAND MARK", "स्थायी लैंडमार्क (पहचान चिह्न)");
        A("STATUS OF VENUE", "स्थल की स्थिति");
        A("STATUS OF VENUE (OTHERS)", "स्थल की स्थिति (अन्य)");
        A("CITY | STATE | DISTRICT | PINCODE", "शहर | राज्य | जिला | पिनकोड");
        A("CITY", "शहर");
        A("STATE", "राज्य");
        A("DISTRICT", "जिला");
        A("PINCODE", "पिनकोड");

        // ===== 7 : venue =====
        A("DETAILS OF VENUE WHERE THE EXAMINATION WOULD BE HELD (PERMANENT DETAILS)",
          "उस स्थल का विवरण जहाँ परीक्षा आयोजित की जाएगी (स्थायी विवरण)");
        A("SAME AS SECTION 6", "खंड 6 के समान");
        A("VENUE NAME AND ADDRESS IS THE SAME AS THE COMMUNICATION ADDRESS GIVEN IN SECTION 6 (COPY ALL DETAILS)",
          "स्थल का नाम एवं पता खंड 6 में दिए गए पत्राचार के पते के समान है (सभी विवरण कॉपी करें)");
        A("NAME OF CONTACT PERSON", "संपर्क व्यक्ति का नाम");

        // ===== 8 : DM =====
        A("DETAILS OF DISTRICT MAGISTRATE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS",
          "जिला मजिस्ट्रेट का विवरण, जिनके अधिकार क्षेत्र में परीक्षा स्थल आता है");
        A("NAME OF DISTRICT MAGISTRATE", "जिला मजिस्ट्रेट का नाम");

        // ===== 9 : police =====
        A("DETAILS OF NEAREST POLICE STATION UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS",
          "निकटतम पुलिस थाने का विवरण, जिसके अधिकार क्षेत्र में परीक्षा स्थल आता है");

        // ===== 10 : post office =====
        A("DETAILS OF NEAREST POST OFFICE UNDER WHOSE JURISDICTION THE EXAM VENUE FALLS",
          "निकटतम डाकघर का विवरण, जिसके अधिकार क्षेत्र में परीक्षा स्थल आता है");
        A("BOOKING OFFICE", "बुकिंग कार्यालय");
        A("TELEPHONE NO. (LANDLINE)", "टेलीफोन नंबर (लैंडलाइन)");

        // ===== 11 : note (3 pieces, same order as on the form) =====
        A("NOTE", "नोट");
        A("IN CASE WHERE THE EXAMINATION SUPERINTENDENT", "ऐसे मामले में जहाँ परीक्षा अधीक्षक");
        A("DOES NOT BELONG TO THE SAME ORGANIZATION / INSTITUTE,", "उसी संगठन / संस्थान का नहीं है,");
        A("WHERE EXAMINATION ARE TO BE CONDUCTED, THEN A PERMISSION LETTER OR A NO OBJECTION CERTIFICATE (NOC) " +
          "MUST BE OBTAINED FROM THE COMPETENT AUTHORITY OF THE ORGANIZATION / INSTITUTE WHERE EXAMINATION " +
          "WILL BE SCHEDULED. " +
          "IN THAT CASE, ADVANCE AMOUNT AND FINAL SETTLEMENT SHALL BE DONE WITH BANK DETAILS OF EXAM. " +
          "SUPERINTENDENT WHOSE BANK DETAILS ARE TO BE MENTIONED AT POINT 12. " +
          "HOWEVER PAYMENT IN RESPECT OF CENTRE CHARGES WILL BE SETTLED IN FAVOR OF EXAM. CENTRE ACCOUNT ONLY " +
          "AND THEREFORE BANK DETAILS OF EXAM. CENTRE IS TO BE FURNISHED IN CLAIM FORM WHILE SUBMITTING THE " +
          "FINAL CLAIM AFTER CONDUCT OF THE EXAMINATION.",
          "जहाँ परीक्षा आयोजित की जानी है, तो उस संगठन / संस्थान के सक्षम प्राधिकारी से अनुमति पत्र अथवा अनापत्ति प्रमाण पत्र (NOC) " +
          "प्राप्त करना अनिवार्य है, जहाँ परीक्षा निर्धारित होगी। ऐसी स्थिति में, अग्रिम राशि एवं अंतिम भुगतान परीक्षा अधीक्षक के बैंक विवरण " +
          "के आधार पर किया जाएगा, जिनके बैंक विवरण बिंदु 12 में दर्शाए जाने हैं। तथापि, केंद्र शुल्क का भुगतान केवल परीक्षा केंद्र के खाते के " +
          "पक्ष में ही किया जाएगा, और इसलिए परीक्षा केंद्र के बैंक विवरण परीक्षा संपन्न होने के पश्चात अंतिम दावा प्रस्तुत करते समय दावा प्रपत्र में देने होंगे।");

        // ===== 12 : bank =====
        A("PROVIDE COMPLETE DETAILS FOR ELECTRONIC TRANSFER OF FUND (CORE BANKING SYSTEM) ALONG WITH A COPY OF CANCELLED CHEQUE OR COPY OF PASSBOOK OF EXAMINATION SUPERINTENDENT (ES).",
          "निधि के इलेक्ट्रॉनिक अंतरण (कोर बैंकिंग प्रणाली) हेतु पूर्ण विवरण दें, साथ में परीक्षा अधीक्षक (ES) के रद्द किए गए चेक की प्रति अथवा पासबुक की प्रति संलग्न करें।");
        A("NAME OF A/C HOLDER", "खाताधारक का नाम");
        A("PAN CARD NUMBER", "पैन कार्ड नंबर");
        A("ACCOUNT TYPE (SB/CURRENT)", "खाते का प्रकार (बचत/चालू)");
        A("ACCOUNT TYPE", "खाते का प्रकार");
        A("ACCOUNT NUMBER", "खाता संख्या");
        A("NAME OF THE BANK", "बैंक का नाम");
        A("BRANCH NAME", "शाखा का नाम");
        A("IFSC CODE", "IFSC कोड");

        // ===== 13 : capacity =====
        A("MAXIMUM NUMBER OF CANDIDATES WHICH CAN BE ACCOMMODATED EACH DAY (SESSION WISE COMPULSORY)",
          "प्रतिदिन समायोजित किए जा सकने वाले अधिकतम परीक्षार्थियों की संख्या (सत्रवार अनिवार्य)");
        A("MAXIMUM CAPACITY", "अधिकतम क्षमता");
        A("FN (CANDIDATES)", "पूर्वाह्न FN (परीक्षार्थी)");
        A("AN (CANDIDATES)", "अपराह्न AN (परीक्षार्थी)");

        // ===== 14 : undertaking =====
        A("UNDERTAKING", "वचनबद्धता");
        A("I DO NOT HAVE ANY PERSONAL INTEREST IN ANY INSTITUTE(S) OR STUDENT(S) CONNECTED WITH NIELIT EXAMINATIONS TO BE HELD IN THE CURRENT EXAMINATION CYCLE. " +
          "IN THE EVENT OF HAVING ANY PERSONAL INTEREST, IN ANY INSTITUTE(S) OR STUDENT(S), CONNECTED WITH THE EXAMINATION, I SHALL INFORM NIELIT AND FORTHWITH NOT SERVE WITH THE SAID EXAMINATION.",
          "मेरा चालू परीक्षा चक्र में आयोजित होने वाली NIELIT परीक्षाओं से जुड़े किसी भी संस्थान या विद्यार्थी में कोई व्यक्तिगत हित नहीं है। " +
          "परीक्षा से जुड़े किसी संस्थान या विद्यार्थी में कोई व्यक्तिगत हित होने की स्थिति में, मैं NIELIT को सूचित करूँगा/करूँगी तथा तत्काल उक्त परीक्षा में सेवा देना बंद कर दूँगा/दूँगी।");
        A("IN CASE, ANY EVENT OF UNFAIR MEANS AS INDICATED IN THE SOP FOR THE CONDUCT OF THEORY EXAMINATIONS TOOK PLACE AT MY INSTITUTE, THE PENALTIES AS MENTIONED IN THE SOP MAY BE IMPOSED ON THE INSTITUTE. " +
          "ALSO, IF ANY STAFF OF EXAMINATION CENTRE IS FOUND INDULGED IN MALPRACTICES/IRREGULARITIES AT EXAMINATION CENTRE DIRECTLY/INDIRECTLY DURING EXAMINATION, " +
          "I UNDERTAKE THAT I SHALL REFUND THE ENTIRE ADVANCE AMOUNT AND ACCEPT THE PENALTY AS DECIDED BY NIELIT WITHOUT FAIL. " +
          "NIELIT SHALL HAVE FULL RIGHT TO INITIATE ACTION AS DEEMED FIT UNDER LAW OF LAND.",
          "यदि मेरे संस्थान में सैद्धांतिक परीक्षाओं के संचालन हेतु SOP में उल्लिखित किसी भी अनुचित साधन की घटना होती है, तो SOP में वर्णित दंड संस्थान पर लगाया जा सकता है। " +
          "साथ ही, यदि परीक्षा केंद्र का कोई भी कर्मचारी परीक्षा के दौरान परीक्षा केंद्र पर प्रत्यक्ष/अप्रत्यक्ष रूप से कदाचार/अनियमितताओं में संलिप्त पाया जाता है, " +
          "तो मैं वचन देता/देती हूँ कि मैं संपूर्ण अग्रिम राशि वापस करूँगा/करूँगी और NIELIT द्वारा निर्धारित दंड को बिना किसी चूक के स्वीकार करूँगा/करूँगी। " +
          "NIELIT को देश के कानून के अंतर्गत उचित समझी जाने वाली कार्रवाई प्रारंभ करने का पूर्ण अधिकार होगा।");
        A("SIGNATURE", "हस्ताक्षर");
        A("NAME", "नाम");
        A("PLACE", "स्थान");
        A("DATE", "दिनांक");
        A("NOTE: IT IS MANDATORY TO FILL EACH COLUMN OF ACCEPTANCE PROFORMA.", "नोट: स्वीकृति प्रोफार्मा के प्रत्येक कॉलम को भरना अनिवार्य है।");
        A("PLEASE TICK BOTH UNDERTAKING POINTS MANUALLY.", "कृपया दोनों वचनबद्धता बिंदुओं पर हाथ से टिक करें।");

        // ===== small labels used inside the PDF =====
        A("ID CARD NAME", "पहचान पत्र का नाम");
        A("ID CARD NUMBER", "पहचान पत्र संख्या");

        // ===== buttons =====
        A("SUBMIT & GENERATE PDF", "सबमिट करें एवं PDF बनाएँ");
        A("RE-SUBMIT & GENERATE PDF", "पुनः सबमिट करें एवं PDF बनाएँ");
        A("CLEAR FORM", "फॉर्म साफ़ करें");

        // ===== drop-down items (shown text only; the posted VALUE never changes) =====
        A("-- SELECT --", "-- चुनें --");
        A("NIELIT REGIONAL CENTER", "NIELIT क्षेत्रीय केंद्र");
        A("GOVT.", "सरकारी");
        A("SEMI-GOVT.", "अर्ध-सरकारी");
        A("AIDED", "अनुदान प्राप्त");
        A("AUTONOMOUS BODY", "स्वायत्त निकाय");
        A("PRIVATE", "निजी");
        A("OTHERS", "अन्य");
        A("SB", "बचत (SB)");
        A("CURRENT", "चालू (CURRENT)");

        // ===== placeholders =====
        A("10-DIGIT ALTERNATE MOBILE", "10 अंकों का वैकल्पिक मोबाइल नंबर");
        A("10-DIGIT MOBILE NUMBER", "10 अंकों का मोबाइल नंबर");
        A("10-DIGIT WHATSAPP NUMBER", "10 अंकों का व्हाट्सऐप नंबर");
        A("ALTERNATE EMAIL ADDRESS", "वैकल्पिक ईमेल पता");
        A("EMAIL ADDRESS", "ईमेल पता");
        A("LANDMARK", "लैंडमार्क");
        A("MAX. CAPACITY", "अधिकतम क्षमता");
        A("PLEASE SPECIFY OTHER STATUS OF VENUE", "कृपया स्थल की अन्य स्थिति बताएँ");
        A("RE-ENTER EMAIL ADDRESS TO CONFIRM", "पुष्टि हेतु ईमेल पता पुनः दर्ज करें");
        A("RE-ENTER NUMBER TO CONFIRM", "पुष्टि हेतु नंबर पुनः दर्ज करें");
        A("TELEPHONE NUMBER", "टेलीफोन नंबर");
        A("TYPE OF ID CARD LIKE AADHAAR, PAN, ETC.", "पहचान पत्र का प्रकार, जैसे आधार, पैन आदि");
        A("DD/MM/YYYY", "dd/mm/yyyy (दिन/माह/वर्ष)");

        // ===== messages shown by the validators (client side) =====
        A("REQUIRED", "आवश्यक");
        A("ALTERNATE EMAIL MUST BE DIFFERENT FROM EMAIL", "वैकल्पिक ईमेल, ईमेल से भिन्न होना चाहिए");
        A("DOES NOT MATCH - PLEASE RE-ENTER", "मेल नहीं खाता - कृपया पुनः दर्ज करें");
        A("ENTER VALID IFSC CODE (EXACTLY 11 CHARACTERS)", "मान्य IFSC कोड दर्ज करें (ठीक 11 अक्षर)");
        A("ENTER VALID PAN CARD NUMBER(E.G. AAAAA0000A)", "मान्य पैन कार्ड नंबर दर्ज करें (उदा. AAAAA0000A)");
        A("ENTER VALID 10-DIGIT MOBILE", "मान्य 10 अंकों का मोबाइल नंबर दर्ज करें");
        A("ENTER VALID EMAIL", "मान्य ईमेल दर्ज करें");
        A("ID CARD NAME IS REQUIRED", "पहचान पत्र का नाम आवश्यक है");
        A("ID CARD NUMBER IS REQUIRED", "पहचान पत्र की संख्या आवश्यक है");
        A("MAXIMUM CAPACITY IS REQUIRED", "अधिकतम क्षमता आवश्यक है");
        A("MAX 14 DIGITS, ONE HYPHEN (-) ALLOWED IN BETWEEN", "अधिकतम 14 अंक, बीच में एक हाइफ़न (-) की अनुमति है");
        A("PINCODE MUST BE EXACTLY 6 DIGITS", "पिनकोड ठीक 6 अंकों का होना चाहिए");
        A("PLEASE ACCEPT BOTH UNDERTAKING POINTS", "कृपया दोनों वचनबद्धता बिंदु स्वीकार करें");
        A("PLEASE RE-ENTER TO CONFIRM", "पुष्टि हेतु कृपया पुनः दर्ज करें");
        A("PLEASE SPECIFY THE STATUS OF VENUE", "कृपया स्थल की स्थिति बताएँ");

        // ===== messages written by the code-behind / auto save =====
        A("THE CHARACTERS < AND > ARE NOT ALLOWED. PLEASE REMOVE THEM AND SUBMIT AGAIN.", "< और > अक्षरों की अनुमति नहीं है। कृपया उन्हें हटाकर पुनः सबमिट करें।");
        A("MAXIMUM CAPACITY IS REQUIRED AND MUST BE A NUMBER (MAXIMUM 4 DIGITS).", "अधिकतम क्षमता आवश्यक है और यह एक संख्या होनी चाहिए (अधिकतम 4 अंक)।");
        A("PLEASE ACCEPT BOTH UNDERTAKING POINTS IN SECTION 14.", "कृपया खंड 14 में दोनों वचनबद्धता बिंदु स्वीकार करें।");
        A("ES ID CARD NUMBER MUST CONTAIN ONLY LETTERS AND DIGITS.", "ES के पहचान पत्र की संख्या में केवल अक्षर और अंक होने चाहिए।");
        A("AES ID CARD NUMBER MUST CONTAIN ONLY LETTERS AND DIGITS.", "AES के पहचान पत्र की संख्या में केवल अक्षर और अंक होने चाहिए।");
        A("SOMETHING WENT WRONG WHILE SAVING. PLEASE TRY AGAIN.", "सहेजते समय कुछ त्रुटि हुई। कृपया पुनः प्रयास करें।");
        A("NO STATES ARE CONFIGURED FOR THIS REGIONAL CENTER. PLEASE CONTACT THE REGIONAL CENTER / ADMINISTRATOR.",
          "इस क्षेत्रीय केंद्र के लिए कोई राज्य कॉन्फ़िगर नहीं है। कृपया क्षेत्रीय केंद्र / प्रशासक से संपर्क करें।");
        A("YOUR AUTO-SAVED DRAFT HAS BEEN RESTORED. PLEASE CONTINUE AND CLICK SUBMIT & GENERATE PDF WHEN DONE.",
          "आपका स्वतः सहेजा गया ड्राफ्ट पुनः लोड कर दिया गया है। कृपया जारी रखें और पूर्ण होने पर \"सबमिट करें एवं PDF बनाएँ\" पर क्लिक करें।");
        A("YOUR PREVIOUSLY SUBMITTED DETAILS ARE SHOWN BELOW. IF YOU EDIT ANYTHING, A NEW VERSION IS SAVED WHEN YOU CLICK RE-SUBMIT & GENERATE PDF; IF YOU CHANGE NOTHING, THE SAME PDF IS SHOWN AGAIN.",
          "आपके पहले सबमिट किए गए विवरण नीचे दिखाए गए हैं। यदि आप कुछ भी संपादित करते हैं, तो \"पुनः सबमिट करें एवं PDF बनाएँ\" पर क्लिक करने पर नया संस्करण सहेजा जाएगा; यदि आप कुछ नहीं बदलते, तो वही PDF पुनः दिखाया जाएगा।");
        A("SESSION EXPIRED - PLEASE OPEN YOUR LINK AGAIN AND VERIFY THE OTP.", "सत्र समाप्त हो गया - कृपया अपना लिंक पुनः खोलें और OTP सत्यापित करें।");
    }
}
