using Lms.Api.Progress;
using Lms.Modules.Courses.Data;
using Lms.Modules.Courses.Domain;
using Lms.Modules.Enrollment.Services;
using Lms.Modules.Progress.Services;
using Lms.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lms.Progress.Tests;

public sealed class ProgressHostAdapterTests : ProgressTestBase
{
    private readonly ProgressApiFactory _factory = new();

    protected override ProgressApiFactory Factory => _factory;

    [Fact]
    public async Task Progress_lookup_maps_batched_results_to_snapshots()
    {
        var userId = Guid.NewGuid();
        var courseOne = Guid.NewGuid();
        var courseTwo = Guid.NewGuid();
        var firstLesson = Guid.NewGuid();
        var secondLesson = Guid.NewGuid();

        SeedCourse(courseOne, (firstLesson, 100, 1, 1));
        SeedCourse(courseTwo, (secondLesson, 100, 1, 1));
        SeedEnrollment(userId, courseOne);
        SeedEnrollment(userId, courseTwo);

        using var client = ClientFor(userId);
        await client.PostAsync($"/api/lessons/{firstLesson}/complete", content: null);

        using var scope = Factory.CreateScope();
        var lookup = scope.ServiceProvider.GetRequiredService<IProgressLookup>();
        var snapshots = await lookup.GetProgressAsync(userId, [courseOne, courseTwo]);

        Assert.Equal(2, snapshots.Count);
        Assert.Equal(100m, snapshots[courseOne].Percent);
        Assert.Equal(0m, snapshots[courseTwo].Percent);
        Assert.Equal(firstLesson, snapshots[courseOne].LastLessonId);
        Assert.NotNull(snapshots[courseOne].CompletedAt);
        Assert.Equal(DateTimeOffset.UnixEpoch, snapshots[courseTwo].LastActivityAt);
    }

    [Fact]
    public async Task Catalog_adapter_maps_sections_orders_lessons_and_excludes_deleted()
    {
        var options = new DbContextOptionsBuilder<CoursesDbContext>()
            .UseInMemoryDatabase($"LmsProgressCourses_{Guid.NewGuid():N}")
            .Options;
        await using var db = new CoursesDbContext(options);

        var clock = new SystemClock();
        var courseId = Guid.NewGuid();
        var sectionOne = Section.Create(courseId, "One", 1, clock);
        var sectionTwo = Section.Create(courseId, "Two", 2, clock);
        var lessonOne = Lesson.Create(sectionOne.Id, "One", LessonType.Video, 100, false, 2, clock).Value;
        var lessonTwo = Lesson.Create(sectionOne.Id, "Two", LessonType.Video, 200, false, 1, clock).Value;
        var lessonThree = Lesson.Create(sectionTwo.Id, "Three", LessonType.Video, 300, false, 1, clock).Value;
        lessonTwo.SoftDelete();

        db.Sections.AddRange(sectionOne, sectionTwo);
        db.Lessons.AddRange(lessonOne, lessonTwo, lessonThree);
        await db.SaveChangesAsync();

        var adapter = new CourseLessonCatalogAdapter(db);
        var lessons = await adapter.GetLessonsAsync(courseId);

        Assert.Equal(new[] { lessonOne.Id, lessonThree.Id }, lessons.Select(lesson => lesson.LessonId));
        Assert.Equal(100, lessons[0].DurationSeconds);
        Assert.Equal(300, lessons[1].DurationSeconds);
        Assert.Null(await adapter.FindLessonAsync(lessonTwo.Id));

        var otherCourse = Guid.NewGuid();
        var batch = await adapter.GetLessonsByCoursesAsync([courseId, otherCourse]);
        Assert.Equal(2, batch[courseId].Count);
        Assert.Empty(batch[otherCourse]);
    }
}