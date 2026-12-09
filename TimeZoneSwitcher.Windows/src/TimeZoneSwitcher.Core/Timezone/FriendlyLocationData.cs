namespace TimeZoneSwitcher.Core.Timezone;

public sealed record FriendlyLocation(
    string Country,
    string City,
    string CountryCode,
    string Region,
    IReadOnlyList<string> Aliases,
    string? StandardAbbreviation = null,
    string? DaylightAbbreviation = null)
{
    public string Flag => FriendlyLocationData.CountryCodeToFlag(CountryCode);
}

public static class FriendlyLocationData
{
    public static readonly IReadOnlyList<string> PopularIanaIds =
    [
        "America/Los_Angeles",
        "America/New_York",
        "America/Chicago",
        "America/Phoenix",
        "America/Toronto",
        "Europe/London",
        "Europe/Paris",
        "Europe/Berlin",
        "Europe/Rome",
        "Europe/Madrid",
        "Asia/Dubai",
        "Asia/Singapore",
        "Asia/Tokyo",
        "Asia/Seoul",
        "Australia/Sydney",
        "Asia/Kolkata",
        "Asia/Hong_Kong",
        "Asia/Shanghai"
    ];

    public static readonly IReadOnlyList<string> Regions =
    [
        "Africa",
        "America",
        "Antarctica",
        "Asia",
        "Atlantic",
        "Australia",
        "Europe",
        "Indian",
        "Pacific"
    ];

