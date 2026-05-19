using MundialProde.Data;
using MundialProde.Models;
using Microsoft.EntityFrameworkCore;

namespace MundialProde.Services
{
    public interface ISeedService { Task SeedAsync(); }

    public class SeedService : ISeedService
    {
        private readonly AppDbContext _db;
        public SeedService(AppDbContext db) { _db = db; }

        public async Task SeedAsync()
        {
            if (!await _db.Teams.AnyAsync())
            {
                var teams = BuildTeams();
                _db.Teams.AddRange(teams);
                await _db.SaveChangesAsync();
                _db.Matches.AddRange(BuildMatches(teams));
                await _db.SaveChangesAsync();
                return;
            }
            // Auto-update logoUrls for teams that were seeded before flags were added
            if (await _db.Teams.AnyAsync(t => t.LogoUrl == null && t.Code != "ENG"))
            {
                var logoMap = BuildTeams()
                    .Where(t => t.LogoUrl != null)
                    .ToDictionary(t => t.Code, t => t.LogoUrl!);
                var stale = await _db.Teams.Where(t => t.LogoUrl == null).ToListAsync();
                foreach (var t in stale)
                    if (logoMap.TryGetValue(t.Code, out var url))
                        t.LogoUrl = url;
                await _db.SaveChangesAsync();
            }
        }

        private static string Flag(string iso2) => $"https://flagcdn.com/w80/{iso2}.png";

