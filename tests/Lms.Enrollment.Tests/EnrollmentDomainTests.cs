using Lms.Modules.Enrollment.Domain;
using Lms.Enrollment.Tests.Infrastructure;
using Xunit;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Enrollment.Tests;

public sealed class EnrollmentDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_PurchaseWithoutPaymentId_Fails()
    {
        var result = EnrollmentAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), EnrollmentSource.Purchase, false, null, new TestClock(Now));

        Assert.False(result.IsSuccess);
        Assert.Equal("payment_id_required", result.Error!.Code);
    }

    [Fact]
    public void Create_InstructorSelfEnrollment_IsExcludedFromStatistics()
    {
        var result = EnrollmentAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), EnrollmentSource.Free, true, null, new TestClock(Now));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsInstructorSelfEnrollment);
        Assert.False(result.Value.CountsForStatistics);
        Assert.True(result.Value.HasAccess);
    }

    [Fact]
    public void Complete_AndRevoke_AreIdempotent()
    {
        var enrollment = EnrollmentAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), EnrollmentSource.Free, false, null, new TestClock(Now)).Value;
        var clock = new TestClock(Now);

        Assert.True(enrollment.Complete(clock).IsSuccess);
        Assert.True(enrollment.Complete(clock).IsSuccess);
        Assert.Equal(EnrollmentStatus.Completed, enrollment.Status);
        Assert.True(enrollment.HasAccess);

        Assert.True(enrollment.Revoke("refund", clock).IsSuccess);
        Assert.True(enrollment.Revoke("refund", clock).IsSuccess);
        Assert.Equal(EnrollmentStatus.Revoked, enrollment.Status);
        Assert.False(enrollment.HasAccess);
        Assert.Single(enrollment.DomainEvents.OfType<EnrollmentRevoked>());
    }

    [Theory]
    [InlineData(EnrollmentSource.Free, 0, false)]
    [InlineData(EnrollmentSource.Subscription, 0, false)]
    [InlineData(EnrollmentSource.Purchase, 6, true)]
    [InlineData(EnrollmentSource.Purchase, 8, false)]
    [InlineData(EnrollmentSource.Purchase, 6, false, 20)]
    public void ValidateRefund_EnforcesSourceWindowAndProgress(
        EnrollmentSource source,
        int daysAfterEnrollment,
        bool expectedValid,
        int progress = 5)
    {
        var clock = new TestClock(Now);
        var enrollment = EnrollmentAggregate.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            source,
            false,
            source == EnrollmentSource.Purchase ? Guid.NewGuid().ToString() : null,
            clock).Value;
        var policy = new RefundPolicy(7, 20m);

        var result = enrollment.ValidateRefund(policy, progress, new TestClock(Now.AddDays(daysAfterEnrollment)));

        Assert.Equal(expectedValid, result.IsSuccess);
    }
}
