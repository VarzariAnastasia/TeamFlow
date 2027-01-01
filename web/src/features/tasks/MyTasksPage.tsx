import { Stack, Title } from '@mantine/core'
import { TaskList } from './TaskList'

/** US-3.7 */
export function MyTasksPage() {
  return (
    <Stack>
      <Title order={1}>My tasks</Title>
      <TaskList />
    </Stack>
  )
}
