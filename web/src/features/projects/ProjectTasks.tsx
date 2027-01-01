import { Button, Group, Paper, Stack, Title } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import type { ProjectDetails } from '../../api/types'
import { useTaskActions } from '../tasks/taskApi'
import { TaskFormDialog } from '../tasks/TaskFormDialog'
import { TaskList } from '../tasks/TaskList'

interface Props {
  project: ProjectDetails
  canManage: boolean
}

/** The tasks of one project (US-3.6), and creating one (US-3.1). */
export function ProjectTasks({ project, canManage }: Props) {
  const { create } = useTaskActions()
  const [creating, dialog] = useDisclosure()

  return (
    <Paper withBorder p="md" component="section" aria-label="Tasks">
      <Stack>
        <Group justify="space-between">
          <Title order={2} size="h4">
            Tasks
          </Title>
          {canManage && (
            <Button size="xs" onClick={dialog.open}>
              New task
            </Button>
          )}
        </Group>
        <TaskList project={project} />
      </Stack>
      {creating && (
        <TaskFormDialog members={project.members} onSave={(input) => create(project.id, input)} onClose={dialog.close} />
      )}
    </Paper>
  )
}
