using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CustomRPC
{
    /// <summary>
    /// Native Windows functions.
    /// </summary>
    /// <remarks>
    /// Something adapted from <see href="https://www.codeproject.com/Articles/32908/C-Single-Instance-App-With-the-Ability-To-Restore"/>, something from ShareX.
    /// </remarks>
    public static class WinApi
    {
        [DllImport("user32")]
        public static extern int RegisterWindowMessage(string message);

        [DllImport("user32")]
        public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public static bool UseImmersiveDarkMode(IntPtr handle)
        {
            if (IsWindows10OrGreater(17763))
            {
                var attribute = DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
                if (IsWindows10OrGreater(18985))
                {
                    attribute = DWMWA_USE_IMMERSIVE_DARK_MODE;
                }

                int useImmersiveDarkMode = Properties.Settings.Default.darkMode ? 1 : 0;
                return DwmSetWindowAttribute(handle, attribute, ref useImmersiveDarkMode, sizeof(int)) == 0;
            }

            return false;
        }

        private static bool IsWindows10OrGreater(int build = -1)
        {
            return Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= build;
        }
    }

    /// <summary>
    /// A struct describing a person.
    /// </summary>
    struct Person
    {
        /// <summary>
        /// Nickname of the person.
        /// </summary>
        public string Name;
        /// <summary>
        /// URL of the person, optional.
        /// </summary>
        public string Url;
    }

    /// <summary>
    /// A struct describing a language.
    /// </summary>
    struct Language
    {
        /// <summary>
        /// Native name of the language.
        /// </summary>
        public string Name;
        /// <summary>
        /// English name of the language.
        /// </summary>
        public string EnglishName;
        /// <summary>
        /// ISO code of the language.
        /// </summary>
        public string Code;
        /// <summary>
        /// A country the language is used in, optional.
        /// </summary>
        public string Dialect;
        /// <summary>
        /// An array of translators.
        /// </summary>
        public Person[] Translators;
    }

    /// <summary>
    /// A struct describing a supporter.
    /// </summary>
    struct Supporter
    {
        /// <summary>
        /// Nickname of the supporter.
        /// </summary>
        public string Name;
        /// <summary>
        /// URL of the supporter, optional.
        /// </summary>
        public string Url;
        /// <summary>
        /// The amount of money the person donated in dollars.
        /// </summary>
        public string USDAmount;
        /// <summary>
        /// The amount of money the person donated in currency other than dollars, optional.
        /// </summary>
        public string AltAmount;

        /// <summary>
        /// Creates a supporter from an existing person.
        /// </summary>
        /// <param name="person">An existing Person object.</param>
        /// <param name="USDAmount">Same as <see cref="Supporter.USDAmount"/>.</param>
        /// <param name="AltAmount">Same as <see cref="Supporter.AltAmount"/>.</param>
        public Supporter(Person person, string USDAmount = "", string AltAmount = "")
        {
            Name = person.Name;
            Url = person.Url;
            this.USDAmount = USDAmount;
            this.AltAmount = AltAmount;
        }
    }

    /// <summary>
    /// A struct describing a non-monetary supporter.
    /// </summary>
    struct NonMonetarySupporter
    {
        /// <summary>
        /// Nickname of the supporter.
        /// </summary>
        public string Name;
        /// <summary>
        /// URL of the supporter, optional.
        /// </summary>
        public string Url;
        /// <summary>
        /// What the supporter donated.
        /// </summary>
        public string DonationType;
        /// <summary>
        /// Link to the donation piece, optional.
        /// </summary>
        public string DonationUrl;

        /// <summary>
        /// Creates a non-monetary supporter from an existing person.
        /// </summary>
        /// <param name="person">An existing Person object.</param>
        /// <param name="DonationType">Same as <see cref="NonMonetarySupporter.DonationType"/>.</param>
        /// <param name="DonationUrl">Same as <see cref="NonMonetarySupporter.DonationUrl"/>.</param>
        public NonMonetarySupporter(Person person, string DonationType = "", string DonationUrl = "")
        {
            Name = person.Name;
            Url = person.Url;
            this.DonationType = DonationType;
            this.DonationUrl = DonationUrl;
        }
    }

    /// <summary>
    /// Utility functions.
    /// </summary>
    public static class Utils
    {
        /// <summary>
        /// List of languages and their translators used to populate Settings -> Languages and Help -> Translators menu items.<br/>
        /// It is done this way because visual designer doesn't work properly with a lot of items.
        /// </summary>
        static List<Language> Languages { get; set; }

        /// <summary>
        /// Progress for each language.
        /// Not part of the <see cref="Language"/> struct because the progress is generated for me by a separate piece of code. 
        /// </summary>
        static Dictionary<string, string> LanguageProgress { get; set; }

        /// <summary>
        /// List of supporters used to populate Help -> supporters menu item.
        /// </summary>
        static List<Supporter> Supporters { get; set; }

        /// <summary>
        /// List of supporters who have donated something that doesn't have set monetary value (furry art, mostly) used to populate Help -> supporters menu item.
        /// </summary>
        static List<NonMonetarySupporter> NonMonetarySupporters { get; set; }

        // List of people who appear in the lists more than one time
        static Person Codiaz = new Person { Name = "Codiaz", Url = "https://codiaz.com/" };
        static Person crohmthz = new Person { Name = "cr.ohmthz" };
        static Person DarlingChan = new Person { Name = "Darling-Chan", Url = "https://meap.gg/" };
        static Person dragonGRaf = new Person { Name = "dragon GRaf", Url = "https://github.com/dragongrafdiscord/mycustomrichpresence" };
        static Person falcon = new Person { Name = "falcon" };
        static Person Julian = new Person { Name = "Julian", Url = "https://julian-idl.codes/" };
        static Person Korsinemi = new Person { Name = "Korsinemi" }; // Zaikonurami
        static Person l0ngg = new Person { Name = "l0ngg" };
        static Person lukapiplica = new Person { Name = "lukapiplica" };
        static Person MarcelGustin = new Person { Name = "Marcel Gustin", Url = "https://marcelgustin.de" };
        static Person Matthww = new Person { Name = "Matthww" };
        static Person Meelis = new Person { Name = "Meelis" };
        static Person MridunGupta = new Person { Name = "Mridun Gupta", Url = "https://contact.mridungupta.eu.org" };
        static Person Murat_Efendi = new Person { Name = "Murat_Efendi" };
        static Person Mykm = new Person { Name = "Mykm", Url = "https://github.com/yumiruuwu" };
        static Person NECOdes = new Person { Name = "NECOdes" };
        static Person NicolaOcchipinti = new Person { Name = "Nicola Occhipinti" };
        static Person NoahPombas = new Person { Name = "Noah Pombas", Url = "https://noahpombas.ch" };
        static Person OHMKUB = new Person { Name = "OHMKUB" };
        static Person TofixRs = new Person { Name = "Tofix.rs" };
        static Person NoctusRaven = new Person { Name = "NoctusRaven", Url = "https://www.twitch.tv/noctusraven" };
        static Person Yoshi = new Person { Name = "Yoshi" };
        static Person westxlu = new Person { Name = "蘆筍 (aka westxlu)", Url = "https://linktr.ee/westxlu" };
        static Person whoscanel = new Person { Name = "whoscanel", Url = "https://canel.cloud" }; // ex iRetrozx

        static Utils()
        {
            Languages = new List<Language> {
                new Language {
                    Name = "مَصرى",
                    EnglishName = "Arabic",
                    Code = "ar",
                    Translators = new Person[] {
                        new Person { Name = "FiberAhmed", Url = "https://github.com/FiberAhmed" },
                        new Person { Name = "ShadowlGamer" },
                        new Person { Name = "karimawi", Url = "https://github.com/karimawi" },
                        new Person { Name = "Bo Raghad" },
                    }
                },
                new Language {
                    Name = "Azərbaycan",
                    EnglishName = "Azerbaijani",
                    Code = "az",
                    Translators = new Person[] {
                        Murat_Efendi, // +2
                        Korsinemi,
                    }
                },
                new Language {
                    Name = "Беларуская",
                    EnglishName = "Belarusian",
                    Code = "be",
                    Translators = new Person[] {
                        new Person { Name = "Alibical" }, // Chloe N., +5
                        new Person { Name = "haydaay" }, // +1
                        Korsinemi,
                        l0ngg,
                    }
                },
                new Language {
                    Name = "Български",
                    EnglishName = "Bulgarian",
                    Code = "bg",
                    Translators = new Person[] {
                        new Person { Name = "21" },
                        new Person { Name = "TheLocalSlavic" },
                        new Person { Name = "EmeraldCeat", Url = "https://discord.gg/reformedcityrp" },
                    }
                },
                new Language {
                    Name = "বাংলা",
                    EnglishName = "Bengali",
                    Code = "bn",
                    Translators = new Person[] {
                        new Person { Name = "mrimran", Url = "https://github.com/mr-Imran" }, // +1
                        Korsinemi,
                        new Person { Name = "BlackBox-cmd" },
                    }
                },
                new Language {
                    Name = "Bosanski",
                    EnglishName = "Bosnian",
                    Code = "bs",
                    Translators = new Person[] {
                        new Person { Name = "Trax" }, // Emin +1
                        Korsinemi,
                        lukapiplica,
                        new Person { Name = "Ammar" },
                    }
                },
                new Language {
                    Name = "Català",
                    EnglishName = "Catalan",
                    Code = "ca",
                    Translators = new Person[] {
                        DarlingChan,
                        new Person { Name = "Alte87" },
                    }
                },
                new Language {
                    Name = "Čeština",
                    EnglishName = "Czech",
                    Code = "cs",
                    Translators = new Person[] {
                        new Person { Name = "JayJake", Url = "https://jayjake.eu/" }, // +7
                        new Person { Name = "SunightMC" },
                        new Person { Name = "Wrexik", Url = "https://github.com/wrexik" },
                        new Person { Name = "Tobias" }, // ***@***.cz
                        new Person { Name = "Daniel Dan" },
                        new Person { Name = "After Klain" },
                        new Person { Name = "MakoPog" },
                        new Person { Name = "Jan" },
                        new Person { Name = "Sebastian" }, // 0 translations
                    }
                },
                new Language {
                    Name = "Cymraeg",
                    EnglishName = "Welsh",
                    Code = "cy",
                    Translators = new Person[] {
                        new Person { Name = "Pxmpkxn", Url = "https://discord.gg/36Z4u8Q5uN" },
                    }
                },
                new Language {
                    Name = "Dansk",
                    EnglishName = "Danish",
                    Code = "da",
                    Translators = new Person[] {
                        Codiaz,
                        new Person { Name = "Sebastian Hviid" },
                        new Person { Name = "Tobias" }, // ***@gmail.com
                        new Person { Name = "wimblim" },
                        new Person { Name = "David" }, // 0 translations
                        new Person { Name = "Johansenbastian6" }, // also 0
                    }
                },
                new Language {
                    Name = "Deutsch",
                    EnglishName = "German",
                    Code = "de",
                    Translators = new Person[] {
                        new Person { Name = "Ypsol", Url = "https://www.youtube.com/channel/UCxGqMDnXnEyVt4yugLeBpgA" },
                        MarcelGustin,
                        new Person { Name = "ahmad" },
                        new Person { Name = "binarynoise" },
                        new Person { Name = "Revax812" },
                        Yoshi,
                        new Person { Name = "Felix", Url = "https://github.com/fbrettnich" },
                        whoscanel,
                        new Person { Name = "Tom" },
                    }
                },
                new Language {
                    Name = "Schwiizerdütsch",
                    EnglishName = "Swiss German",
                    Code = "de-ch",
                    Translators = new Person[] {
                        new Person { Name = "Foolian", Url = "https://foolian.com/" },
                        dragonGRaf,
                        NoahPombas,
                    }
                },
                new Language {
                    Name = "Ελληνικά",
                    EnglishName = "Greek",
                    Code = "el",
                    Translators = new Person[] {
                        new Person { Name = "Alex Grivas" },
                        new Person { Name = "NetworkTips#0001", Url = "https://discord.gg/Qb8RPjH6sD" }, // mrbeast
                        new Person { Name = "Areti" },
                        new Person { Name = "gsina97" },
                    }
                },
                new Language {
                    Name = "English",
                    Code = "en"
                },
                new Language {
                    Name = "Español",
                    EnglishName = "Spanish",
                    Code = "es",
                    Translators = new Person[] {
                        Korsinemi, // +1
                        new Person { Name = "Vexot" }, // +4
                        new Person { Name = "samykat1" },
                        new Person { Name = "Santiago" },
                        new Person { Name = "Pablo" },
                        new Person { Name = "Luciousmc" },
                        new Person { Name = "SirAmong" },
                        NicolaOcchipinti,
                        // 0 translations:
                        DarlingChan,
                        new Person { Name = "UncleGeek" },
                        new Person { Name = "Alvaro203204" },
                        new Person { Name = "JugandoMiguel", Url = "https://fiverr.com/jugandomiguel" },
                        new Person { Name = "Epic" },
                    }
                },
                new Language {
                    Name = "Eesti",
                    EnglishName = "Estonian",
                    Code = "et",
                    Translators = new Person[] {
                        new Person { Name = "z1", Url = "https://github.com/Erkkii" },
                        Meelis,
                    }
                },
                new Language {
                    Name = "فارسی",
                    EnglishName = "Persian",
                    Code = "fa",
                    Translators = new Person[] {
                        new Person { Name = "Mohammad Mahdi", Url = "https://mo-mahdihh.ir/" },
                        new Person { Name = "AliGhanbarzadeh" },
                        new Person { Name = "Nima", Url = "https://github.com/nima-globals/" },
                        new Person { Name = "Sunnystew" },
                        new Person { Name = "Nythsha" },
                        NECOdes,
                    }
                },
                new Language {
                    Name = "Suomi",
                    EnglishName = "Finnish",
                    Code = "fi",
                    Translators = new Person[] {
                        new Person { Name = "Deluxeria" },
                        new Person { Name = "Zunikuu" },
                        new Person { Name = "jes", Url = "https://jesperiz.carrd.co/" }, // TurtleL
                        new Person { Name = "Super" },
                    }
                },
                new Language {
                    Name = "Filipino",
                    EnglishName = "Filipino",
                    Code = "fil",
                    Translators = new Person[] {
                        new Person { Name = "_missingo", Url = "https://www.youtube.com/channel/UCxNVq2Esevsdp2v1jGQNu5A" }, // 阿什利 基拉 (A.K)
                        new Person { Name = "CtrlAltDelicious", Url = "https://www.youtube.com/c/CtrlAltDelicious_" }, // +2
                        new Person { Name = "syp" },
                        new Person { Name = "jericko" }, // +1
                        new Person { Name = "Hachiki" },
                    }
                },
                new Language {
                    Name = "Français",
                    EnglishName = "French",
                    Code = "fr",
                    Translators = new Person[] {
                        new Person { Name = "Nenaff" }, // Account deleted, +7
                        new Person { Name = "Yo-3DS" },
                        new Person { Name = "RedNix" },
                        new Person { Name = "20syl", Url = "https://github.com/20syldev" },
                        new Person { Name = "Skygame404" },
                        new Person { Name = "CercleRouge1" },
                        new Person { Name = "VaporCorp" }, // Account deleted
                        new Person { Name = "jojoblackFr" },
                        NECOdes,
                        new Person { Name = "Prototyx5" }, // 0 translations
                        new Person { Name = "SkyDream" }, // 0 translations
                    }
                },
                new Language {
                    Name = "Galego",
                    EnglishName = "Galician",
                    Code = "gl",
                    Translators = new Person[] {
                        new Person { Name = "Unknown" },
                    }
                },
                new Language {
                    Name = "עברית",
                    EnglishName = "Hebrew",
                    Code = "he",
                    Translators = new Person[] {
                        new Person { Name = "Galaxy6430", Url = "https://www.youtube.com/channel/UC_cnrLEXfwsZoQxEsM95HXg" },
                        new Person { Name = "Kahpot Vanilla", Url = "https://linktr.ee/KahpotVanilla" },
                        new Person { Name = "Amit" }
                    }
                },
                new Language {
                    Name = "हिन्दी",
                    EnglishName = "Hindi",
                    Code = "hi",
                    Translators = new Person[] {
                        MridunGupta,
                        new Person { Name = "regex", Url = "https://github.com/REGEX777" },
                        Julian,
                        new Person { Name = "mochiron desu" },
                    }
                },
                new Language {
                    Name = "Hrvatski",
                    EnglishName = "Croatian",
                    Code = "hr",
                    Translators = new Person[] {
                        new Person { Name = "Monika" }, // +4
                        whoscanel, // +5
                        lukapiplica,
                    }
                },
                new Language {
                    Name = "Magyar",
                    EnglishName = "Hungarian",
                    Code = "hu",
                    Translators = new Person[] {
                        new Person { Name = "Balla Botond", Url = "https://github.com/BallaBotond" },
                        new Person { Name = "BunDzsi", Url = "https://github.com/bundzsiman" },
                        new Person { Name = "Levi" },
                        new Person { Name = "Noxie" },
                    }
                },
                new Language {
                    Name = "Հայերէն",
                    EnglishName = "Armenian",
                    Code = "hy",
                    Translators = new Person[] {
                        new Person { Name = "Vahe Mnats" }, // +1
                        Korsinemi,
                    }
                },
                new Language {
                    Name = "Bahasa Indonesia",
                    EnglishName = "Indonesian",
                    Code = "id",
                    Translators = new Person[] {
                        new Person { Name = "Hapnan" },
                        new Person { Name = "Bayu Sopwan", Url = "https://bayusopwan.github.io/" },
                        new Person { Name = "Apolycious" }, // +1
                        OHMKUB,
                        new Person { Name = "xChellz" }, // +1?
                        new Person { Name = "delaragon" }, // Rean
                    }
                },
                new Language {
                    Name = "Íslenska",
                    EnglishName = "Icelandic",
                    Code = "is",
                    Translators = new Person[] {
                        new Person { Name = "phoenix" },
                        Meelis,
                        new Person { Name = "Amr Ezzat" },
                    }
                },
                new Language {
                    Name = "Italiano",
                    EnglishName = "Italian",
                    Code = "it",
                    Translators = new Person[] {
                        new Person { Name = "DJD320" }, // + mine
                        new Person { Name = "NEKO", Url = "https://www.youtube.com/@ilcanaledineko" },
                        new Person { Name = "Frin" },
                        new Person { Name = "Bay" },
                        new Person { Name = "Patrick Canal" },
                        Matthww,
                        new Person { Name = "ItsMrCube", Url = "https://mrcube.dev/" },
                        // NoahPombas, 2 translations but none are new
                    }
                },
                new Language {
                    Name = "日本語",
                    EnglishName = "Japanese",
                    Code = "ja",
                    Translators = new Person[] {
                        new Person { Name = "KABIKIRA000" },
                        new Person { Name = "mititt" },
                    }
                },
                new Language {
                    Name = "ქართული ენა",
                    EnglishName = "Georgian",
                    Code = "ka",
                    Translators = new Person[] {
                        new Person { Name = "Turashviliguro", Url = "https://turashviliguro.github.io/daddyexe/" },
                        new Person { Name = "blessed" },
                    }
                },
                new Language {
                    Name = "Қазақша",
                    EnglishName = "Kazakh",
                    Code = "kk",
                    Translators = new Person[] {
                        new Person { Name = "aaron" },
                    }
                },
                new Language {
                    Name = "ಕನ್ನಡ",
                    EnglishName = "Kannada",
                    Code = "kn",
                    Translators = new Person[] {
                        new Person { Name = "Naagu", Url = "https://github.com/NaaguYT/" },
                    }
                },
                new Language {
                    Name = "한국어",
                    EnglishName = "Korean",
                    Code = "ko",
                    Translators = new Person[] {
                        new Person { Name = "Yeongaori", Url = "https://github.com/yeongaori" },
                    }
                },
                new Language {
                    Name = "کوردی سۆرانی",
                    EnglishName = "Central Kurdish",
                    Code = "ku",
                    Translators = new Person[] {
                        new Person { Name = "SamTheNoob", Url = "https://linktr.ee/stn69" },
                        new Person { Name = "JakeAnthrax420" },
                    }
                },
                new Language {
                    Name = "ລາວ",
                    EnglishName = "Lao",
                    Code = "lo",
                    Translators = new Person[] {
                        new Person { Name = "emjay.la" },
                    }
                },
                new Language {
                    Name = "Lietuvių",
                    EnglishName = "Lithuanian",
                    Code = "lt",
                    Translators = new Person[] {
                        NoctusRaven,
                        new Person { Name = "Flix3ris" },
                    }
                },
                new Language {
                    Name = "Latviešu",
                    EnglishName = "Latvian",
                    Code = "lv",
                    Translators = new Person[] {
                        new Person { Name = "NotJohnnyTamale" }, // +1
                        new Person { Name = "Jaroslavs" }, // +5
                        new Person { Name = "evyatar" },
                    }
                },
                new Language {
                    Name = "Македонски",
                    EnglishName = "Macedonian",
                    Code = "mk",
                    Translators = new Person[] {
                        falcon,
                    }
                },
                new Language {
                    Name = "മലയാളം",
                    EnglishName = "Malayalam",
                    Code = "ml",
                    Translators = new Person[] {
                        new Person { Name = "Strawberrywithchoco" },
                        new Person { Name = "veirvn" },
                    }
                },
                new Language {
                    Name = "Монгол",
                    EnglishName = "Mongolian",
                    Code = "mn",
                    Translators = new Person[] {
                        new Person { Name = "SenMN", Url = "https://senmn.tech/" },
                        new Person { Name = "AnarErdene" },
                    }
                },
                new Language {
                    Name = "Bahasa Melayu",
                    EnglishName = "Malay",
                    Code = "ms",
                    Translators = new Person[] {
                        new Person { Name = "NuruddinPlays" },
                    }
                },
                new Language {
                    Name = "မြန်မာဘာသာ",
                    EnglishName = "Burmese",
                    Code = "my",
                    Translators = new Person[] {
                        new Person { Name = "infer_", Url = "http://rentry.org/infer" }, // +5
                        Korsinemi,
                        new Person { Name = "bearinthewonderland" },
                    }
                },
                new Language {
                    Name = "Nederlands",
                    EnglishName = "Dutch",
                    Code = "nl",
                    Translators = new Person[] {
                        new Person { Name = "Jeremyzijlemans", Url = "https://sionteam.com/" }, // +6
                        new Person { Name = "ZethalMC", Url = "https://github.com/ZethalMC" },
                        new Person { Name = "Screitsma64" },
                        new Person { Name = "sys-256", Url = "https://sys-256.me/" }, // account removed
                        new Person { Name = "Not_H3", Url = "https://github.com/damger9" },
                        new Person { Name = "Vince C." },
                        new Person { Name = "DutchSlav" }, // 0 translations
                    }
                },
                new Language {
                    Name = "Norsk",
                    EnglishName = "Norwegian",
                    Code = "no",
                    Translators = new Person[] {
                        new Person { Name = "Sveinung" },
                        new Person { Name = "Seth" },
                        Codiaz
                    }
                },
                 new Language {
                    Name = "ਪੰਜਾਬੀ",
                    EnglishName = "Panjabi",
                    Code = "pa",
                    Translators = new Person[] {
                        MridunGupta,
                    }
                },
                new Language {
                    Name = "Polski",
                    EnglishName = "Polish",
                    Code = "pl",
                    Translators = new Person[] {
                        new Person { Name = "Lol1112345.lol12345" },
                        new Person { Name = "Liso" },
                        new Person { Name = "Muzes", Url = "https://radio.muzes.xyz/" },
                        new Person { Name = "Piter" },
                        new Person { Name = "Oscar" },
                        TofixRs,
                        new Person { Name = "KM127PL" },
                        MarcelGustin, // 0 translations
                    }
                },
                new Language {
                    Name = "Português",
                    EnglishName = "Portuguese",
                    Code = "pt",
                    Translators = new Person[] {
                        new Person { Name = "Verygafanhot" }, // +12
                        NicolaOcchipinti,
                        new Person { Name = "Alexandre Calvario" },
                        NoahPombas,
                    }
                },
                new Language {
                    Name = "Português",
                    EnglishName = "Portuguese",
                    Dialect = "BR",
                    Code = "pt-br",
                    Translators = new Person[] {
                        new Person { Name = "Vinicio Henrique (viniciotricolor)" }, // +15
                        new Person { Name = "Ninja Music", Url = "https://linktr.ee/GSNinjaMusic" },
                        new Person { Name = "Slimakoi" },
                        new Person { Name = "Felipe B. Pansani" },
                        NicolaOcchipinti,
                        new Person { Name = "DeusDrizzyy" },
                        new Person { Name = "Leo" },
                        new Person { Name = "João" },
                    }
                },
                new Language {
                    Name = "Limba română",
                    EnglishName = "Romanian",
                    Code = "ro",
                    Translators = new Person[] {
                        new Person { Name = "JPN", Url = "https://isaidpower.dev/" },
                        new Person { Name = "DiDYRO", Url = "https://www.youtube.com/channel/UCjij9nYlEyPl5aVYnJkvx2w" },
                        new Person { Name = "ShadowTiger_9" }, // +5
                        new Person { Name = "Electro" },
                        new Person { Name = "inter", Url = "https://github.com/Electro7777" }, // +1
                        new Person { Name = "David" },
                        new Person { Name = "Denisbolba" },
                        new Person { Name = "KTSGod", Url = "https://ktsgod.carrd.co/" }, // Developer316
                        new Person { Name = "Eddie", Url = "https://github.com/EdiRo" },
                        new Person { Name = "veirvn" }, // 0 translations
                        Matthww, // 0 translations
                        new Person { Name = "BlockBuzzters" }, // 0 translations
                    }
                },
                new Language {
                    Name = "Русский",
                    EnglishName = "Russian",
                    Code = "ru",
                    Translators = new Person[] {
                        new Person { Name = "maximmax42", Url = "https://www.maximmax42.ru" },
                    }
                },
                new Language {
                    Name = "Slovenčina",
                    EnglishName = "Slovak",
                    Code = "sk",
                    Translators = new Person[] {
                        new Person { Name = "richi", Url = "https://e-z.bio/shelovesrichi" }, // rci1337
                        new Person { Name = "Maroš" },
                        new Person { Name = "eRko" },
                    }
                },
                new Language {
                    Name = "Slovenščina",
                    EnglishName = "Slovenian",
                    Code = "sl",
                    Translators = new Person[] {
                        new Person { Name = "BMKoscak" },
                        new Person { Name = "like button", Url = "https://www.youtube.com/channel/UCVt43CrPLKNjaPs1r5Pcdnw" },
                    }
                },
                new Language {
                    Name = "Српски",
                    EnglishName = "Serbian",
                    Code = "sr",
                    Translators = new Person[] {
                        new Person { Name = "Vihaan" }, // +7
                        new Person { Name = "ToShibaToShamara" },
                        lukapiplica,
                        falcon,
                        new Person { Name = "Veljko" },
                    }
                },
                new Language {
                    Name = "Svenska",
                    EnglishName = "Swedish",
                    Code = "sv",
                    Translators = new Person[] {
                        new Person { Name = "leadattic_", Url = "https://leadattic.leadattic953788.repl.co/"}, // Axel
                        new Person { Name = "Rose Liljensten" },
                        new Person { Name = "James" },
                        new Person { Name = "Marcus" },
                    }
                },
                new Language {
                    Name = "தமிழ்",
                    EnglishName = "Tamil",
                    Code = "ta",
                    Translators = new Person[] {
                        Julian,
                    }
                },
                new Language {
                    Name = "ภาษาไทย",
                    EnglishName = "Thai",
                    Code = "th",
                    Translators = new Person[] {
                        new Person { Name = "Squishee Freshy" },
                        new Person { Name = "Platong34821" },
                        OHMKUB, // +1
                        crohmthz,
                        new Person { Name = "Game" },
                        new Person { Name = "YuuabyssSSID" },
                        new Person { Name = "SabbKor" },
                        new Person { Name = "toonnongaeoy" },
                    }
                },
                new Language {
                    Name = "Türkçe",
                    EnglishName = "Turkish",
                    Code = "tr",
                    Translators = new Person[] {
                        new Person { Name = "josephisticated", Url = "https://github.com/josephisticated" },
                        new Person { Name = "Ozan Akyüz" },
                        new Person { Name = "vLaDeR" },
                        Murat_Efendi,
                    }
                },
                new Language {
                    Name = "Українська",
                    EnglishName = "Ukrainian",
                    Code = "uk",
                    Translators = new Person[] {
                        new Person { Name = "MechaniX" },
                        new Person { Name = "Dmitromintenko" },
                        new Person { Name = "Desinger" },
                        new Person { Name = "Illia" },
                        new Person { Name = "jostua" },
                        new Person { Name = "stefanbanderovych" },
                        l0ngg,
                        new Person { Name = "Black Cat" },
                    }
                },
                new Language {
                    Name = "اُردُو",
                    EnglishName = "Urdu",
                    Code = "ur",
                    Translators = new Person[] {
                        new Person { Name = "xq34", Url = "https://github.com/S3ntryPositive" },
                        new Person { Name = "Muhammad Ali Ashraf" },
                        new Person { Name = "ATTiQ OP" },
                    }
                },
                new Language {
                    Name = "Tiếng Việt",
                    EnglishName = "Vietnamese",
                    Code = "vi",
                    Translators = new Person[] {
                        Mykm, // +2
                        new Person { Name = "dsbachle" },
                        new Person { Name = "Ayano" },
                        new Person { Name = "Nhathungtran2011" },
                        new Person { Name = "Rinka Ch. リンカタカナシ" },
                        new Person { Name = "Phnthnhnm0612" }, // +1
                        new Person { Name = "03_Trần" },
                        new Person { Name = "igijtykvj" },
                        new Person { Name = "kcott" }, // 0 translations
                    }
                },
                new Language {
                    Name = "简体中文",
                    EnglishName = "Chinese (simplified)",
                    Code = "zh-hans",
                    Translators = new Person[] {
                        westxlu,
                        new Person { Name = "Zjsun.ca" },
                        new Person { Name = "zozocha" },
                        new Person { Name = "Aaadddsssvvvavc" },
                    }
                },
                new Language {
                    Name = "繁體中文",
                    EnglishName = "Chinese (traditional)",
                    Code = "zh-hant",
                    Translators = new Person[] {
                        westxlu,
                        new Person { Name = "DragonTaki", Url = "https://steamcommunity.com/id/DragonTaki/" },
                        crohmthz, // 0 translations
                    }
                }
            };

            LanguageProgress = new Dictionary<string, string>();
            #region Generated code for progress
            LanguageProgress["ar"] = "90.76";
            LanguageProgress["hy"] = "90.76";
            LanguageProgress["az"] = "90.76";
            LanguageProgress["be"] = "90.76";
            LanguageProgress["bn"] = "90.76";
            LanguageProgress["bs"] = "99.16";
            LanguageProgress["bg"] = "93.28";
            LanguageProgress["my"] = "90.76";
            LanguageProgress["ca"] = "90.76";
            LanguageProgress["zh-hans"] = "100";
            LanguageProgress["zh-hant"] = "100";
            LanguageProgress["hr"] = "99.16";
            LanguageProgress["cs"] = "99.16";
            LanguageProgress["da"] = "82.35";
            LanguageProgress["nl"] = "100";
            LanguageProgress["et"] = "90.76";
            LanguageProgress["fil"] = "99.16";
            LanguageProgress["fi"] = "90.76";
            LanguageProgress["fr"] = "100";
            LanguageProgress["gl"] = "81.51";
            LanguageProgress["ka"] = "90.76";
            LanguageProgress["de"] = "99.16";
            LanguageProgress["de-ch"] = "99.16";
            LanguageProgress["el"] = "90.76";
            LanguageProgress["he"] = "99.16";
            LanguageProgress["hi"] = "99.16";
            LanguageProgress["hu"] = "93.28";
            LanguageProgress["is"] = "81.51";
            LanguageProgress["id"] = "90.76";
            LanguageProgress["it"] = "93.28";
            LanguageProgress["ja"] = "90.76";
            LanguageProgress["kn"] = "85.71";
            LanguageProgress["kk"] = "85.71";
            LanguageProgress["ko"] = "99.16";
            LanguageProgress["ku"] = "81.51";
            LanguageProgress["lo"] = "90.76";
            LanguageProgress["lv"] = "99.16";
            LanguageProgress["lt"] = "93.28";
            LanguageProgress["mk"] = "81.51";
            LanguageProgress["ms"] = "90.76";
            LanguageProgress["ml"] = "81.51";
            LanguageProgress["mn"] = "83.19";
            LanguageProgress["no"] = "82.35";
            LanguageProgress["pa"] = "99.16";
            LanguageProgress["fa"] = "100";
            LanguageProgress["pl"] = "99.16";
            LanguageProgress["pt"] = "99.16";
            LanguageProgress["pt-br"] = "99.16";
            LanguageProgress["ro"] = "96.64";
            LanguageProgress["ru"] = "100";
            LanguageProgress["sr"] = "99.16";
            LanguageProgress["sk"] = "99.16";
            LanguageProgress["sl"] = "85.71";
            LanguageProgress["es"] = "99.16";
            LanguageProgress["sv"] = "82.35";
            LanguageProgress["ta"] = "79.83";
            LanguageProgress["th"] = "99.16";
            LanguageProgress["tr"] = "93.28";
            LanguageProgress["uk"] = "93.28";
            LanguageProgress["ur"] = "84.03";
            LanguageProgress["vi"] = "100";
            LanguageProgress["cy"] = "81.51";
            #endregion

            Supporters = new List<Supporter>
            {
                new Supporter {
                    Name = "Grim",
                    Url = "https://www.savethekiwi.nz/",
                    USDAmount = "25.00",
                    AltAmount = "0.0008328 BTC"
                },
                new Supporter(
                    NoctusRaven,
                    USDAmount: "6.00"
                ),
                new Supporter {
                    Name = "Boefjim",
                    Url = "https://boefjim.com/",
                    USDAmount = "16.13",
                    AltAmount = "1000.00 RUB"
                },
                new Supporter {
                    Name = "Anonymous",
                    USDAmount = "2.62",
                    AltAmount = "0.00011304 BTC"
                },
                new Supporter {
                    Name = "Eli404",
                    Url = "https://linktr.ee/404femboy",
                    USDAmount = "5.09",
                    AltAmount = "5.00 EUR"
                },
                new Supporter(
                    TofixRs,
                    USDAmount: "0.45",
                    AltAmount: "1.00 BAT"
                ),
                new Supporter {
                    Name = "kiwi",
                    USDAmount = "50.69",
                    AltAmount = "50.00 EUR"
                },
                new Supporter {
                    Name = "Kushgo",
                    Url = "https://opensea.io/collection/worldtowers",
                    USDAmount = "5.00",
                    AltAmount = "0.00313295 ETH"
                },
                new Supporter {
                    Name = "Bilal_786",
                    Url = "https://discord.gg/zabPuE78ne",
                    USDAmount = "5.79",
                    AltAmount = "5.80 EUR"
                },
                new Supporter(
                    Yoshi,
                    USDAmount: "3.28",
                    AltAmount: "200.00 RUB"
                ),
                new Supporter {
                    Name = "Zag",
                    Url = "https://zag.rip",
                    USDAmount = "7.45",
                    AltAmount = "431.55 RUB"
                },
                new Supporter(
                    dragonGRaf,
                    USDAmount: "45.00",
                    AltAmount: "1949.00 RUB + 15.00 USDT"
                ),
                new Supporter {
                    Name = "SrNrike", // Josenrique
                    Url = "https://kyhlus.net/staff/srnrike",
                    USDAmount = "9.15",
                    AltAmount = "617.00 RUB"
                },
                new Supporter {
                    Name = "YJB",
                    Url = "https://owo.yjb.gay/",
                    USDAmount = "0.69",
                    AltAmount = "41.00 RUB"
                },
                new Supporter {
                    Name = "Jan",
                    USDAmount = "1.49",
                    AltAmount = "100.00 RUB"
                },
                new Supporter {
                    Name = "CJPro25",
                    USDAmount = "0.91",
                    AltAmount = "63.00 RUB"
                },
                new Supporter {
                    Name = "WEIRON GREIZER",
                    USDAmount = "0.39",
                    AltAmount = "27.66 RUB"
                },
                new Supporter {
                    Name = "Death",
                    USDAmount = "1.93",
                    AltAmount = "142.00 RUB"
                },
                new Supporter {
                    Name = "RICHKEED",
                    Url = "https://github.com/RICH-KEED",
                    USDAmount = "2.10",
                    AltAmount = "30.00 TRX"
                },
                new Supporter (
                    Mykm,
                    USDAmount: "1.30",
                    AltAmount: "100.00 RUB"
                ),
                new Supporter {
                    Name = "BennyKun",
                    Url = "https://github.com/Benny-Kun",
                    USDAmount = "6.93",
                    AltAmount = "0.00023698 BTC"
                },
                new Supporter {
                    Name = "Lucid", // kg***@gmail.com
                    USDAmount = "3.59",
                    AltAmount = "300.00 RUB"
                },
                new Supporter {
                    Name = "4NG3L",
                    Url = "https://4ng3l.com/",
                    USDAmount = "5.77",
                    AltAmount = "500.00 RUB"
                },
                new Supporter {
                    Name = "Crohnus1965",
                    USDAmount = "75.00",
                    AltAmount = "5922.75 RUB"
                },
                new Supporter {
                    Name = "Js9",
                    USDAmount = "24.05",
                    AltAmount = "2405.25 RUB"
                },
                new Supporter {
                    Name = "umamidayo",
                    Url = "https://www.roblox.com/users/6757996/profile",
                    USDAmount = "152.67",
                    AltAmount = "15000.00 RUB"
                },
                new Supporter {
                    Name = "JME",
                    Url = "https://jme.bio/",
                    USDAmount = "12.47",
                    AltAmount = "0.00047618 BTC"
                },
                new Supporter {
                    Name = "Nicola Occhipinti",
                    USDAmount = "3.44",
                    AltAmount = "309.00 RUB"
                },
                new Supporter {
                    Name = "WoomyAisaka",
                    Url = "https://woomyaisaka.com",
                    USDAmount = "1.00",
                    AltAmount = "87.00 RUB"
                },
                new Supporter {
                    Name = "5wi",
                    Url = "https://github.com/5wi5wi",
                    USDAmount = "4.82",
                    AltAmount = "471.00 RUB"
                },
                new Supporter {
                    Name = "Anonymous",
                    USDAmount = "4.93",
                    AltAmount = "0.00007299 BTC"
                },
                new Supporter {
                    Name = "Ribtex",
                    USDAmount = "1.88",
                    AltAmount = "150 RUB"
                },
            };

            NonMonetarySupporters = new List<NonMonetarySupporter>
            {
                new NonMonetarySupporter {
                    Name = "vouivre",
                    Url = "https://x.com/vvouivre",
                    DonationType = "A furry art",
                    DonationUrl = "https://www.customrp.xyz/donations/vouivre.png"
                },
                new NonMonetarySupporter {
                    Name = "Sojpan",
                    Url = "https://x.com/Illeg__al",
                    DonationType = "A furry art",
                    DonationUrl = "https://www.customrp.xyz/donations/Sojpan.png"
                },
                new NonMonetarySupporter {
                    Name = "NearbyFish",
                    Url = "https://x.com/Nearbyfish1",
                    DonationType = "A furry art",
                    DonationUrl = "https://www.customrp.xyz/donations/NearbyFish.png"
                },
                new NonMonetarySupporter {
                    Name = "Nekura",
                    Url = "https://x.com/nekumellow",
                    DonationType = "A furry art",
                    DonationUrl = "https://www.customrp.xyz/donations/nekumellow.png"
                },
            };
        }

        /// <summary>
        /// A try-catch wrapper function for saving app settings.
        /// </summary>
        /// <returns><see langword="True"/> if settings were saved properly, <see langword="false"/> otherwise.</returns>
        public static bool SaveSettings()
        {
            try
            {
                Properties.Settings.Default.Save();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{Strings.errorSavingSettings} {ex.Message}", Strings.error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// Opens given URL in the default browser.
        /// </summary>
        /// <param name="url">The URL to open.</param>
        public static void OpenInBrowser(string url)
        {
            bool success = false;

            try
            {
                Process.Start("explorer", url);
                success = true;
            }
            catch { }

            if (success)
                return;

            try
            {
                Process.Start(url);
                success = true;
            }
            catch { }

            if (success)
                return;

            Clipboard.SetText(url);
            MessageBox.Show(MainForm.ActiveForm, Strings.errorOpeningURL, Strings.error, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>
        /// A function to populate Settings -> Languages and Help -> Translators menus with languages and its translators.
        /// </summary>
        /// <param name="translatorsParent">Always <see cref="MainForm.translatorsToolStripMenuItem"/>.</param>
        /// <param name="translatorsHandler">Always <see cref="MainForm.OpenPersonsPage"/>.</param>
        /// <param name="languagesParent">Always <see cref="MainForm.languageToolStripMenuItem"/>.</param>
        /// <param name="languagesHandler">Always <see cref="MainForm.ChangeLanguage"/>.</param>
        public static void LanguagesSetup(ToolStripMenuItem translatorsParent, EventHandler translatorsHandler,
                                          ToolStripMenuItem languagesParent, EventHandler languagesHandler)
        {
            // Clearing out sample items I left in for design purposes
            languagesParent.DropDownItems.RemoveByKey("sampleToolStripMenuItem"); 
            translatorsParent.DropDownItems.Clear();

            var langParts = new[] {
                new ToolStripMenuItem("1/2"),
                new ToolStripMenuItem("2/2")
            };
            var tlParts = new[] {
                new ToolStripMenuItem("1/2"),
                new ToolStripMenuItem("2/2")
            };

            languagesParent.DropDownItems.AddRange(langParts);
            translatorsParent.DropDownItems.AddRange(tlParts);

            // Sorting the languages by the code just in case, even though I do that manually already
            Languages.Sort((x, y) => string.Compare(x.Code, y.Code, StringComparison.Ordinal));

            for (int i = 0; i < Languages.Count; i++)
            {
                var lang = Languages[i];

                string dialect = string.IsNullOrEmpty(lang.Dialect) ? "" : $" ({lang.Dialect})";

                // Populating Settings -> Languages
                langParts[langParts.Length * i / Languages.Count].DropDownItems
                    .Add(new ToolStripMenuItem(lang.Name + dialect, null, languagesHandler)
                    {
                        Tag = lang.Code,
                        ToolTipText = lang.EnglishName + dialect,
                    });

                if (lang.Code == "en")
                    continue;

                // Populating Help -> Translators
                var langStrip = new ToolStripMenuItem($"{lang.Name} ({lang.EnglishName}){dialect} - {LanguageProgress[lang.Code]}%");

                foreach (var tl in lang.Translators)
                {
                    var tlItem = new ToolStripMenuItem(tl.Name, null, translatorsHandler);
                    if (!string.IsNullOrEmpty(tl.Url))
                    {
                        tlItem.Image = Properties.Resources.globe;
                        tlItem.Tag = ("translator", tl.Url);
                        tlItem.ToolTipText = tl.Url;
                    }
                    langStrip.DropDownItems.Add(tlItem);
                }
                tlParts[tlParts.Length * i / Languages.Count].DropDownItems.Add(langStrip);
            }
        }

        /// <summary>
        /// A function to populate Help -> Supporter menu with supporters.
        /// </summary>
        /// <param name="parent">Always <see cref="MainForm.supportersToolStripMenuItem"/>.</param>
        /// <param name="handler">Always <see cref="MainForm.OpenPersonsPage"/>.</param>
        public static void SupportersSetup(ToolStripMenuItem parent, EventHandler handler)
        {
            // Clearing out sample item I left in for design purposes
            parent.DropDownItems.Clear();

            // Sort the supporters from higher to lower 
            Supporters.Sort((x, y) =>
            {
                float amtX = float.Parse(x.USDAmount, System.Globalization.CultureInfo.InvariantCulture);
                float amtY = float.Parse(y.USDAmount, System.Globalization.CultureInfo.InvariantCulture);

                return amtY.CompareTo(amtX);
            });

            // Populating Help -> Supporters
            foreach (var supporter in Supporters)
            {
                var altCur = "";
                if (!string.IsNullOrEmpty(supporter.AltAmount))
                    altCur = $" ({supporter.AltAmount})";

                var item = new ToolStripMenuItem($"{supporter.Name} - ${supporter.USDAmount}{altCur}", null, handler);

                if (!string.IsNullOrEmpty(supporter.Url))
                {
                    item.Image = Properties.Resources.globe;
                    item.Tag = ("supporter", supporter.Url);
                    item.ToolTipText = supporter.Url;
                }
                parent.DropDownItems.Add(item);
            }

            parent.DropDownItems.Add(new ToolStripSeparator());

            foreach (var nmSupporter in NonMonetarySupporters)
            {
                var item = new ToolStripMenuItem($"{nmSupporter.Name} - {nmSupporter.DonationType}", null, handler);

                if (!string.IsNullOrEmpty(nmSupporter.Url))
                {
                    item.Image = Properties.Resources.globe;
                    item.Tag = ("non-monetary supporter", nmSupporter.Url);
                    item.ToolTipText = nmSupporter.Url;
                }

                if (!string.IsNullOrEmpty(nmSupporter.DonationUrl))
                {
                    string txt = new System.ComponentModel.ComponentResourceManager(typeof(MainForm)).GetString("openToolStripMenuItem.Text");

                    item.DropDownItems.Add(new ToolStripMenuItem(txt, null, (o, e) => OpenInBrowser(nmSupporter.DonationUrl))
                    {
                        ToolTipText = nmSupporter.DonationUrl
                    });
                }

                parent.DropDownItems.Add(item);
            }
        }
    }
}
