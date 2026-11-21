using Auth0rize.Domain.Entities;
using Auth0rize.Domain.Exceptions;

namespace Auth0rize.Domain.Rules;

public static class SystemOwnerRules
{
    public static bool CanDelete(User target, User systemOwner)
    {
        if (target.Id == systemOwner.Id)
            throw new ForbiddenException("System owner cannot delete themselves.");

        if (target.IsSystemOwner)
            throw new ForbiddenException("Cannot delete another system owner.");

        return true;
    }

    public static bool CanDisable(User target, User systemOwner)
    {
        if (target.Id == systemOwner.Id)
            throw new ForbiddenException("System owner cannot disable themselves.");

        if (target.IsSystemOwner)
            throw new ForbiddenException("Cannot disable another system owner.");

        return true;
    }

    public static bool CanDemote(User target, User systemOwner)
    {
        if (target.Id == systemOwner.Id)
            throw new ForbiddenException("System owner cannot demote themselves.");

        if (target.IsSystemOwner)
            throw new ForbiddenException("Cannot demote another system owner.");

        return true;
    }

    public static bool CanTransfer(User currentOwner, IEnumerable<User> otherAdmins)
    {
        if (!otherAdmins.Any())
            throw new ConflictException(
                "TRANSFER_BLOCKED",
                "No eligible administrators found. Assign an admin before transferring ownership.");

        return true;
    }
}
