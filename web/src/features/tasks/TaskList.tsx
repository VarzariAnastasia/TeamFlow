import { Anchor, Checkbox, Group, Select, Stack } from '@mantine/core'
import { Link } from 'react-router'
import type { ProjectMember, TaskListItem } from '../../api/types'
import { PriorityBadge, TaskStatusBadge } from '../../components/badges'
import { DataTable, type Column } from '../../components/DataTable'
import { SearchInput } from '../../components/SearchInput'
import { useListParams } from '../../components/useListParams'
import { parseOption, priorityLabels, taskStatusLabels, toOptions } from '../../labels'
import { DueDate } from './DueDate'
import { StatusSelect } from './StatusSelect'
import { useTasks } from './taskApi'

const title: Column<TaskListItem> = {
  header: 'Title',
  sortField: 'title',
  render: (task) => (
    <Anchor component={Link} to={`/tasks/${task.id}`} size="sm">
      {task.title}
    </Anchor>
  ),
}
const priorityAndDueDate: Column<TaskListItem>[] = [
  { header: 'Priority', sortField: 'priority', render: (task) => <PriorityBadge priority={task.priority} /> },
  { header: 'Due date', sortField: 'dueDate', render: (task) => <DueDate task={task} /> },
]

const projectColumns: Column<TaskListItem>[] = [
  title,
  { header: 'Assignee', render: (task) => task.assigneeName ?? 'Unassigned' },
  { header: 'Status', sortField: 'status', render: (task) => <TaskStatusBadge status={task.status} /> },
  ...priorityAndDueDate,
]

const myColumns: Column<TaskListItem>[] = [
  title,
  {
    header: 'Project',
    render: (task) => (
      <Anchor component={Link} to={`/projects/${task.projectId}`} size="sm">
        {task.projectName}
      </Anchor>
    ),
  },
  // Everyone may change the status of their own tasks.
  { header: 'Status', sortField: 'status', render: (task) => <StatusSelect task={task} /> },
  ...priorityAndDueDate,
]

const sortFields = { title: 'Title', status: 'Status', priority: 'Priority', dueDate: 'Due date' }

interface Props {
  /** The project whose tasks are shown. Without it, the list has the user's own tasks from every project. */
  project?: { id: string; members: ProjectMember[] }
}

/** A list of tasks with its filters (US-3.6, US-3.7). */
export function TaskList({ project }: Props) {
  const list = useListParams()
  const search = list.get('search') ?? ''
  const status = parseOption(taskStatusLabels, list.get('status'))
  const priority = parseOption(priorityLabels, list.get('priority'))
  const assignee = project?.members.find((member) => member.userId === list.get('assignee'))?.userId
  const overdue = list.get('overdue') === 'true'
  const sort = list.sort && parseOption(sortFields, list.sort.field) ? list.sort : { field: 'dueDate', descending: false }

  const tasks = useTasks(project ? 'all' : 'mine', {
    ProjectId: project?.id,
    Search: search || undefined,
    Status: status,
    Priority: priority,
    AssignedToUserId: assignee,
    IsOverdue: overdue || undefined,
    SortBy: sort.field,
    SortDirection: sort.descending ? 'desc' : 'asc',
    Page: list.page,
  })

  return (
    <Stack>
      <Group align="flex-end">
        <SearchInput label="Search by title" value={search} onChange={(value) => list.set('search', value)} />
        <Select
          label="Status"
          placeholder={project ? 'All' : 'All except done'}
          clearable
          data={toOptions(taskStatusLabels)}
          value={status ?? null}
          onChange={(value) => list.set('status', value)}
        />
        <Select
          label="Priority"
          placeholder="All"
          clearable
          data={toOptions(priorityLabels)}
          value={priority ?? null}
          onChange={(value) => list.set('priority', value)}
        />
        {project && (
          <Select
            label="Assignee"
            placeholder="Everyone"
            clearable
            searchable
            data={project.members.map(({ userId, name }) => ({ value: userId, label: name }))}
            value={assignee ?? null}
            onChange={(value) => list.set('assignee', value)}
          />
        )}
        <Checkbox
          label="Only overdue"
          mb={8}
          checked={overdue}
          onChange={(event) => list.set('overdue', event.currentTarget.checked ? 'true' : null)}
        />
      </Group>
      <DataTable
        label={project ? 'Tasks' : 'My tasks'}
        query={tasks}
        columns={project ? projectColumns : myColumns}
        emptyMessage="No tasks found."
        page={list.page}
        onPageChange={list.setPage}
        sort={sort}
        onSortChange={list.setSort}
      />
    </Stack>
  )
}
