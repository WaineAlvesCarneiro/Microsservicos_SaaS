namespace Identity.Domain.Interfaces;

public interface ISmtpPasswordProtector
{
    string Protect(string password);
    string Unprotect(string protectedPassword);
}
