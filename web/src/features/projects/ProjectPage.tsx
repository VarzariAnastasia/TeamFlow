import { Alert, Anchor, Button, Grid, Group, Paper, Stack, Text, Title } from '@mantine/core'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../../api/ApiError'
import type { ProjectDetails } from '../../api/types'
import { useProfile } from '../../auth/useProfile'
import { ProjectStatusBadge } from '../../components/badges'
import { CompletionBar } from '../../components/CompletionBar'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { ErrorMessage } from '../../components/ErrorMessage'
import { LoadingSpinner } from '../../components/LoadingSpinner'
import { formatDate } from '../../dates'
import { taskStatusLabels } from '../../labels'
import { canManageProject, useProject, useProjectActions } from './projectApi'
import { ProjectFormDialog } from './ProjectFormDialog'
import { ProjectMembers } from './ProjectMembers'
import { ProjectTasks } from './ProjectTasks'

/** US-2.6, US-2.2, US-2.3, US-2.4 */
export function ProjectPage() {
  const { id = '' } = useParams()
  const project = useProject(id)

  return (
    <Stack>
      <Anchor component={Link} to="/projects" size="sm">
        ← All projects
      </Anchor>
      {project.isPending && <LoadingSpinner />}
      {project.isError &&
        (project.error instanceof ApiError && project.error.status === 404 ? (
          <ErrorMessage message="This project does not exist, or you are not a member of it." />
        ) : (
          <ErrorMessage message={project.error.message} onRetry={() => void project.refetch()} />
        ))}
      {/* The key starts every project with a fresh page. */}
      {project.isSuccess && <ProjectView key={id} project={project.data} />}
    </Stack>
  )
}

function ProjectView({ project }: { project: ProjectDetails }) {
  const profile = useProfile()
  const { update, archive } = useProjectActions()
  const [dialog, setDialog] = useState<'edit' | 'archive' | null>(null)
  const canManage = canManageProject(profile?.role, project)
  const close = () => setDialog(null)

  return (
    <>
      <Group justify="space-between">
        <Group>
          <Title order={1}>{project.name}</Title>
          <ProjectStatusBadge status={project.status} />
        </Group>
        {canManage && (
          <Group>
            <Button variant="default" onClick={() => setDialog('edit')}>
              Edit
            </Button>
            {project.status === 'Completed' && (
              <Button color="red" variant="light" onClick={() => setDialog('archive')}>
                Archive
              </Button>
            )}
          </Group>
        )}
      </Group>
      {project.status === 'Archived' && <Alert color="gray">This project is archived and can no longer be changed.</Alert>}
      <Grid>
        <Grid.Col span={{ base: 12, md: 7 }}>
          <ProjectInfo project={project} />
        </Grid.Col>
        <Grid.Col span={{ base: 12, md: 5 }}>
          <ProjectMembers project={project} canManage={canManage} />
        </Grid.Col>
      </Grid>
      <ProjectTasks project={project} />
      {dialog === 'edit' && (
        <ProjectFormDialog project={project} onSave={(input) => update(project.id, input)} onClose={close} />
      )}
      {dialog === 'archive' && (
        <ConfirmDialog
          title="Archive project"
          message={`Archive ${project.name}? Its details, members and tasks can no longer be changed. This cannot be undone.`}
          confirmLabel="Archive project"
          onConfirm={() => archive(project.id)}
          onClose={close}
        />
      )}
    </>
  )
}

function ProjectInfo({ project }: { project: ProjectDetails }) {
  return (
    <Paper withBorder p="md" component="section" aria-label="Details">
      <Stack gap="sm">
        <Title order={2} size="h4">
          Details
        </Title>
        {/* Keeps the line breaks that were typed. */}
        <Text size="sm" style={{ whiteSpace: 'pre-wrap' }} c={project.description ? undefined : 'dimmed'}>
          {project.description ?? 'No description'}
        </Text>
        <Text size="sm">
          {formatDate(project.startDate)} – {project.endDate ? formatDate(project.endDate) : 'no end date'}
        </Text>
        <Text size="sm">Created by {project.createdByName}</Text>
        <CompletionBar percentage={project.completionPercentage} />
        <Group gap="lg">
          {project.taskCounts.map(({ status, count }) => (
            <Text key={status} size="sm">
              {taskStatusLabels[status]}: {count}
            </Text>
          ))}
        </Group>
      </Stack>
    </Paper>
  )
}
