using FCG.Api.Domain;
using Xunit;

namespace FCG.Api.Tests.Domain;

public sealed class UserTests
{
    [Fact]
    public void NewAccountIsActiveRegularUserWithNormalizedEmail()
    {
        var user = new User(" Ana Souza ", " Ana@FIAP.com.br ", "hash");

        Assert.Equal("Ana Souza", user.Name);
        Assert.Equal("ana@fiap.com.br", user.Email);
        Assert.Equal(UserRole.User, user.Role);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void RejectsInvalidEmail()
    {
        var exception = Assert.Throws<DomainException>(() => new User("Ana", "ana.fiap.com", "hash"));
        Assert.Equal("email", exception.Field);
    }

    [Fact]
    public void RejectsShortName()
    {
        var exception = Assert.Throws<DomainException>(() => new User("A", "a@fiap.com", "hash"));
        Assert.Equal("name", exception.Field);
    }

    [Fact]
    public void AdminCanPromoteAnotherUser()
    {
        var admin = new User("Admin", "admin@fcg.local", "hash", UserRole.Admin);
        var user = new User("Bruno", "bruno@fcg.local", "hash");

        user.ChangeRole(UserRole.Admin, admin.Id);

        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Fact]
    public void AdminCannotChangeOwnRole()
    {
        var admin = new User("Admin", "admin@fcg.local", "hash", UserRole.Admin);

        Assert.Throws<DomainException>(() => admin.ChangeRole(UserRole.User, admin.Id));
        Assert.Equal(UserRole.Admin, admin.Role);
    }

    [Fact]
    public void RejectsUndefinedRole()
    {
        var admin = new User("Admin", "admin@fcg.local", "hash", UserRole.Admin);
        var user = new User("Bruno", "bruno@fcg.local", "hash");

        Assert.Throws<DomainException>(() => user.ChangeRole((UserRole)42, admin.Id));
    }

    [Fact]
    public void AdminCanDeactivateAndReactivateAnotherUser()
    {
        var admin = new User("Admin", "admin@fcg.local", "hash", UserRole.Admin);
        var user = new User("Carla", "carla@fcg.local", "hash");

        user.SetActive(false, admin.Id);
        Assert.False(user.IsActive);

        user.SetActive(true, admin.Id);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void AdminCannotDeactivateOwnAccount()
    {
        var admin = new User("Admin", "admin@fcg.local", "hash", UserRole.Admin);

        Assert.Throws<DomainException>(() => admin.SetActive(false, admin.Id));
        Assert.True(admin.IsActive);
    }

    [Fact]
    public void RejectsEmptyPasswordHash()
    {
        var user = new User("Dani", "dani@fcg.local", string.Empty);

        Assert.Throws<DomainException>(() => user.SetPasswordHash(" "));
    }
}