    private static readonly Dictionary<string, FriendlyLocation> ExplicitMappings = new(StringComparer.OrdinalIgnoreCase)
    {
        // Americas
        ["America/Los_Angeles"] = new("United States", "Los Angeles", "US", "America", ["USA", "California", "San Francisco", "Seattle", "PST", "PDT", "Pacific Time"], "PST", "PDT"),
        ["America/New_York"] = new("United States", "New York", "US", "America", ["USA", "NYC", "Boston", "Washington", "EST", "EDT", "Eastern Time"], "EST", "EDT"),
        ["America/Chicago"] = new("United States", "Chicago", "US", "America", ["USA", "Texas", "Dallas", "Houston", "CST", "CDT", "Central Time"], "CST", "CDT"),
        ["America/Denver"] = new("United States", "Denver", "US", "America", ["USA", "Colorado", "MST", "MDT", "Mountain Time"], "MST", "MDT"),
        ["America/Phoenix"] = new("United States", "Phoenix", "US", "America", ["USA", "Arizona", "MST", "Mountain Standard Time"], "MST", "MST"),
        ["America/Anchorage"] = new("United States", "Anchorage", "US", "America", ["USA", "Alaska", "AKST", "AKDT"], "AKST", "AKDT"),
        ["Pacific/Honolulu"] = new("United States", "Honolulu", "US", "Pacific", ["USA", "Hawaii", "HST"], "HST", "HST"),
        ["America/Toronto"] = new("Canada", "Toronto", "CA", "America", ["Ontario", "Montreal", "EST", "EDT", "Eastern Time"], "EST", "EDT"),
        ["America/Vancouver"] = new("Canada", "Vancouver", "CA", "America", ["BC", "PST", "PDT", "Pacific Time"], "PST", "PDT"),
        ["America/Mexico_City"] = new("Mexico", "Mexico City", "MX", "America", ["CDMX", "CST"], "CST", "CST"),
        ["America/Sao_Paulo"] = new("Brazil", "Sao Paulo", "BR", "America", ["Rio de Janeiro", "BRT"], "BRT", "BRT"),
        ["America/Argentina/Buenos_Aires"] = new("Argentina", "Buenos Aires", "AR", "America", ["ART"], "ART", "ART"),
        ["America/Bogota"] = new("Colombia", "Bogota", "CO", "America", ["COT"], "COT", "COT"),
        ["America/Lima"] = new("Peru", "Lima", "PE", "America", ["PET"], "PET", "PET"),
        ["America/Santiago"] = new("Chile", "Santiago", "CL", "America", ["CLT", "CLST"], "CLT", "CLST"),

        // Europe
        ["Europe/London"] = new("United Kingdom", "London", "GB", "Europe", ["UK", "Britain", "England", "GMT", "BST"], "GMT", "BST"),
        ["Europe/Dublin"] = new("Ireland", "Dublin", "IE", "Europe", ["GMT", "IST"], "GMT", "IST"),
        ["Europe/Paris"] = new("France", "Paris", "FR", "Europe", ["CET", "CEST"], "CET", "CEST"),
        ["Europe/Berlin"] = new("Germany", "Berlin", "DE", "Europe", ["Munich", "Frankfurt", "CET", "CEST"], "CET", "CEST"),
        ["Europe/Rome"] = new("Italy", "Rome", "IT", "Europe", ["Milan", "CET", "CEST"], "CET", "CEST"),
        ["Europe/Madrid"] = new("Spain", "Madrid", "ES", "Europe", ["Barcelona", "CET", "CEST"], "CET", "CEST"),
        ["Europe/Amsterdam"] = new("Netherlands", "Amsterdam", "NL", "Europe", ["Holland", "CET", "CEST"], "CET", "CEST"),
        ["Europe/Zurich"] = new("Switzerland", "Zurich", "CH", "Europe", ["Geneva", "CET", "CEST"], "CET", "CEST"),
        ["Europe/Stockholm"] = new("Sweden", "Stockholm", "SE", "Europe", ["CET", "CEST"], "CET", "CEST"),
        ["Europe/Warsaw"] = new("Poland", "Warsaw", "PL", "Europe", ["CET", "CEST"], "CET", "CEST"),
        ["Europe/Athens"] = new("Greece", "Athens", "GR", "Europe", ["EET", "EEST"], "EET", "EEST"),
        ["Europe/Istanbul"] = new("Turkey", "Istanbul", "TR", "Europe", ["Ankara", "TRT"], "TRT", "TRT"),
        ["Europe/Moscow"] = new("Russia", "Moscow", "RU", "Europe", ["MSK"], "MSK", "MSK"),
        ["Europe/Lisbon"] = new("Portugal", "Lisbon", "PT", "Europe", ["WET", "WEST"], "WET", "WEST"),

        // Asia
        ["Asia/Kolkata"] = new("India", "Kolkata", "IN", "Asia", ["New Delhi", "Mumbai", "Bangalore", "Chennai", "Calcutta", "IST", "IN", "Bharat"], "IST", "IST"),
        ["Asia/Calcutta"] = new("India", "Kolkata", "IN", "Asia", ["New Delhi", "Mumbai", "Bangalore", "IST", "IN", "Bharat"], "IST", "IST"),
        ["Asia/Dubai"] = new("United Arab Emirates", "Dubai", "AE", "Asia", ["UAE", "Abu Dhabi", "GST", "Gulf Standard Time"], "GST", "GST"),
        ["Asia/Riyadh"] = new("Saudi Arabia", "Riyadh", "SA", "Asia", ["AST", "KSA"], "AST", "AST"),
        ["Asia/Jerusalem"] = new("Israel", "Jerusalem", "IL", "Asia", ["Tel Aviv", "IST", "IDT"], "IST", "IDT"),
        ["Asia/Singapore"] = new("Singapore", "Singapore", "SG", "Asia", ["SGT", "SG"], "SGT", "SGT"),
        ["Asia/Tokyo"] = new("Japan", "Tokyo", "JP", "Asia", ["Osaka", "JST", "JP"], "JST", "JST"),
        ["Asia/Seoul"] = new("South Korea", "Seoul", "KR", "Asia", ["Korea", "KST", "KR"], "KST", "KST"),
        ["Asia/Hong_Kong"] = new("Hong Kong", "Hong Kong", "HK", "Asia", ["HKT", "HK"], "HKT", "HKT"),
        ["Asia/Shanghai"] = new("China", "Shanghai", "CN", "Asia", ["Beijing", "Shenzhen", "CST", "CN"], "CST", "CST"),
        ["Asia/Taipei"] = new("Taiwan", "Taipei", "TW", "Asia", ["CST", "TW"], "CST", "CST"),
        ["Asia/Bangkok"] = new("Thailand", "Bangkok", "TH", "Asia", ["ICT", "TH"], "ICT", "ICT"),
        ["Asia/Jakarta"] = new("Indonesia", "Jakarta", "ID", "Asia", ["WIB", "ID"], "WIB", "WIB"),
        ["Asia/Manila"] = new("Philippines", "Manila", "PH", "Asia", ["PHT", "PH"], "PHT", "PHT"),
        ["Asia/Karachi"] = new("Pakistan", "Karachi", "PK", "Asia", ["Lahore", "Islamabad", "PKT"], "PKT", "PKT"),
        ["Asia/Dhaka"] = new("Bangladesh", "Dhaka", "BD", "Asia", ["BST", "BD"], "BST", "BST"),
        ["Asia/Kathmandu"] = new("Nepal", "Kathmandu", "NP", "Asia", ["NPT", "NP"], "NPT", "NPT"),
        ["Asia/Colombo"] = new("Sri Lanka", "Colombo", "LK", "Asia", ["IST", "LK"], "IST", "IST"),

        // Australia & Pacific
        ["Australia/Sydney"] = new("Australia", "Sydney", "AU", "Australia", ["Melbourne", "Canberra", "AEST", "AEDT", "AU"], "AEST", "AEDT"),
        ["Australia/Melbourne"] = new("Australia", "Melbourne", "AU", "Australia", ["AEST", "AEDT", "AU"], "AEST", "AEDT"),
        ["Australia/Brisbane"] = new("Australia", "Brisbane", "AU", "Australia", ["Queensland", "AEST", "AU"], "AEST", "AEST"),
        ["Australia/Perth"] = new("Australia", "Perth", "AU", "Australia", ["AWST", "AU"], "AWST", "AWST"),
        ["Australia/Adelaide"] = new("Australia", "Adelaide", "AU", "Australia", ["ACST", "ACDT", "AU"], "ACST", "ACDT"),
        ["Pacific/Auckland"] = new("New Zealand", "Auckland", "NZ", "Pacific", ["Wellington", "NZST", "NZDT", "NZ"], "NZST", "NZDT"),
        ["Pacific/Fiji"] = new("Fiji", "Suva", "FJ", "Pacific", ["FJT"], "FJT", "FJT"),

        // Africa
        ["Africa/Cairo"] = new("Egypt", "Cairo", "EG", "Africa", ["EET", "EEST"], "EET", "EEST"),
        ["Africa/Johannesburg"] = new("South Africa", "Johannesburg", "ZA", "Africa", ["Cape Town", "SAST", "ZA"], "SAST", "SAST"),
        ["Africa/Lagos"] = new("Nigeria", "Lagos", "NG", "Africa", ["WAT", "NG"], "WAT", "WAT"),
        ["Africa/Nairobi"] = new("Kenya", "Nairobi", "KE", "Africa", ["EAT", "KE"], "EAT", "EAT"),
        ["Africa/Casablanca"] = new("Morocco", "Casablanca", "MA", "Africa", ["WET", "WEST"], "WET", "WEST"),

        // Atlantic & Indian & Antarctica
        ["Atlantic/Reykjavik"] = new("Iceland", "Reykjavik", "IS", "Atlantic", ["GMT", "IS"], "GMT", "GMT"),
        ["Atlantic/Azores"] = new("Portugal", "Azores", "PT", "Atlantic", ["AZOT", "AZOST"], "AZOT", "AZOST"),
        ["Indian/Maldives"] = new("Maldives", "Male", "MV", "Indian", ["MVT"], "MVT", "MVT"),
        ["Indian/Mauritius"] = new("Mauritius", "Port Louis", "MU", "Indian", ["MUT"], "MUT", "MUT"),
        ["Antarctica/McMurdo"] = new("Antarctica", "McMurdo", "AQ", "Antarctica", ["NZST", "NZDT"], "NZST", "NZDT")
    };

