import { Text } from '@mantine/core'
import { formatDate } from '../../dates'

export function DueDate({ task }: { task: { dueDate: string | null; isOverdue: boolean } }) {
  return (
    <Text span size="sm" c={task.isOverdue ? 'red' : undefined}>
      {formatDate(task.dueDate)}
      {task.isOverdue && ' (overdue)'}
    </Text>
  )
}
