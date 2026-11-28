using FluentValidation;

namespace DotNETworkTool.Common.Config
{
    public class ConfigSetting
    {
        public string PropertyName { get; set; } = string.Empty;
        public string PropertyValue { get; set; } = string.Empty;
    }

    public class ConfigSettingValidator : AbstractValidator<ConfigSetting>
    {
        public ConfigSettingValidator()
        {
            RuleFor(x => x.PropertyName).Matches(@"^[a-zA-Z_]*$");
            // Allows path characters (: / \ -) so LOG_FILE_PATH, MAC_LIST_PATH and PORT_LIST_PATH can be set.
            RuleFor(x => x.PropertyValue).Matches(@"^[a-zA-Z0-9_., :/\\-]*$");
        }
    }
}
