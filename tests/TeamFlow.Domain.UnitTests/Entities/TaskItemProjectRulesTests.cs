using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.UnitTests.Entities
{
   public class TaskItemProjectRulesTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Later = Now.AddHours(1);

      private readonly Project _project = NewProject();
      private readonly User _member = NewUser("Ana");

      public TaskItemProjectRulesTests()
      {
         _project.AddMember(_member, Now);
      }

      [Fact]
      public void Constructor_WithPriority_SetsIt()   // BR-T3
      {
         var task = new TaskItem(_project, "Write tests", null, _project.CreatedByUserId, null, Now, TaskPriority.High);

         Assert.Equal(TaskPriority.High, task.Priority);
      }

      [Fact]
      public void Constructor_WhenProjectIsArchived_Throws()   // BR-P8
      {
         ArchiveProject();

         Assert.Throws<BusinessRuleException>(() => NewTask());
      }

      [Fact]
      public void AssignToUser_WhenInactive_Throws()   // BR-T4
      {
         var task = NewTask();
         _member.DeactivateUser();

         var exception = Assert.Throws<BusinessRuleException>(() => task.AssignToUser(_project, _member, Later));

         Assert.Contains("active", exception.Message);
         Assert.Null(task.AssignedToUserId);
      }

      [Fact]
      public void AssignToUser_WhenNotAMember_Throws()   // BR-T4
      {
         var task = NewTask();

         var exception = Assert.Throws<BusinessRuleException>(() => task.AssignToUser(_project, NewUser("Bob"), Later));

         Assert.Contains("members", exception.Message);
         Assert.Null(task.AssignedToUserId);
      }

      [Fact]
      public void Update_WhenAssigneeIsNotAMember_ChangesNothing()   // BR-T4
      {
         var task = NewTask();

         Assert.Throws<BusinessRuleException>(() =>
            task.Update(_project, "New title", null, NewUser("Bob"), TaskItemStatus.Done, TaskPriority.High, null, Later));

         Assert.Equal("Write tests", task.Title);
         Assert.Equal(TaskItemStatus.ToDo, task.Status);
         Assert.Equal(Now, task.UpdatedAt);
      }

      [Fact]
      public void Update_WhenCurrentAssigneeWasDeactivated_KeepsThem()   // BR-U6
      {
         var task = NewTask();
         task.AssignToUser(_project, _member, Now);
         _member.DeactivateUser();

         task.Update(_project, "New title", null, _member, task.Status, task.Priority, null, Later);

         Assert.Equal("New title", task.Title);
         Assert.Equal(_member.Id, task.AssignedToUserId);
      }

      [Fact]
      public void EveryChange_WhenProjectIsArchived_Throws()   // BR-T9
      {
         var task = NewTask();
         ArchiveProject();

         Assert.Throws<BusinessRuleException>(() => task.Update(_project, "New title", null, null, task.Status, task.Priority, null, Later));
         Assert.Throws<BusinessRuleException>(() => task.AssignToUser(_project, _member, Later));
         Assert.Throws<BusinessRuleException>(() => task.UnassignUser(_project, Later));
         Assert.Throws<BusinessRuleException>(() => task.ChangeStatus(_project, TaskItemStatus.Done, Later));
         Assert.Throws<BusinessRuleException>(() => task.ArchiveTask(_project, Later));
         Assert.Equal(Now, task.UpdatedAt);
         Assert.False(task.IsArchived);
      }

      [Fact]
      public void Change_WithAnotherProject_Throws()   // BR-T1
      {
         var task = NewTask();

         Assert.Throws<ArgumentException>(() => task.ChangeStatus(NewProject(), TaskItemStatus.Done, Later));
      }

      private static Project NewProject() => new("Website", null, Now, null, Guid.NewGuid(), Now);

      private static User NewUser(string firstName)
         => new(firstName, "Popescu", $"{firstName}@example.com", UserRole.Employee, Now);

      private TaskItem NewTask() => new(_project, "Write tests", null, _project.CreatedByUserId, null, Now);

      private void ArchiveProject()
      {
         _project.ChangeStatus(ProjectStatus.Completed, Now);
         _project.Archive(Now);
      }
   }
}
