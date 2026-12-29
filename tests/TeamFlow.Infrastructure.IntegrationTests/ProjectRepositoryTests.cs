using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class ProjectRepositoryTests : DatabaseTest
   {
      public ProjectRepositoryTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task SavedProject_IsReloadedWithCreatorAsOnlyMember()   // AC-2.1.1, BR-P4
      {
         var creator = NewUser("Paul");
         await Save(creator);
         var project = NewProject(creator, status: ProjectStatus.Active);
         var repository = NewScope<IProjectRepository>();
         await repository.AddAsync(project);
         await repository.SaveChangesAsync();

         var loaded = await NewScope<IProjectRepository>().GetByIdAsync(project.Id);

         Assert.NotNull(loaded);
         Assert.Equal("Website", loaded.Name);
         Assert.Equal("Description", loaded.Description);
         Assert.Equal(Start, loaded.StartDate);
         Assert.Equal(Start.AddDays(30), loaded.EndDate);
         Assert.Equal(ProjectStatus.Active, loaded.Status);
         Assert.Equal(DateTimeKind.Utc, loaded.UpdatedAt!.Value.Kind);   // BR-X1
         var member = Assert.Single(loaded.Members);
         Assert.Equal(creator.Id, member.UserId);
         Assert.Equal(Now, member.JoinedAt);
      }

      [Fact]
      public async Task Save_WhenTheMemberCannotBeSaved_SavesNoProjectEither()   // AC-2.1.5
      {
         var creator = NewUser("Paul");
         await Save(creator);
         var project = NewProject(creator);
         project.AddMember(NewUser("Ghost"), Now);   // never saved, so the member row is rejected
         var repository = NewScope<IProjectRepository>();
         await repository.AddAsync(project);

         await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

         Assert.False(await NewScope<TeamFlowDbContext>().Projects.AnyAsync());
      }

      [Fact]
      public async Task AddedAndRemovedMembers_AreSaved()   // US-2.4
      {
         var creator = NewUser("Paul");
         var ana = NewUser("Ana");
         var bob = NewUser("Bob");
         var project = NewProject(creator);
         project.AddMember(ana, Now);
         await Save(creator, ana, bob, project);

         var repository = NewScope<IProjectRepository>();
         var loaded = await repository.GetByIdAsync(project.Id);
         loaded!.AddMember(bob, Now);
         loaded.RemoveMember(ana.Id, openTaskCount: 0, Now);
         await repository.SaveChangesAsync();

         var reloaded = await NewScope<IProjectRepository>().GetByIdAsync(project.Id);
         Assert.True(reloaded!.IsMember(creator.Id));
         Assert.True(reloaded.IsMember(bob.Id));
         Assert.False(reloaded.IsMember(ana.Id));
      }

      [Fact]
      public async Task Save_WhenTheSameMemberWasAddedMeanwhile_IsAConflict()   // BR-P11
      {
         var creator = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(creator);
         await Save(creator, ana, project);
         var first = NewScope<IProjectRepository>();
         var second = NewScope<IProjectRepository>();
         (await first.GetByIdAsync(project.Id))!.AddMember(ana, Now);
         (await second.GetByIdAsync(project.Id))!.AddMember(ana, Now);
         await first.SaveChangesAsync();

         var exception = await Assert.ThrowsAsync<ConflictException>(() => second.SaveChangesAsync());

         Assert.Contains("already a member", exception.Message);
      }

      [Fact]
      public async Task Save_WhenTheSameMemberWasRemovedMeanwhile_IsAConflict()
      {
         var creator = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(creator);
         project.AddMember(ana, Now);
         await Save(creator, ana, project);
         var first = NewScope<IProjectRepository>();
         var second = NewScope<IProjectRepository>();
         (await first.GetByIdAsync(project.Id))!.RemoveMember(ana.Id, 0, Now);
         (await second.GetByIdAsync(project.Id))!.RemoveMember(ana.Id, 0, Now);
         await first.SaveChangesAsync();

         await Assert.ThrowsAsync<ConflictException>(() => second.SaveChangesAsync());
      }

      [Fact]
      public async Task CountOpenTasks_CountsOnlyOpenTasksOfThatUserInThatProject()   // BR-P12
      {
         var creator = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(creator);
         var other = NewProject(creator, "Mobile");
         project.AddMember(ana, Now);
         other.AddMember(ana, Now);
         await Save(creator, ana, project, other);
         await Save(
            NewTask(project, TaskItemStatus.ToDo, ana),
            NewTask(project, TaskItemStatus.InReview, ana),
            NewTask(project, TaskItemStatus.Done, ana),
            NewTask(project, TaskItemStatus.ToDo, ana, archived: true),
            NewTask(project, TaskItemStatus.ToDo, creator),
            NewTask(project),
            NewTask(other, TaskItemStatus.ToDo, ana));

         Assert.Equal(2, await NewScope<ITaskRepository>().CountOpenTasksAsync(project.Id, ana.Id));
      }
   }
}
