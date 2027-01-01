import { Group, Progress, Text } from '@mantine/core'

export function CompletionBar({ percentage }: { percentage: number }) {
  return (
    <Group gap="xs" wrap="nowrap" miw={120}>
      <Progress value={percentage} flex={1} aria-label="Completion" />
      <Text size="sm">{percentage}%</Text>
    </Group>
  )
}
