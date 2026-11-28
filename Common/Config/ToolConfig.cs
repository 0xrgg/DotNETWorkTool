using DotNETworkTool.Common.Util;

namespace DotNETworkTool.Common.Config
{
    public class ToolConfig
    {
        public static readonly string BaseDirectory = AppContext.BaseDirectory;
        public static readonly string ConfigPath = Path.Combine(BaseDirectory, "Common", "Config", "config.ini");

        public static bool CUSTOM_PORT_SCAN { get; set; }
        public static bool CUSTOM_IP_SCAN { get; set; }
        public static string? LOG_FILE_PATH { get; set; }
        public static string MAC_LIST_PATH { get; set; } = string.Empty;
        public static string PORT_LIST_PATH { get; set; } = string.Empty;
        public static IEnumerable<int> CUSTOM_PORTS { get; set; } = Enumerable.Empty<int>();
        public static IEnumerable<string> CUSTOM_IP_ADDRESSES { get; set; } = Enumerable.Empty<string>();

        /// <summary>OUI ("00-00-00", upper case) to vendor name.</summary>
        public static IReadOnlyDictionary<string, string> MAC_VENDORS { get; private set; } = new Dictionary<string, string>();

        public static List<ConfigSetting> ConfigSettings { get; set; } = new();
        public static bool WIN_HOST_OS { get; set; }

        public static void BuildConfig(IConsoleOutput output)
        {
            WIN_HOST_OS = OperatingSystem.IsWindows();

            if (WIN_HOST_OS)
            {
                try
                {
                    Console.SetWindowSize(120, 30);
                }
                catch (Exception ex) when (ex is IOException or ArgumentOutOfRangeException or PlatformNotSupportedException)
                {
                    // Redirected output or a screen too small for 120x30 - carry on with the current size.
                    output.Debug($"Could not resize console window: {ex.Message}");
                }
            }

            ConfigSettings = new List<ConfigSetting>();

            output.Info($"Loading config from {ConfigPath}");

            LoadConfigFile(output);
            var CPS = RetrieveValue(ConfigSettings, "CUSTOM_PORT_SCAN");
            var CIS = RetrieveValue(ConfigSettings, "CUSTOM_IP_SCAN");
            var LFP = RetrieveValue(ConfigSettings, "LOG_FILE_PATH");
            var MLP = RetrieveValue(ConfigSettings, "MAC_LIST_PATH");
            var PLP = RetrieveValue(ConfigSettings, "PORT_LIST_PATH");
            var CP = RetrieveValue(ConfigSettings, "CUSTOM_PORTS");
            var CIA = RetrieveValue(ConfigSettings, "CUSTOM_IP_ADDRESSES").PropertyValue;

            CUSTOM_PORT_SCAN = ConfigConverter.ConvertConfigToBool(CPS);
            CUSTOM_IP_SCAN = ConfigConverter.ConvertConfigToBool(CIS);
            LOG_FILE_PATH = LFP.PropertyValue;
            MAC_LIST_PATH = !String.IsNullOrWhiteSpace(MLP.PropertyValue) ? MLP.PropertyValue.Trim() : Path.Combine(BaseDirectory, "Common", "Resources", "MacList.txt");
            PORT_LIST_PATH = !String.IsNullOrWhiteSpace(PLP.PropertyValue) ? PLP.PropertyValue.Trim() : Path.Combine(BaseDirectory, "Common", "Resources", "PortList.txt");
            CUSTOM_PORTS = ConfigConverter.ConvertToIntArray(CP.PropertyValue);
            CUSTOM_IP_ADDRESSES = ConfigConverter.ConvertToStringArray(CIA);

            LoadMACList(output);

            ConfigSettings.Clear();
        }

        public static void LoadMACList(IConsoleOutput output)
        {
            var vendors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var line in CommonOperations.LoadListFromFile(MAC_LIST_PATH, output))
            {
                var parts = line.Split(CommonConsole.separator[0], 2);
                if (parts.Length == 2)
                    vendors.TryAdd(parts[0].Trim(), parts[1].Trim());
            }

            MAC_VENDORS = vendors;
            output.Debug($"Loaded {vendors.Count} MAC vendor prefixes from {MAC_LIST_PATH}");
        }

        public static ConfigSetting RetrieveValue(List<ConfigSetting> config, string propertyName)
        {
            return config.FirstOrDefault(y => y.PropertyName == propertyName)
                ?? throw new InvalidDataException($"Config setting '{propertyName}' is missing from {ConfigPath}");
        }

        public static bool LoadConfigFile(IConsoleOutput output)
        {
            try
            {
                CreateFileIfNotExists(output);
                CommonOperations.LoadListFromFile(ConfigPath, output)
                    .Where(line => !string.IsNullOrWhiteSpace(line))
                    .ToList()
                    .ForEach(x => ConfigSettings.Add(BuildSetting(x)));
                return true;
            }
            catch (Exception ex)
            {
                output.Error($"Error loading config file {ConfigPath}", ex);
                Environment.Exit(-1);
                return false;
            }
        }

        public static ConfigSetting BuildSetting(string configString)
        {
            var configPair = configString.Split('=', 2);

            if (configPair.Length != 2)
                throw new InvalidDataException($"Expected NAME=value but found '{configString}'");

            var configSetting = new ConfigSetting { PropertyName = configPair[0], PropertyValue = configPair[1] };
            var result = new ConfigSettingValidator().Validate(configSetting);

            if (!result.IsValid)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
                throw new InvalidDataException($"Invalid config line '{configString}': {errors}");
            }

            return configSetting;
        }

        public static void CreateFileIfNotExists(IConsoleOutput output)
        {
            if (File.Exists(ConfigPath))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath, CreateConfigTemplate());
            output.Warning($"No config found - created a template at {ConfigPath}");
        }

        public static string CreateConfigTemplate()
        {
            return "CUSTOM_PORT_SCAN=false\r\n" +
                    "CUSTOM_IP_SCAN=false\r\n" +
                    "LOG_FILE_PATH='C:/Test/Dir/File.txt'\r\n" +
                    "MAC_LIST_PATH='C:/Test/Dir/File.txt'\r\n" +
                    "PORT_LIST_PATH='C:/Test/Dir/File.txt'\r\n" +
                    "CUSTOM_PORTS='1 2 80 8008'" +
                    "CUSTOM_IP_ADDRESSES=''";
        }
    }
}
