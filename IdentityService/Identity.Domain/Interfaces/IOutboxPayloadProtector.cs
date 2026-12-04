namespace Identity.Domain.Interfaces;

public interface IOutboxPayloadProtector
{
    string Protect(string payload);
    string Unprotect(string protectedPayload);
}
