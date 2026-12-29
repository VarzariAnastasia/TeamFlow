using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class TaskReader : ITaskReader
   {
      private readonly TeamFlowDbContext _db;

      public TaskReader(TeamFlowDbContext db)
      {
         _db = db;
      }

      public async Task<TaskSearchPage> SearchAsync(TaskSearchCriteria criteria, CancellationToken cancellationToken = default)
      {
         var query = Filter(criteria);
         var totalCount = await query.CountAsync(cancellationToken);
         var items = await Sort(query, criteria.SortBy, criteria.Descending)
            .ThenBy(task => task.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(task => new TaskSummary(
               task.Id,
               task.Title,
               task.ProjectId,
               _db.Projects.Where(project => project.Id == task.ProjectId).Select(project => project.Name).First(),
               task.AssignedToUserId,
               _db.Users
                  .Where(user => user.Id == task.AssignedToUserId)
                  .Select(user => user.FirstName + " " + user.LastName)
                  .FirstOrDefault(),
               task.Status,
               task.Priority,
               task.DueDate))
            .ToListAsync(cancellationToken);

         return new TaskSearchPage(items, totalCount);
      }

      public async Task<TaskDetails?> GetDetailsAsync(Guid taskId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
      {
         var found = await VisibleTasks(visibleToUserId)
            .Where(task => task.Id == taskId)
            .Select(task => new
            {
               Task = task,
               ProjectName = _db.Projects.Where(project => project.Id == task.ProjectId).Select(project => project.Name).First(),
               IsProjectArchived = _db.Projects.Any(project => project.Id == task.ProjectId && project.Status == ProjectStatus.Archived),
               AssigneeName = _db.Users
                  .Where(user => user.Id == task.AssignedToUserId)
                  .Select(user => user.FirstName + " " + user.LastName)
                  .FirstOrDefault(),
               CreatedByName = _db.Users
                  .Where(user => user.Id == task.CreatedByUserId)
                  .Select(user => user.FirstName + " " + user.LastName)
                  .First()
            })
            .SingleOrDefaultAsync(cancellationToken);

         if (found is null)
         {
            return null;
         }

         var comments = await _db.Comments
            .Where(comment => comment.TaskId == taskId)
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Select(comment => new TaskCommentSummary(
               comment.Id,
               comment.UserId,
               _db.Users.Where(user => user.Id == comment.UserId).Select(user => user.FirstName + " " + user.LastName).First(),
               comment.Content,
               comment.CreatedAt,
               comment.UpdatedAt))
            .ToListAsync(cancellationToken);

         var task = found.Task;
         return new TaskDetails(
            task.Id,
            task.ProjectId,
            found.ProjectName,
            task.Title,
            task.Description,
            task.AssignedToUserId,
            found.AssigneeName,
            task.CreatedByUserId,
            found.CreatedByName,
            task.Status,
            task.Priority,
            task.DueDate,
            task.CreatedAt,
            task.UpdatedAt,
            task.CompletedAt,
            task.IsArchived,
            found.IsProjectArchived,
            comments);
      }

      private IQueryable<TaskItem> Filter(TaskSearchCriteria criteria)
      {
         var statuses = criteria.Statuses.ToList();
         var query = VisibleTasks(criteria.VisibleToUserId)
            .Where(task => !task.IsArchived && statuses.Contains(task.Status));

         if (criteria.ProjectId is Guid projectId)
         {
            query = query.Where(task => task.ProjectId == projectId);
         }

         if (criteria.Priority is TaskPriority priority)
         {
            query = query.Where(task => task.Priority == priority);
         }

         if (criteria.AssignedToUserId is Guid assigneeId)
         {
            query = query.Where(task => task.AssignedToUserId == assigneeId);
         }

         if (criteria.DueBefore is DateOnly dueBefore)
         {
            query = query.Where(task => task.DueDate < dueBefore);
         }

         if (criteria.DueAfter is DateOnly dueAfter)
         {
            query = query.Where(task => task.DueDate > dueAfter);
         }

         if (criteria.IsOverdue is bool isOverdue)
         {
            // The same rule as TaskItem.IsOverdue (BR-T12), written so that it runs in SQL.
            var today = criteria.Today;
            query = isOverdue
               ? query.Where(task => task.Status != TaskItemStatus.Done && task.DueDate < today)
               : query.Where(task => task.Status == TaskItemStatus.Done || task.DueDate == null || task.DueDate >= today);
         }

         if (criteria.Search is string search)
         {
            query = query.Where(task => task.Title.Contains(search));
         }

         return query;
      }

      private static IOrderedQueryable<TaskItem> Sort(IQueryable<TaskItem> query, TaskSortField field, bool descending)
      {
         return field switch
         {
            TaskSortField.DueDate => descending
               ? query.OrderBy(task => task.DueDate == null).ThenByDescending(task => task.DueDate)
               : query.OrderBy(task => task.DueDate == null).ThenBy(task => task.DueDate),
            TaskSortField.Priority => By(task => task.Priority),
            TaskSortField.Status => By(task => task.Status),
            TaskSortField.CreatedAt => By(task => task.CreatedAt),
            TaskSortField.UpdatedAt => By(task => task.UpdatedAt),
            TaskSortField.Title => By(task => task.Title),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
         };

         IOrderedQueryable<TaskItem> By<TKey>(Expression<Func<TaskItem, TKey>> key)
            => descending ? query.OrderByDescending(key) : query.OrderBy(key);
      }

      private IQueryable<TaskItem> VisibleTasks(Guid? userId)
      {
         var tasks = _db.Tasks.AsNoTracking();
         return userId is null
            ? tasks
            : tasks.Where(task => _db.Set<ProjectMember>()
               .Any(member => member.ProjectId == task.ProjectId && member.UserId == userId));
      }
   }
}
