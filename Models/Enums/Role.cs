
namespace CampusConnect.Models.Enums;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Coach = "Coach";
    public const string Member = "Member";

    public static readonly string[] All = [Administrator, Coach, Member];
}
