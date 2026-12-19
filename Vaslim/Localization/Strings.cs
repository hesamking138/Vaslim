namespace Vaslim.Localization;

/// <summary>All UI text. Add a language by adding a dictionary and registering it in <see cref="Tables"/>.</summary>
public static class Strings
{
    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? _tables;

    /// <summary>Language code to string table. (Lazy: the tables below are initialised after this member.)</summary>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Tables =>
        _tables ??= new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en"] = English,
            ["fa"] = Farsi,
        };

    public static string Get(string language, string key)
    {
        if (Tables.TryGetValue(language, out var table) && table.TryGetValue(key, out var text))
            return text;
        if (English.TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    private static IReadOnlyDictionary<string, string> English { get; } = new Dictionary<string, string>
    {
        // Navigation
        ["Nav_Diagnostics"] = "Diagnostics",
        ["Nav_Monitor"] = "Monitoring",
        ["Nav_Servers"] = "Game servers",
        ["Nav_Settings"] = "Settings",

        // Common
        ["Common_Error"] = "Error",
        ["Common_Cancel"] = "Cancel",
        ["Common_Open"] = "Open",
        ["Common_Closed"] = "Closed",
        ["Common_Success"] = "Success",
        ["Common_Failed"] = "Failed",
        ["Common_Timeout"] = "Timed out",
        ["Common_Fetching"] = "Fetching…",
        ["Common_Unknown"] = "Unknown",
        ["Common_NotFound"] = "Not found",

        // Diagnostics
        ["Diag_Title"] = "Network diagnostics",
        ["Diag_Subtitle"] = "Connectivity, latency and DNS checks",
        ["Diag_Connectivity"] = "Internet connectivity",
        ["Diag_Download"] = "Download",
        ["Diag_Upload"] = "Upload",
        ["Diag_DataUsed"] = "Data used",
        ["Diag_Status_Idle"] = "Idle",
        ["Diag_Status_Testing"] = "Testing",
        ["Diag_Status_Online"] = "Online",
        ["Diag_Status_Offline"] = "Offline",
        ["Diag_DnsServer"] = "DNS server",
        ["Diag_Run"] = "Run diagnostics",
        ["Diag_Running"] = "Running…",
        ["Diag_Copy"] = "Copy results",

        ["Card_Ping_Title"] = "ICMP ping",
        ["Card_Ping_Idle"] = "Ready",
        ["Card_Ping_Reply"] = "Reply from {0}",
        ["Card_Ping_NoReply"] = "No reply from {0}",
        ["Card_Tcp_Title"] = "TCP handshake",
        ["Card_Tcp_Idle"] = "Port 80 status",
        ["Card_Tcp_Reachable"] = "Port 80 reachable",
        ["Card_Tcp_Refused"] = "Connection refused",
        ["Card_Udp_Title"] = "UDP probe",
        ["Card_Udp_Idle"] = "Port 53",
        ["Card_Udp_Active"] = "Port 53 answered",
        ["Card_Udp_Blocked"] = "UDP/DNS blocked",
        ["Card_Dns_Title"] = "DNS resolution",
        ["Card_Dns_Idle"] = "Latency / IP",
        ["Card_Dns_Resolved"] = "Resolved by {0} in {1} ms",
        ["Card_Dns_NoAnswer"] = "No answer from {0}",
        ["Card_Dns_NoRecord"] = "{0} returned no address",
        ["Card_PublicIp_Title"] = "Public IP",
        ["Card_PublicIp_Idle"] = "External",
        ["Card_LocalIp_Title"] = "Local IP",
        ["Card_LocalIp_Idle"] = "Internal",

        // Monitor
        ["Monitor_Title"] = "Live site monitor",
        ["Monitor_Subtitle"] = "Service reachability, refreshed every 30 seconds",
        ["Monitor_Summary"] = "{0} of {1} online",
        ["Monitor_Checking"] = "Checking…",
        ["Monitor_Online"] = "Online",
        ["Monitor_Offline"] = "Offline",

        // Servers
        ["Servers_Title"] = "Server latency",
        ["Servers_Subtitle"] = "Live ping to game and cloud endpoints",
        ["Servers_Services"] = "Services",
        ["Servers_Choose"] = "Choose service",
        ["Servers_Select"] = "Select a service",
        ["Servers_Empty"] = "Choose a service to start measuring latency.",
        ["Servers_Latency"] = "Latency",
        ["Servers_Endpoints"] = "{0} endpoints",
        ["Servers_Measuring"] = "Measuring…",
        ["Servers_AllDown"] = "No endpoint reachable",
        ["Servers_Summary"] = "Best {0} ms · Average {1} ms",

        // Settings
        ["Settings_Title"] = "Settings",
        ["Settings_Subtitle"] = "Application preferences",
        ["Settings_Language"] = "Language",
        ["Settings_LanguageHint"] = "Choose the display language. Farsi switches the layout to right-to-left.",
        ["Settings_About"] = "About",
        ["Settings_Version"] = "Version",
    };

    private static IReadOnlyDictionary<string, string> Farsi { get; } = new Dictionary<string, string>
    {
        // Navigation
        ["Nav_Diagnostics"] = "تست",
        ["Nav_Monitor"] = "تست سایتی",
        ["Nav_Servers"] = "سرور بازی",
        ["Nav_Settings"] = "تنظیمات",

        // Common
        ["Common_Error"] = "خطا",
        ["Common_Cancel"] = "انصراف",
        ["Common_Open"] = "باز",
        ["Common_Closed"] = "بسته",
        ["Common_Success"] = "موفق",
        ["Common_Failed"] = "ناموفق",
        ["Common_Timeout"] = "بدون پاسخ",
        ["Common_Fetching"] = "در حال دریافت…",
        ["Common_Unknown"] = "نامشخص",
        ["Common_NotFound"] = "یافت نشد",

        // Diagnostics
        ["Diag_Title"] = "تست شبکه",
        ["Diag_Subtitle"] = "بررسی اتصال، تأخیر و DNS",
        ["Diag_Connectivity"] = "اتصال اینترنت",
        ["Diag_Download"] = "دانلود",
        ["Diag_Upload"] = "آپلود",
        ["Diag_DataUsed"] = "داده مصرفی",
        ["Diag_Status_Idle"] = "آماده",
        ["Diag_Status_Testing"] = "در حال تست",
        ["Diag_Status_Online"] = "آنلاین",
        ["Diag_Status_Offline"] = "آفلاین",
        ["Diag_DnsServer"] = "سرور DNS",
        ["Diag_Run"] = "اجرای تست",
        ["Diag_Running"] = "در حال اجرا…",
        ["Diag_Copy"] = "کپی نتایج",

        ["Card_Ping_Title"] = "پینگ ICMP",
        ["Card_Ping_Idle"] = "آماده",
        ["Card_Ping_Reply"] = "پاسخ از {0}",
        ["Card_Ping_NoReply"] = "پاسخی از {0} دریافت نشد",
        ["Card_Tcp_Title"] = "اتصال TCP",
        ["Card_Tcp_Idle"] = "وضعیت پورت 80",
        ["Card_Tcp_Reachable"] = "پورت 80 در دسترس است",
        ["Card_Tcp_Refused"] = "اتصال برقرار نشد",
        ["Card_Udp_Title"] = "اتصال UDP",
        ["Card_Udp_Idle"] = "پورت 53",
        ["Card_Udp_Active"] = "پورت 53 پاسخ داد",
        ["Card_Udp_Blocked"] = "UDP/DNS مسدود است",
        ["Card_Dns_Title"] = "رزولوشن DNS",
        ["Card_Dns_Idle"] = "تأخیر / آدرس IP",
        ["Card_Dns_Resolved"] = "پاسخ از {0} در {1} ms",
        ["Card_Dns_NoAnswer"] = "پاسخی از {0} دریافت نشد",
        ["Card_Dns_NoRecord"] = "{0} آدرسی برنگرداند",
        ["Card_PublicIp_Title"] = "IP عمومی",
        ["Card_PublicIp_Idle"] = "خارجی",
        ["Card_LocalIp_Title"] = "IP محلی",
        ["Card_LocalIp_Idle"] = "داخلی",

        // Monitor
        ["Monitor_Title"] = "تست سایت ها ",
        ["Monitor_Subtitle"] = "دسترسی‌پذیری سرویس‌ها، به‌روزرسانی هر 30 ثانیه",
        ["Monitor_Summary"] = "{0} از {1} آنلاین",
        ["Monitor_Checking"] = "در حال بررسی…",
        ["Monitor_Online"] = "آنلاین",
        ["Monitor_Offline"] = "آفلاین",

        // Servers
        ["Servers_Title"] = "تأخیر سرورها",
        ["Servers_Subtitle"] = "پینگ زنده به سرورهای بازی و ابری",
        ["Servers_Services"] = "سرویس‌ها",
        ["Servers_Choose"] = "انتخاب سرویس",
        ["Servers_Select"] = "یک سرویس انتخاب کنید",
        ["Servers_Empty"] = "برای شروع اندازه‌گیری تأخیر، یک سرویس انتخاب کنید.",
        ["Servers_Latency"] = "تأخیر",
        ["Servers_Endpoints"] = "{0} نقطه اتصال",
        ["Servers_Measuring"] = "در حال اندازه‌گیری…",
        ["Servers_AllDown"] = "هیچ سروری در دسترس نیست",
        ["Servers_Summary"] = "بهترین {0} ms · میانگین {1} ms",

        // Settings
        ["Settings_Title"] = "تنظیمات",
        ["Settings_Subtitle"] = "ترجیحات برنامه",
        ["Settings_Language"] = "زبان",
        ["Settings_LanguageHint"] = "زبان نمایش را انتخاب کنید. با انتخاب فارسی، چیدمان برنامه راست‌به‌چپ می‌شود.",
        ["Settings_About"] = "درباره",
        ["Settings_Version"] = "نسخه",
    };
}
