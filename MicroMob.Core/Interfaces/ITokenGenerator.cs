using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public interface ITokenGenerator
{
    string GenerateToken(User user);
}