        public static List<Team> BuildTeams() => new()
        {
            // Grupo A
            new() { Name = "México",         Code = "MEX", FlagEmoji = "🇲🇽", Group = "A", LogoUrl = Flag("mx") },
            new() { Name = "Sudáfrica",       Code = "RSA", FlagEmoji = "🇿🇦", Group = "A", LogoUrl = Flag("za") },
            new() { Name = "Corea del Sur",   Code = "KOR", FlagEmoji = "🇰🇷", Group = "A", LogoUrl = Flag("kr") },
            new() { Name = "Rep. Checa",      Code = "CZE", FlagEmoji = "🇨🇿", Group = "A", LogoUrl = Flag("cz") },
            // Grupo B
            new() { Name = "Canadá",          Code = "CAN", FlagEmoji = "🇨🇦", Group = "B", LogoUrl = Flag("ca") },
            new() { Name = "Bosnia",          Code = "BIH", FlagEmoji = "🇧🇦", Group = "B", LogoUrl = Flag("ba") },
            new() { Name = "Qatar",           Code = "QAT", FlagEmoji = "🇶🇦", Group = "B", LogoUrl = Flag("qa") },
            new() { Name = "Suiza",           Code = "SUI", FlagEmoji = "🇨🇭", Group = "B", LogoUrl = Flag("ch") },
            // Grupo C
            new() { Name = "Brasil",          Code = "BRA", FlagEmoji = "🇧🇷", Group = "C", LogoUrl = Flag("br") },
            new() { Name = "Marruecos",       Code = "MAR", FlagEmoji = "🇲🇦", Group = "C", LogoUrl = Flag("ma") },
            new() { Name = "Haití",           Code = "HAI", FlagEmoji = "🇭🇹", Group = "C", LogoUrl = Flag("ht") },
            new() { Name = "Escocia",         Code = "SCO", FlagEmoji = "🏴󠁧󠁢󠁳󠁣󠁴󠁿", Group = "C", LogoUrl = Flag("gb-sct") },
            // Grupo D
            new() { Name = "Estados Unidos",  Code = "USA", FlagEmoji = "🇺🇸", Group = "D", LogoUrl = Flag("us") },
            new() { Name = "Paraguay",        Code = "PAR", FlagEmoji = "🇵🇾", Group = "D", LogoUrl = Flag("py") },
            new() { Name = "Australia",       Code = "AUS", FlagEmoji = "🇦🇺", Group = "D", LogoUrl = Flag("au") },
            new() { Name = "Turquía",         Code = "TUR", FlagEmoji = "🇹🇷", Group = "D", LogoUrl = Flag("tr") },
            // Grupo E
            new() { Name = "Alemania",        Code = "GER", FlagEmoji = "🇩🇪", Group = "E", LogoUrl = Flag("de") },
            new() { Name = "Curazao",         Code = "CUW", FlagEmoji = "🇨🇼", Group = "E", LogoUrl = Flag("cw") },
            new() { Name = "Costa de Marfil", Code = "CIV", FlagEmoji = "🇨🇮", Group = "E", LogoUrl = Flag("ci") },
            new() { Name = "Ecuador",         Code = "ECU", FlagEmoji = "🇪🇨", Group = "E", LogoUrl = Flag("ec") },
            // Grupo F
            new() { Name = "Países Bajos",    Code = "NED", FlagEmoji = "🇳🇱", Group = "F", LogoUrl = Flag("nl") },
            new() { Name = "Japón",           Code = "JPN", FlagEmoji = "🇯🇵", Group = "F", LogoUrl = Flag("jp") },
            new() { Name = "Suecia",          Code = "SWE", FlagEmoji = "🇸🇪", Group = "F", LogoUrl = Flag("se") },
            new() { Name = "Túnez",           Code = "TUN", FlagEmoji = "🇹🇳", Group = "F", LogoUrl = Flag("tn") },
            // Grupo G
            new() { Name = "Bélgica",         Code = "BEL", FlagEmoji = "🇧🇪", Group = "G", LogoUrl = Flag("be") },
            new() { Name = "Egipto",          Code = "EGY", FlagEmoji = "🇪🇬", Group = "G", LogoUrl = Flag("eg") },
            new() { Name = "Irán",            Code = "IRN", FlagEmoji = "🇮🇷", Group = "G", LogoUrl = Flag("ir") },
            new() { Name = "Nueva Zelanda",   Code = "NZL", FlagEmoji = "🇳🇿", Group = "G", LogoUrl = Flag("nz") },
            // Grupo H
            new() { Name = "España",          Code = "ESP", FlagEmoji = "🇪🇸", Group = "H", LogoUrl = Flag("es") },
            new() { Name = "Cabo Verde",      Code = "CPV", FlagEmoji = "🇨🇻", Group = "H", LogoUrl = Flag("cv") },
            new() { Name = "Arabia Saudita",  Code = "KSA", FlagEmoji = "🇸🇦", Group = "H", LogoUrl = Flag("sa") },
            new() { Name = "Uruguay",         Code = "URU", FlagEmoji = "🇺🇾", Group = "H", LogoUrl = Flag("uy") },
            // Grupo I
            new() { Name = "Francia",         Code = "FRA", FlagEmoji = "🇫🇷", Group = "I", LogoUrl = Flag("fr") },
            new() { Name = "Senegal",         Code = "SEN", FlagEmoji = "🇸🇳", Group = "I", LogoUrl = Flag("sn") },
            new() { Name = "Irak",            Code = "IRQ", FlagEmoji = "🇮🇶", Group = "I", LogoUrl = Flag("iq") },
            new() { Name = "Noruega",         Code = "NOR", FlagEmoji = "🇳🇴", Group = "I", LogoUrl = Flag("no") },
            // Grupo J
            new() { Name = "Argentina",       Code = "ARG", FlagEmoji = "🇦🇷", Group = "J", LogoUrl = Flag("ar") },
            new() { Name = "Argelia",         Code = "ALG", FlagEmoji = "🇩🇿", Group = "J", LogoUrl = Flag("dz") },
            new() { Name = "Austria",         Code = "AUT", FlagEmoji = "🇦🇹", Group = "J", LogoUrl = Flag("at") },
            new() { Name = "Jordania",        Code = "JOR", FlagEmoji = "🇯🇴", Group = "J", LogoUrl = Flag("jo") },
            // Grupo K
            new() { Name = "Portugal",        Code = "POR", FlagEmoji = "🇵🇹", Group = "K", LogoUrl = Flag("pt") },
            new() { Name = "RD Congo",        Code = "COD", FlagEmoji = "🇨🇩", Group = "K", LogoUrl = Flag("cd") },
            new() { Name = "Uzbekistán",      Code = "UZB", FlagEmoji = "🇺🇿", Group = "K", LogoUrl = Flag("uz") },
            new() { Name = "Colombia",        Code = "COL", FlagEmoji = "🇨🇴", Group = "K", LogoUrl = Flag("co") },
            // Grupo L
            new() { Name = "Inglaterra",      Code = "ENG", FlagEmoji = "🏴󠁧󠁢󠁥󠁮󠁧󠁿", Group = "L" }, // ENG: keeps black flag emoji, no LogoUrl
            new() { Name = "Croacia",         Code = "CRO", FlagEmoji = "🇭🇷", Group = "L", LogoUrl = Flag("hr") },
            new() { Name = "Ghana",           Code = "GHA", FlagEmoji = "🇬🇭", Group = "L", LogoUrl = Flag("gh") },
            new() { Name = "Panamá",          Code = "PAN", FlagEmoji = "🇵🇦", Group = "L", LogoUrl = Flag("pa") },
        };

