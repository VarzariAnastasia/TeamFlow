import { Badge } from '@mantine/core'
import type { ProjectStatus, TaskPriority, TaskStatus } from '../api/types'
import { priorityLabels, projectStatusLabels, taskStatusLabels } from '../labels'

const projectColors: Record<ProjectStatus, string> = {
  Planned: 'gray',
  Active: 'blue',
  OnHold: 'yellow',
  Completed: 'green',
  Archived: 'dark',
}

const taskColors: Record<TaskStatus, string> = { ToDo: 'gray', InProgress: 'blue', InReview: 'violet', Done: 'green' }

const priorityColors: Record<TaskPriority, string> = { Low: 'gray', Medium: 'blue', High: 'orange', Critical: 'red' }

export const ProjectStatusBadge = ({ status }: { status: ProjectStatus }) => (
  <Badge variant="light" color={projectColors[status]}>
    {projectStatusLabels[status]}
  </Badge>
)

export const TaskStatusBadge = ({ status }: { status: TaskStatus }) => (
  <Badge variant="light" color={taskColors[status]}>
    {taskStatusLabels[status]}
  </Badge>
)

export const PriorityBadge = ({ priority }: { priority: TaskPriority }) => (
  <Badge variant="outline" color={priorityColors[priority]}>
    {priorityLabels[priority]}
  </Badge>
)
