import { Alert, Anchor, Button, Group, Paper, SimpleGrid, Stack, Text, Title } from '@mantine/core'
import { useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import type { TaskDetails } from '../../api/types'
import { useProfile } from '../../auth/useProfile'
import { PriorityBadge, TaskStatusBadge } from '../../components/badges'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { LoadingSpinner } from '../../components/LoadingSpinner'
import { QueryError } from '../../components/QueryError'
import { formatDateTime } from '../../dates'
import { canManageProject, useProject } from '../projects/projectApi'
import { DueDate } from './DueDate'
import { StatusSelect } from './StatusSelect'
import { useTask, useTaskActions } from './taskApi'
import { TaskComments } from './TaskComments'
import { TaskFormDialog } from './TaskFormDialog'

/** US-3.8, US-3.2 to US-3.5 */
export function TaskPage() {
  const { id = '' } = useParams()
  const task = useTask(id)

  return (
    <Stack>
      {task.isPending && <LoadingSpinner />}
      <QueryError query={task} notFoundMessage="This task does not exist, or you are not a member of its project." />
      {/* The key starts every task with a fresh page. */}
      {task.isSuccess && <TaskView key={id} task={task.data} />}
    </Stack>
  )
}

function TaskView({ task }: { task: TaskDetails }) {
  const profile = useProfile()
  // Has the members for the assignee field, and says whether the project is archived.
  const project = useProject(task.projectId).data
  const { update, archive } = useTaskActions()
  const [dialog, setDialog] = useState<'edit' | 'archive' | null>(null)
  const close = () => setDialog(null)

  // BR-T9, BR-T11. Until the project is loaded, nothing is offered that may turn out to be refused.
  const isMutable = project !== undefined && project.status !== 'Archived' && !task.isArchived
  const canManage = isMutable && canManageProject(profile?.role, project)
  const canChangeStatus = canManage || (isMutable && task.assignedToUserId === profile?.id)

  return (
    <>
      <Anchor component={Link} to={`/projects/${task.projectId}`} size="sm">
        ← {task.projectName}
      </Anchor>
      <Group justify="space-between">
        <Title order={1}>{task.title}</Title>
        {canManage && (
          <Group>
            <Button variant="default" onClick={() => setDialog('edit')}>
              Edit
            </Button>
            <Button color="red" variant="light" onClick={() => setDialog('archive')}>
              Archive
            </Button>
          </Group>
        )}
      </Group>
      {task.isArchived && <Alert color="gray">This task is archived and can no longer be changed.</Alert>}
      {!task.isArchived && project?.status === 'Archived' && (
        <Alert color="gray">The project of this task is archived, so the task can no longer be changed.</Alert>
      )}
      <Paper withBorder p="md" component="section" aria-label="Details">
        <Stack>
          {/* Keeps the line breaks that were typed. */}
          <Text size="sm" style={{ whiteSpace: 'pre-wrap' }} c={task.description ? undefined : 'dimmed'}>
            {task.description ?? 'No description'}
          </Text>
          <SimpleGrid cols={{ base: 2, md: 4 }}>
            <Field label="Status">
              {canChangeStatus ? <StatusSelect task={task} /> : <TaskStatusBadge status={task.status} />}
            </Field>
            <Field label="Priority">
              <PriorityBadge priority={task.priority} />
            </Field>
            <Field label="Assignee">{task.assigneeName ?? 'Unassigned'}</Field>
            <Field label="Due date">
              <DueDate task={task} />
            </Field>
            <Field label="Created by">{task.createdByName}</Field>
            <Field label="Created">{formatDateTime(task.createdAt)}</Field>
            <Field label="Last updated">{formatDateTime(task.updatedAt)}</Field>
            {task.completedAt && <Field label="Completed">{formatDateTime(task.completedAt)}</Field>}
          </SimpleGrid>
        </Stack>
      </Paper>
      <TaskComments task={task} canAdd={isMutable} />
      {dialog === 'edit' && project && (
        <TaskFormDialog
          task={task}
          members={project.members}
          onSave={(input, updatedAt) => update(task.id, input, updatedAt)}
          onClose={close}
        />
      )}
      {dialog === 'archive' && (
        <ConfirmDialog
          title="Archive task"
          message={`Archive ${task.title}? It disappears from all lists and can no longer be changed. This cannot be undone.`}
          confirmLabel="Archive task"
          onConfirm={() => archive(task.id)}
          onClose={close}
        />
      )}
    </>
  )
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text component="div" size="sm">
        {children}
      </Text>
    </div>
  )
}
