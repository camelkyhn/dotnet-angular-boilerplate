namespace Boilerplate.Middleware.Enums.Identity
{
    public enum UserLoginAttemptResultType
    {
        Succeeded,
        WrongPassword,
        WrongTwoFactorCode,
        LockedOut,
        EmailNotConfirmed
    }
}