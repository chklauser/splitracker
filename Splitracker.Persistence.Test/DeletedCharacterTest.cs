using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Splitracker.Domain;
using Splitracker.Persistence.Groups;
using Splitracker.Persistence.Model;
using Splitracker.Persistence.Timelines;
using Character = Splitracker.Persistence.Model.Character;
using Group = Splitracker.Persistence.Model.Group;
using GroupRole = Splitracker.Persistence.Model.GroupRole;
using Timeline = Splitracker.Persistence.Model.Timeline;

namespace Splitracker.Persistence.Test;

/// <summary>
/// Deleting a character does not remove its id from groups and timelines. Both must remain accessible.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class DeletedCharacterTest : RavenIntegrationTestBase
{
    const string GroupId = "Groups/g1";
    const string JoinCode = "join-g1";
    const string ExistingId = "Characters/u1/existing";
    const string DeletedReadyId = "Characters/u1/deleted-ready";
    const string DeletedTickId = "Characters/u1/deleted-tick";

    RavenGroupRepository groups = null!;
    RavenTimelineRepository timelines = null!;
    ClaimsPrincipal principal = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        groups = new(CurrentStore, NullLogger<RavenGroupRepository>.Instance, UserRepository);
        await groups.StartAsync(default);
        timelines = new(CurrentStore, NullLogger<RavenTimelineRepository>.Instance, UserRepository);
        await timelines.StartAsync(default);

        principal = FakeUserPrincipal("u1", "GameMaster");
        var userId = await UserRepository.GetUserIdAsync(principal);

        using var session = CurrentStore.OpenAsyncSession();
        await session.StoreAsync(new Character(ExistingId, "Existing",
            new() { BaseCapacity = 5 },
            new() { BaseCapacity = 5 }));
        await session.StoreAsync(new Group {
            Id = GroupId,
            Name = "Group",
            JoinCode = JoinCode,
            CharacterIds = [ExistingId, DeletedReadyId, DeletedTickId],
            Members = [new() { UserId = userId, Role = GroupRole.GameMaster }],
        });
        await session.StoreAsync(new Timeline {
            GroupId = GroupId,
            Effects = [],
            ReadyCharacterIds = [DeletedReadyId, ExistingId],
            Ticks = [new() { Type = TickType.Recovers, At = 3, CharacterId = DeletedTickId }],
        });
        await session.SaveChangesAsync();
        WaitForIndexing();
    }

    [Test]
    public async Task OpenTimeline_OmitsDeletedCharacters()
    {
        await using var handle = await timelines.OpenSingleAsync(principal, GroupId);

        handle.Should().NotBeNull();
        handle!.Timeline.Characters.Keys.Should().Equal(ExistingId);
        handle.Timeline.Ready.Select(c => c.Id).Should().Equal(ExistingId);
        handle.Timeline.Ticks.Should().BeEmpty();
    }

    [Test]
    public async Task OpenGroup_OmitsDeletedCharacters()
    {
        await using var handle = await groups.OpenSingleAsync(principal, GroupId);

        handle.Should().NotBeNull();
        handle!.Group.Characters.Keys.Should().Equal(ExistingId);
    }

    [Test]
    public async Task GetByJoinCode_OmitsDeletedCharacters()
    {
        var result = await groups.GetByJoinCodeAsync(principal, JoinCode);

        result.Should().BeOfType<JoinResult.GroupAlreadyJoined>()
            .Which.Group.Characters.Keys.Should().Equal(ExistingId);
    }
}