    private static readonly Dictionary<string, (string Country, string Code)> PrefixCountryFallback = new(StringComparer.OrdinalIgnoreCase)
    {
        ["US/"] = ("United States", "US"),
        ["Canada/"] = ("Canada", "CA"),
        ["Australia/"] = ("Australia", "AU"),
        ["Brazil/"] = ("Brazil", "BR"),
        ["Mexico/"] = ("Mexico", "MX"),
        ["Antarctica/"] = ("Antarctica", "AQ")
    };

    private static readonly Dictionary<string, string> CityToCountry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Abidjan"] = "Ivory Coast|CI", ["Accra"] = "Ghana|GH", ["Addis_Ababa"] = "Ethiopia|ET",
        ["Algiers"] = "Algeria|DZ", ["Amman"] = "Jordan|JO", ["Andorra"] = "Andorra|AD",
        ["Baghdad"] = "Iraq|IQ", ["Baku"] = "Azerbaijan|AZ", ["Beirut"] = "Lebanon|LB",
        ["Belgrade"] = "Serbia|RS", ["Brussels"] = "Belgium|BE", ["Bucharest"] = "Romania|RO",
        ["Budapest"] = "Hungary|HU", ["Caracas"] = "Venezuela|VE", ["Chisinau"] = "Moldova|MD",
        ["Copenhagen"] = "Denmark|DK", ["Damascus"] = "Syria|SY", ["Doha"] = "Qatar|QA",
        ["Havana"] = "Cuba|CU", ["Helsinki"] = "Finland|FI", ["Ho_Chi_Minh"] = "Vietnam|VN",
        ["Kabul"] = "Afghanistan|AF", ["Kampala"] = "Uganda|UG", ["Kiev"] = "Ukraine|UA",
        ["Kyiv"] = "Ukraine|UA", ["Kuala_Lumpur"] = "Malaysia|MY", ["Kuwait"] = "Kuwait|KW",
        ["Luxembourg"] = "Luxembourg|LU", ["Macau"] = "Macau|MO", ["Minsk"] = "Belarus|BY",
        ["Monaco"] = "Monaco|MC", ["Montevideo"] = "Uruguay|UY", ["Muscat"] = "Oman|OM",
        ["Oslo"] = "Norway|NO", ["Panama"] = "Panama|PA", ["Prague"] = "Czechia|CZ",
        ["Qatar"] = "Qatar|QA", ["Riga"] = "Latvia|LV", ["Sofia"] = "Bulgaria|BG",
        ["Tallinn"] = "Estonia|EE", ["Tashkent"] = "Uzbekistan|UZ", ["Tbilisi"] = "Georgia|GE",
        ["Tehran"] = "Iran|IR", ["Tunis"] = "Tunisia|TN", ["Ulaanbaatar"] = "Mongolia|MN",
        ["Vienna"] = "Austria|AT", ["Vilnius"] = "Lithuania|LT", ["Yerevan"] = "Armenia|AM",
        ["Zagreb"] = "Croatia|HR"
    };

    public static FriendlyLocation Resolve(string ianaId)
    {
        if (ExplicitMappings.TryGetValue(ianaId, out var mapped))
            return mapped;

        var parts = ianaId.Split('/');
        var region = parts.Length > 1 ? parts[0] : "Other";
        var rawCity = parts[^1];
        var city = rawCity.Replace('_', ' ');

        foreach (var kvp in PrefixCountryFallback)
        {
            if (ianaId.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return new FriendlyLocation(kvp.Value.Country, city, kvp.Value.Code, NormalizeRegion(region), []);
            }
        }

        if (CityToCountry.TryGetValue(rawCity, out var countryPair))
        {
            var split = countryPair.Split('|');
            return new FriendlyLocation(split[0], city, split[1], NormalizeRegion(region), []);
        }

        // Never treat the IANA ID itself as a country name; fall back to a clean geographic label
        var fallbackCountry = NormalizeRegion(region) switch
        {
            "America" => "Americas",
            "Indian" => "Indian Ocean",
            "Pacific" => "Pacific Islands",
            "Atlantic" => "Atlantic Islands",
            var r => r
        };

        return new FriendlyLocation(fallbackCountry, city, string.Empty, NormalizeRegion(region), []);
    }

    public static string NormalizeRegion(string region) => region switch
    {
        "US" or "Canada" or "Mexico" or "Brazil" or "Chile" or "Cuba" or "Jamaica" => "America",
        "GB" or "Eire" or "Poland" or "Portugal" or "Iceland" or "Turkey" => "Europe",
        "Japan" or "Hongkong" or "Singapore" or "Iran" or "Israel" or "ROC" or "PRC" or "ROK" => "Asia",
        "Egypt" or "Libya" => "Africa",
        "NZ" => "Pacific",
        _ => region
    };

    public static string GetRegionDisplayName(string region) => region switch
    {
        "Indian" => "Indian Ocean",
        _ => region
    };

    public static string CountryCodeToFlag(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Length != 2)
            return "🌐";

        var upper = countryCode.ToUpperInvariant();
        if (upper[0] < 'A' || upper[0] > 'Z' || upper[1] < 'A' || upper[1] > 'Z')
            return "🌐";

        int first = 0x1F1E6 + (upper[0] - 'A');
        int second = 0x1F1E6 + (upper[1] - 'A');
        return char.ConvertFromUtf32(first) + char.ConvertFromUtf32(second);
    }
}
