namespace RoomReserver.Auth;

public static class Roles
{
    public const string Staff = "Staff";
    public const string Student = "Student";
}

public static class Policies
{
    public const string StaffOnly = "StaffOnly";
    public const string CanBook = "CanBook";
}
