using BuildingBlocks.Domain;
using Identity.Domain.Enums;

namespace Identity.Domain.Entities;

public sealed class User : Entity
{
    private readonly List<Role> _roles = [];

    private User()
    {
    }

    private User(Guid id, string name, string surname, string phoneNumber, string passwordHash)
        : base(id)
    {
        Name = name;
        Surname = surname;
        PhoneNumber = phoneNumber;
        PasswordHash = passwordHash;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public string Name { get; private set; } = string.Empty;
    public string Surname { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<Role> Roles => _roles.AsReadOnly();

    public static User Create(string name, string surname, string phoneNumber, string passwordHash) =>
        new(Guid.NewGuid(), name.Trim(), surname.Trim(), phoneNumber.Trim(), passwordHash);

    public void UpdateProfile(string name, string surname, string phoneNumber)
    {
        Name = name.Trim();
        Surname = surname.Trim();
        PhoneNumber = phoneNumber.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void AddRole(Role role)
    {
        if (_roles.All(r => r.Id != role.Id))
        {
            _roles.Add(role);
        }
    }

    public void SetRoles(IEnumerable<Role> roles)
    {
        _roles.Clear();
        foreach (var role in roles)
        {
            if (_roles.All(r => r.Id != role.Id))
            {
                _roles.Add(role);
            }
        }

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool HasRole(RoleType roleType) => _roles.Any(r => r.Id == (int)roleType);
}
