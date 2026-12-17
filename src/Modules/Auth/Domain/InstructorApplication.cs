using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Auth.Domain;

/// <summary>
/// An instructor's request to teach. Approval is additive: the account keeps
/// its student role and gains the instructor role.
/// </summary>
public sealed class InstructorApplication : Entity<Guid>
{
    private InstructorApplication()
    {
    }

    private InstructorApplication(Guid id, Guid userId, DateTimeOffset now)
        : base(id)
    {
        UserId = userId;
        Status = InstructorApplicationStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }

    public AuthUser User { get; private set; } = null!;

    public InstructorApplicationStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public Guid? DecidedByUserId { get; private set; }

    public static InstructorApplication Request(Guid userId, DateTimeOffset now) =>
        new(Guid.NewGuid(), userId, now);

    public void Approve(Guid adminUserId, DateTimeOffset now)
    {
        EnsurePending();

        Status = InstructorApplicationStatus.Approved;
        RejectionReason = null;
        DecidedAt = now;
        DecidedByUserId = adminUserId;
        UpdatedAt = now;
    }

    public void Reject(Guid adminUserId, string reason, DateTimeOffset now)
    {
        EnsurePending();
        Guard.ThrowIfNullOrWhiteSpace(reason, nameof(reason));

        Status = InstructorApplicationStatus.Rejected;
        RejectionReason = reason.Trim();
        DecidedAt = now;
        DecidedByUserId = adminUserId;
        UpdatedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != InstructorApplicationStatus.Pending)
        {
            throw new DomainException("Instructor application has already been decided.");
        }
    }
}