namespace Identity.Domain.Entities;

public sealed class Role
{
    private Role()
    {
    }

    public Role(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
}

public sealed class UserRole
{
    private UserRole()
    {
    }

    public UserRole(Guid userId, int roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public Guid UserId { get; private set; }
    public int RoleId { get; private set; }
}
