using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HaaF.Web.Data;

public sealed class InvitationRedemptionService(HaaFDbContext db, UserManager<HaaFUser> users)
{
    public async Task<InvitationRedemptionResult> RedeemAsync(
        string token,
        string email,
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return InvitationRedemptionResult.Invalid;
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))).ToLowerInvariant();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var invitation = await db.Invitations.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        if (invitation is null || invitation.ExpiresAtUtc <= DateTimeOffset.UtcNow ||
            !string.Equals(invitation.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return InvitationRedemptionResult.Invalid;
        }

        var userId = Guid.NewGuid();
        var redeemedAt = DateTimeOffset.UtcNow;
        var claimed = await db.Invitations
            .Where(x => x.Id == invitation.Id && x.RedeemedAtUtc == null && x.RedeemedByUserId == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.RedeemedByUserId, (Guid?)userId), cancellationToken);

        if (claimed != 1)
        {
            return InvitationRedemptionResult.Invalid;
        }

        var user = new HaaFUser
        {
            Id = userId,
            UserName = username.Trim(),
            Email = invitation.Email,
            EmailConfirmed = true
        };
        var create = await users.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return InvitationRedemptionResult.AccountRejected;
        }

        invitation.RedeemedAtUtc = redeemedAt;
        invitation.RedeemedByUserId = user.Id;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new InvitationRedemptionResult(user, null);
    }
}

public sealed record InvitationRedemptionResult(HaaFUser? User, InvitationRedemptionFailure? Failure)
{
    public static InvitationRedemptionResult Invalid { get; } = new(null, InvitationRedemptionFailure.Invalid);
    public static InvitationRedemptionResult AccountRejected { get; } = new(null, InvitationRedemptionFailure.AccountRejected);
    public bool Succeeded => User is not null;
}

public enum InvitationRedemptionFailure
{
    Invalid,
    AccountRejected
}
