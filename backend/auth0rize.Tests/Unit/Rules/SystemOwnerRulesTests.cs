using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;
using Auth0rize.Domain.Rules;
using FluentAssertions;
using Xunit;

namespace Auth0rize.Tests.Unit.Rules;

public class SystemOwnerRulesTests
{
    [Fact]
    public void CanDelete_IsSystemOwner_ReturnsFalse()
    {
        var systemOwner = new User { Id = 1, IsSystemOwner = true };
        var target = new User { Id = 2, IsSystemOwner = true };

        var act = () => SystemOwnerRules.CanDelete(target, systemOwner);

        act.Should().Throw<ForbiddenException>();
    }

    [Fact]
    public void CanDelete_HasOtherUsers_ReturnsTrue()
    {
        var systemOwner = new User { Id = 1, IsSystemOwner = true };
        var target = new User { Id = 2, IsSystemOwner = false };

        var result = SystemOwnerRules.CanDelete(target, systemOwner);

        result.Should().BeTrue();
    }

    [Fact]
    public void CanDisable_IsSystemOwner_NoOtherUsers_ReturnsFalse()
    {
        var systemOwner = new User { Id = 1, IsSystemOwner = true };
        var target = new User { Id = 1, IsSystemOwner = true };

        var act = () => SystemOwnerRules.CanDisable(target, systemOwner);

        act.Should().Throw<ForbiddenException>();
    }

    [Fact]
    public void CanDemote_IsSystemOwner_ReturnsFalse()
    {
        var systemOwner = new User { Id = 1, IsSystemOwner = true };
        var target = new User { Id = 2, IsSystemOwner = true };

        var act = () => SystemOwnerRules.CanDemote(target, systemOwner);

        act.Should().Throw<ForbiddenException>();
    }

    [Fact]
    public void CanTransfer_HasOtherAdmins_ReturnsTrue()
    {
        var currentOwner = new User { Id = 1, IsSystemOwner = true };
        var otherAdmins = new List<User>
        {
            new() { Id = 2, IsSystemOwner = false }
        };

        var result = SystemOwnerRules.CanTransfer(currentOwner, otherAdmins);

        result.Should().BeTrue();
    }
}
