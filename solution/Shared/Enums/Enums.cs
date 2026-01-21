using System.ComponentModel;

namespace csharp.Shared.Enums;

public enum Gender
{
    [Description("Мужской")]
    MALE,
    
    [Description("Женский")]
    FEMALE
}

public enum MaritalStatus
{
    [Description("Холост")]
    SINGLE,
    
    [Description("Женат")]
    MARRIED,
    
    [Description("Разведен")]
    DIVORCED,
    
    [Description("Вдовец")]
    WIDOWED
}

public enum UserRole
{
    [Description("user")]
    USER,
    
    [Description("admin")]
    ADMIN
}

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var attribute = field.GetCustomAttributes(typeof(DescriptionAttribute), false)
            .FirstOrDefault() as DescriptionAttribute;
        
        return attribute?.Description ?? value.ToString();
    }
}