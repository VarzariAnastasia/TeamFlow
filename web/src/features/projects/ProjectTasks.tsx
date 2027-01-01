import { Checkbox, Group, Paper, Select, Stack, Text, Title } from '@mantine/core'
import type { ProjectDetails, TaskListItem } from '../../api/types'
import { PriorityBadge, TaskStatusBadge } from '../../components/badges'
import { DataTable, type Column } from '../../components/DataTable'
import { SearchInput } from '../../components/SearchInput'
import { useListParams } from '../../components/useListParams'
import { formatDate } from '../../dates'
import { parseOption, priorityLabels, taskStatusLabels, toOptions } from '../../labels'
import { useTasks } from '../tasks/taskApi'

const columns: Column<TaskListItem>[] = [
  { header: 'Title', sortField: 'title', render: (task) => task.title },
  { header: 'Assignee', render: (task) => task.assigneeName ?? 'Unassigned' },
  { header: 'Status', sortField: 'status', render: (task) => <TaskStatusBadge status={task.status} /> },
  { header: 'Priority', sortField: 'priority', render: (task) => <PriorityBadge priority={task.priority} /> },
  {
    header: 'Due date',
    sortField: 'dueDate',
    render: (task) => (
      <Text size="sm" c={task.isOverdue ? 'red' : undefined}>
        {formatDate(task.dueDate)}
        {task.isOverdue && ' (overdue)'}
      </Text>
    ),
  },
]

const sortFields = Object.fromEntries(columns.flatMap(({ sortField, header }) => (sortField ? [[sortField, header]] : [])))

/** The tasks of one project (US-3.6). */
export function ProjectTasks({ project }: { project: ProjectDetails }) {
  const list = useListParams()
  const search = list.get('search') ?? ''
  const status = parseOption(taskStatusLabels, list.get('status'))
  const priority = parseOption(priorityLabels, list.get('priority'))
  const assignee = project.members.find((member) => member.userId === list.get('assignee'))?.userId
  const overdue = list.get('overdue') === 'true'
  const sort = list.sort && parseOption(sortFields, list.sort.field) ? list.sort : { field: 'dueDate', descending: false }

  const tasks = useTasks({
    ProjectId: project.id,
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
    <Paper withBorder p="md" component="section" aria-label="Tasks">
      <Stack>
        <Title order={2} size="h4">
          Tasks
        </Title>
        <Group align="flex-end">
          <SearchInput label="Search by title" value={search} onChange={(value) => list.set('search', value)} />
          <Select
            label="Status"
            placeholder="All"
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
          <Select
            label="Assignee"
            placeholder="Everyone"
            clearable
            searchable
            data={project.members.map(({ userId, name }) => ({ value: userId, label: name }))}
            value={assignee ?? null}
            onChange={(value) => list.set('assignee', value)}
          />
          <Checkbox
            label="Only overdue"
            mb={8}
            checked={overdue}
            onChange={(event) => list.set('overdue', event.currentTarget.checked ? 'true' : null)}
          />
        </Group>
        <DataTable
          label="Tasks"
          query={tasks}
          columns={columns}
          emptyMessage="No tasks found."
          page={list.page}
          onPageChange={list.setPage}
          sort={sort}
          onSortChange={list.setSort}
        />
      </Stack>
    </Paper>
  )
}
