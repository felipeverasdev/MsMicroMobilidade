using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Models.Mappings;

public static class UserMappings
{
    public static User ToDomain(this CreateUserRequest request, string passwordHash)
    {
        if (request.Address is null)
            throw new UserException("O endereço do usuário é obrigatório.", nameof(request.Address));

        var email = Email.Create(request.Email);
        var cpf = Cpf.Create(request.Cpf);
        var address = request.Address.ToDomain();

        return new User(
            request.FullName,
            email,
            cpf,
            address,
            request.Role,
            passwordHash);
    }

    public static UserResponse ToResponse(this User user)
        => new UserResponse(
            user.Id,
            user.FullName,
            user.Email.Value,
            user.Cpf.Masked,
            user.Address.ToResponse(),
            user.Role,
            user.Status,
            user.CreatedAt,
            user.UpdatedAt);

    public static UserSummaryResponse ToSummaryResponse(this User user)
        => new UserSummaryResponse(
            user.Id,
            user.FullName,
            user.Email.Value,
            user.Role);
}