        public static List<Match> BuildMatches(List<Team> teams)
        {
            var t = teams.ToDictionary(x => x.Code, x => x);
            var list = new List<Match>();
            int num = 1;

            // All times UTC (Argentina ART = UTC-3, so ART + 3h = UTC)
            DateTime U(int mo, int da, int hr, int mi = 0) =>
                new DateTime(2026, mo, da, hr, mi, 0, DateTimeKind.Utc);

            Match M(string? hc, string? ac, string stage, string grp, DateTime dt,
                    string? venue = null, string? city = null) => new Match
            {
                HomeTeamId  = hc != null ? t[hc].Id : null,
                AwayTeamId  = ac != null ? t[ac].Id : null,
                Stage       = stage,
                Group       = grp,
                MatchNumber = num++,
                ScheduledAt = dt,
                Status      = "SCHEDULED",
                Venue       = venue,
                City        = city,
            };

            // ── GRUPO A ─────────────────────────────────────────────────────
            // Jornada 1
            list.Add(M("MEX","RSA","GROUP","A", U(6,11,19),   "Estadio Azteca",          "Ciudad de México"));
            list.Add(M("KOR","CZE","GROUP","A", U(6,12, 2),   "Estadio Akron",           "Guadalajara"));
            // Jornada 2
            list.Add(M("CZE","RSA","GROUP","A", U(6,18,16),   "Mercedes-Benz Stadium",   "Atlanta"));
            list.Add(M("MEX","KOR","GROUP","A", U(6,19, 1),   "Estadio Akron",           "Guadalajara"));
            // Jornada 3
            list.Add(M("CZE","MEX","GROUP","A", U(6,25, 1),   "Estadio Azteca",          "Ciudad de México"));
            list.Add(M("RSA","KOR","GROUP","A", U(6,25, 1),   "Estadio BBVA",            "Monterrey"));

            // ── GRUPO B ─────────────────────────────────────────────────────
            list.Add(M("CAN","BIH","GROUP","B", U(6,12,19),   "BMO Field",               "Toronto"));
            list.Add(M("QAT","SUI","GROUP","B", U(6,13,19),   "Levi's Stadium",          "San Francisco"));
            list.Add(M("SUI","BIH","GROUP","B", U(6,18,19),   "SoFi Stadium",            "Los Ángeles"));
            list.Add(M("CAN","QAT","GROUP","B", U(6,18,22),   "BC Place",                "Vancouver"));
            list.Add(M("SUI","CAN","GROUP","B", U(6,24,19),   "BC Place",                "Vancouver"));
            list.Add(M("BIH","QAT","GROUP","B", U(6,24,19),   "Lumen Field",             "Seattle"));

            // ── GRUPO C ─────────────────────────────────────────────────────
            list.Add(M("BRA","MAR","GROUP","C", U(6,13,22),   "MetLife Stadium",         "Nueva York"));
            list.Add(M("HAI","SCO","GROUP","C", U(6,14, 1),   "Gillette Stadium",        "Boston"));
            list.Add(M("SCO","MAR","GROUP","C", U(6,19,19),   "Gillette Stadium",        "Boston"));
            list.Add(M("BRA","HAI","GROUP","C", new DateTime(2026,6,20,0,30,0,DateTimeKind.Utc), "Lincoln Financial Field","Filadelfia"));
            list.Add(M("MAR","HAI","GROUP","C", U(6,26,19),   "Mercedes-Benz Stadium",   "Atlanta"));
            list.Add(M("SCO","BRA","GROUP","C", U(6,26,19),   "Gillette Stadium",        "Boston"));

            // ── GRUPO D ─────────────────────────────────────────────────────
            list.Add(M("USA","PAR","GROUP","D", U(6,13, 1),   "SoFi Stadium",            "Los Ángeles"));
            list.Add(M("AUS","TUR","GROUP","D", U(6,14, 4),   "BC Place",                "Vancouver"));
            list.Add(M("AUS","USA","GROUP","D", U(6,19,22),   "Lumen Field",             "Seattle"));
            list.Add(M("TUR","PAR","GROUP","D", U(6,20, 3),   "Levi's Stadium",          "San Francisco"));
            list.Add(M("PAR","AUS","GROUP","D", U(6,27, 0),   "BC Place",                "Vancouver"));
            list.Add(M("TUR","USA","GROUP","D", U(6,27, 0),   "Lumen Field",             "Seattle"));

            // ── GRUPO E ─────────────────────────────────────────────────────
            list.Add(M("GER","CUW","GROUP","E", U(6,14,17),   "NRG Stadium",             "Houston"));
            list.Add(M("CIV","ECU","GROUP","E", U(6,14,23),   "Lincoln Financial Field", "Filadelfia"));
            list.Add(M("GER","CIV","GROUP","E", U(6,20,20),   "BMO Field",               "Toronto"));
            list.Add(M("ECU","CUW","GROUP","E", U(6,21, 0),   "Arrowhead Stadium",       "Kansas City"));
            list.Add(M("ECU","GER","GROUP","E", U(6,25,20),   "MetLife Stadium",         "Nueva York"));
            list.Add(M("CUW","CIV","GROUP","E", U(6,25,20),   "Lincoln Financial Field", "Filadelfia"));

            // ── GRUPO F ─────────────────────────────────────────────────────
            list.Add(M("NED","JPN","GROUP","F", U(6,14,20),   "AT&T Stadium",            "Dallas"));
            list.Add(M("SWE","TUN","GROUP","F", U(6,15, 2),   "Estadio BBVA",            "Monterrey"));
            list.Add(M("NED","SWE","GROUP","F", U(6,20,17),   "Estadio BBVA",            "Monterrey"));
            list.Add(M("TUN","JPN","GROUP","F", U(6,21, 4),   "Estadio BBVA",            "Monterrey"));
            list.Add(M("JPN","SWE","GROUP","F", U(6,26, 2),   "Hard Rock Stadium",       "Miami"));
            list.Add(M("TUN","NED","GROUP","F", U(6,26, 2),   "AT&T Stadium",            "Dallas"));

            // ── GRUPO G ─────────────────────────────────────────────────────
            list.Add(M("BEL","EGY","GROUP","G", U(6,15,19),   "Lumen Field",             "Seattle"));
            list.Add(M("IRN","NZL","GROUP","G", U(6,16, 1),   "SoFi Stadium",            "Los Ángeles"));
            list.Add(M("BEL","IRN","GROUP","G", U(6,21,19),   "SoFi Stadium",            "Los Ángeles"));
            list.Add(M("NZL","EGY","GROUP","G", U(6,22, 1),   "BC Place",                "Vancouver"));
            list.Add(M("NZL","BEL","GROUP","G", U(6,27,18),   "Levi's Stadium",          "San Francisco"));
            list.Add(M("EGY","IRN","GROUP","G", U(6,27,18),   "NRG Stadium",             "Houston"));

            // ── GRUPO H ─────────────────────────────────────────────────────
            list.Add(M("ESP","CPV","GROUP","H", U(6,15,16),   "Mercedes-Benz Stadium",   "Atlanta"));
            list.Add(M("KSA","URU","GROUP","H", U(6,15,22),   "Hard Rock Stadium",       "Miami"));
            list.Add(M("ESP","KSA","GROUP","H", U(6,21,16),   "Mercedes-Benz Stadium",   "Atlanta"));
            list.Add(M("URU","CPV","GROUP","H", U(6,21,22),   "Hard Rock Stadium",       "Miami"));
            list.Add(M("URU","ESP","GROUP","H", U(6,28,19),   "Hard Rock Stadium",       "Miami"));
            list.Add(M("CPV","KSA","GROUP","H", U(6,28,19),   "AT&T Stadium",            "Dallas"));

            // ── GRUPO I ─────────────────────────────────────────────────────
            list.Add(M("FRA","SEN","GROUP","I", U(6,16,19),   "MetLife Stadium",         "Nueva York"));
            list.Add(M("IRQ","NOR","GROUP","I", U(6,16,22),   "Gillette Stadium",        "Boston"));
            list.Add(M("FRA","IRQ","GROUP","I", U(6,22,22),   "MetLife Stadium",         "Nueva York"));
            list.Add(M("SEN","NOR","GROUP","I", U(6,22,22),   "Gillette Stadium",        "Boston"));
            // J3 (por confirmar, estimadas J-27/28 similar a otros grupos)
            list.Add(M("FRA","NOR","GROUP","I", U(6,29, 1),   "AT&T Stadium",            "Dallas"));
            list.Add(M("SEN","IRQ","GROUP","I", U(6,29, 1),   "Mercedes-Benz Stadium",   "Atlanta"));

            // ── GRUPO J ─────────────────────────────────────────────────────
            list.Add(M("ARG","ALG","GROUP","J", U(6,17, 1),   "Arrowhead Stadium",       "Kansas City"));
            list.Add(M("AUT","JOR","GROUP","J", U(6,17, 4),   "Levi's Stadium",          "San Francisco"));
            list.Add(M("ARG","AUT","GROUP","J", U(6,22,17),   "AT&T Stadium",            "Dallas"));
            list.Add(M("ALG","JOR","GROUP","J", U(6,22,17),   "Arrowhead Stadium",       "Kansas City"));
            list.Add(M("JOR","ARG","GROUP","J", U(6,28, 2),   "AT&T Stadium",            "Dallas"));
            list.Add(M("ALG","AUT","GROUP","J", U(6,28, 2),   "Arrowhead Stadium",       "Kansas City"));

            // ── GRUPO K ─────────────────────────────────────────────────────
            list.Add(M("POR","COD","GROUP","K", U(6,17,17),   "NRG Stadium",             "Houston"));
            list.Add(M("UZB","COL","GROUP","K", U(6,18, 2),   "Estadio Azteca",          "Ciudad de México"));
            list.Add(M("POR","UZB","GROUP","K", U(6,23,17),   "NRG Stadium",             "Houston"));
            list.Add(M("COD","COL","GROUP","K", U(6,23,17),   "Estadio Akron",           "Guadalajara"));
            list.Add(M("COL","POR","GROUP","K", U(6,29, 0),   "Mercedes-Benz Stadium",   "Atlanta"));
            list.Add(M("COD","UZB","GROUP","K", U(6,29, 0),   "SoFi Stadium",            "Los Ángeles"));

            // ── GRUPO L ─────────────────────────────────────────────────────
            list.Add(M("ENG","CRO","GROUP","L", U(6,17,20),   "AT&T Stadium",            "Dallas"));
            list.Add(M("GHA","PAN","GROUP","L", U(6,17,23),   "BMO Field",               "Toronto"));
            list.Add(M("ENG","GHA","GROUP","L", U(6,24, 2),   "SoFi Stadium",            "Los Ángeles"));
            list.Add(M("CRO","PAN","GROUP","L", U(6,24, 2),   "Estadio Azteca",          "Ciudad de México"));
            list.Add(M("PAN","ENG","GROUP","L", U(6,27,21),   "MetLife Stadium",         "Nueva York"));
            list.Add(M("CRO","GHA","GROUP","L", U(6,27,21),   "Lincoln Financial Field", "Filadelfia"));

            // ── DIECISEISAVOS (R16) — 16 partidos — Jun 30 – Jul 3 ──────────
            // 4 partidos por día (grupos terminan Jun 29 01:00 UTC)
            var r16 = new[]
            {
                U(6,30,18), U(6,30,22),
                U(7, 1,18), U(7, 1,22),
                U(7, 2,18), U(7, 2,22),
                U(7, 3,18), U(7, 3,22),
            };
            // 8 slots × 2 matches = 16 total
            foreach (var dt in r16) { list.Add(M(null, null, "R16", "", dt)); list.Add(M(null, null, "R16", "", dt)); }

            // ── OCTAVOS (QF) — 8 partidos — Jul 4–7 ─────────────────────────
            // 2 partidos por día
            var qf = new[]
            {
                U(7, 4,18), U(7, 4,22),
                U(7, 5,18), U(7, 5,22),
                U(7, 6,18), U(7, 6,22),
                U(7, 7,18), U(7, 7,22),
            };
            foreach (var dt in qf)
                list.Add(M(null, null, "QF", "", dt));

            // ── CUARTOS — 4 partidos — Jul 10–11 ────────────────────────────
            // Vie 10 y Sáb 11, 2 partidos por día
            // 17:00 ART = 20:00 UTC; 20:00 ART = 23:00 UTC
            var cuartos = new[]
            {
                U(7,10,20), U(7,10,23),
                U(7,11,20), U(7,11,23),
            };
            foreach (var dt in cuartos)
                list.Add(M(null, null, "CUARTOS", "", dt));

            // ── SEMIFINALES — 2 partidos ─────────────────────────────────────
            // Mar 14 jul 22:00 ART = Jul 15 01:00 UTC — Dallas
            // Mié 15 jul 22:00 ART = Jul 16 01:00 UTC — Atlanta
            list.Add(M(null, null, "SF", "", U(7,15, 1), "AT&T Stadium",          "Dallas"));
            list.Add(M(null, null, "SF", "", U(7,16, 1), "Mercedes-Benz Stadium", "Atlanta"));

            // ── TERCER PUESTO — Sáb 18 jul 17:00 ART = 20:00 UTC ────────────
            list.Add(M(null, null, "3RD", "", U(7,18,20), "Hard Rock Stadium", "Miami"));

            // ── GRAN FINAL — Dom 19 jul 16:00 ART = 19:00 UTC ───────────────
            list.Add(M(null, null, "FINAL", "", U(7,19,19), "MetLife Stadium", "Nueva York"));

            return list;
        }
    }
}
