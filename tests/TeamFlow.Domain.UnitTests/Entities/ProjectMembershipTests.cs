using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.UnitTests.Entities
{
   public class ProjectMembershipTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Later = Now.AddHours(1);

      private static readonly Guid CreatorId = Guid.NewGuid();

      private static Project CreateProject()
          => new("Website", null, new DateTime(2026, 12, 1), null, CreatorId, Now);

      private static User CreateUser()
          => new("Ana", "Popescu", "ana@example.com", UserRole.Employee, Now);

      private static void ArchiveProject(Project project)
      {
         project.ChangeStatus(ProjectStatus.Completed, Now);
         project.Archive(Now);
      }

      [Fact]
      public void Constructor_AddsCreatorAsMember()   // BR-P4
      {
         var project = CreateProject();

         var member = Assert.Single(project.Members);
         Assert.Equal(project.Id, member.ProjectId);
         Assert.Equal(CreatorId, member.UserId);
         Assert.Equal(Now, member.JoinedAt);
      }

      [Fact]
      public void AddMember_WithActiveUser_AddsMemberAndSetsUpdatedAt()   // BR-P10
      {
         var project = CreateProject();
         var user = CreateUser();

         project.AddMember(user, Later);

         var member = Assert.Single(project.Members, m => m.UserId == user.Id);
         Assert.Equal(project.Id, member.ProjectId);
         Assert.Equal(Later, member.JoinedAt);
         Assert.True(project.IsMember(user.Id));
         Assert.Equal(Later, project.UpdatedAt);
      }

      [Fact]
      public void AddMember_WithInactiveUser_Throws()   // BR-P10
      {
         var project = CreateProject();
         var user = CreateUser();
         user.DeactivateUser();

         var ex = Assert.Throws<BusinessRuleException>(() => project.AddMember(user, Later));

         Assert.Contains("active", ex.Message);
         Assert.False(project.IsMember(user.Id));
         Assert.Null(project.UpdatedAt);
      }

      [Fact]
      public void AddMember_WhenAlreadyMember_Throws()   // BR-P11
      {
         var project = CreateProject();
         var user = CreateUser();
         project.AddMember(user, Now);

         var ex = Assert.Throws<BusinessRuleException>(() => project.AddMember(user, Later));

         Assert.Contains("already a member", ex.Message);
         Assert.Single(project.Members, m => m.UserId == user.Id);
      }

      [Fact]
      public void AddMember_WhenProjectArchived_Throws()   // BR-P7
      {
         var project = CreateProject();
         var user = CreateUser();
         ArchiveProject(project);

         var ex = Assert.Throws<BusinessRuleException>(() => project.AddMember(user, Later));

         Assert.Contains("read-only", ex.Message);
         Assert.False(project.IsMember(user.Id));
      }

      [Fact]
      public void RemoveMember_WithoutOpenTasks_RemovesMemberAndSetsUpdatedAt()   // BR-P12
      {
         var project = CreateProject();
         var user = CreateUser();
         project.AddMember(user, Now);

         project.RemoveMember(user.Id, openTaskCount: 0, Later);

         Assert.False(project.IsMember(user.Id));
         Assert.True(project.IsMember(CreatorId));
         Assert.Equal(Later, project.UpdatedAt);
      }

      [Fact]
      public void RemoveMember_WithOpenTasks_Throws()   // BR-P12
      {
         var project = CreateProject();
         var user = CreateUser();
         project.AddMember(user, Now);

         var ex = Assert.Throws<BusinessRuleException>(() => project.RemoveMember(user.Id, openTaskCount: 1, Later));

         Assert.Contains("Reassign", ex.Message);
         Assert.True(project.IsMember(user.Id));
      }

      [Fact]
      public void RemoveMember_WithNegativeOpenTaskCount_Throws()   // BR-P12
      {
         var project = CreateProject();
         var user = CreateUser();
         project.AddMember(user, Now);

         Assert.Throws<BusinessRuleException>(() => project.RemoveMember(user.Id, openTaskCount: -1, Later));
         Assert.True(project.IsMember(user.Id));
      }

      [Fact]
      public void RemoveMember_WhenCreator_Throws()   // BR-P13
      {
         var project = CreateProject();

         var ex = Assert.Throws<BusinessRuleException>(() => project.RemoveMember(CreatorId, openTaskCount: 0, Later));

         Assert.Contains("creator", ex.Message);
         Assert.True(project.IsMember(CreatorId));
      }

      [Fact]
      public void RemoveMember_WhenNotMember_Throws()
      {
         var project = CreateProject();

         var ex = Assert.Throws<BusinessRuleException>(() => project.RemoveMember(Guid.NewGuid(), openTaskCount: 0, Later));

         Assert.Contains("not a member", ex.Message);
      }

      [Fact]
      public void RemoveMember_WhenProjectArchived_Throws()   // BR-P7
      {
         var project = CreateProject();
         var user = CreateUser();
         project.AddMember(user, Now);
         ArchiveProject(project);

         var ex = Assert.Throws<BusinessRuleException>(() => project.RemoveMember(user.Id, openTaskCount: 0, Later));

         Assert.Contains("read-only", ex.Message);
         Assert.True(project.IsMember(user.Id));
      }
   }
}
