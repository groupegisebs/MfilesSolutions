using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IEmailConnectorFactory
{
    IEmailConnector GetConnector(Domain.Enums.EmailProvider provider);
}
