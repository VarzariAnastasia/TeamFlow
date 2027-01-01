import { NativeSelect } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import type { TaskStatus } from '../../api/types'
import { taskStatusLabels, toOptions } from '../../labels'
import { useTaskActions } from './taskApi'

interface Props {
  task: { id: string; title: string; status: TaskStatus }
}

/** Saves the new status at once (US-3.4). */
export function StatusSelect({ task }: Props) {
  const { changeStatus } = useTaskActions()
  const change = useMutation({ mutationFn: (status: TaskStatus) => changeStatus(task.id, status) })

  return (
    <NativeSelect
      size="xs"
      w={130}
      aria-label={`Status of ${task.title}`}
      data={toOptions(taskStatusLabels)}
      value={change.isPending ? change.variables : task.status}
      disabled={change.isPending}
      error={change.error?.message}
      onChange={(event) => change.mutate(event.currentTarget.value as TaskStatus)}
    />
  )
}
