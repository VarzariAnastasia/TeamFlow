import { Button, Group, Paper, Stack, Text, Title } from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import { useState } from 'react'
import type { ProjectDetails, ProjectMember } from '../../api/types'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { roleLabels } from '../../labels'
import { AddMembersDialog } from './AddMembersDialog'
import { useProjectActions } from './projectApi'

interface Props {
  project: ProjectDetails
  canManage: boolean
}

/** US-2.4. The API explains why someone cannot be removed (BR-P12, BR-P13). */
export function ProjectMembers({ project, canManage }: Props) {
  const { removeMember } = useProjectActions()
  const [adding, addDialog] = useDisclosure()
  const [removing, setRemoving] = useState<ProjectMember | null>(null)

  return (
    <Paper withBorder p="md" component="section" aria-label="Members">
      <Stack gap="sm">
        <Group justify="space-between">
          <Title order={2} size="h4">
            Members ({project.members.length})
          </Title>
          {canManage && (
            <Button size="xs" variant="light" onClick={addDialog.open}>
              Add members
            </Button>
          )}
        </Group>
        {project.members.map((member) => (
          <Group key={member.userId} justify="space-between" wrap="nowrap">
            <div>
              <Text size="sm">{member.name}</Text>
              <Text size="xs" c="dimmed">
                {roleLabels[member.role]}
              </Text>
            </div>
            {canManage && (
              <Button
                size="xs"
                variant="subtle"
                color="red"
                aria-label={`Remove ${member.name}`}
                onClick={() => setRemoving(member)}
              >
                Remove
              </Button>
            )}
          </Group>
        ))}
      </Stack>
      {adding && <AddMembersDialog project={project} onClose={addDialog.close} />}
      {removing && (
        <ConfirmDialog
          title="Remove member"
          message={`Remove ${removing.name} from ${project.name}? They will no longer see this project.`}
          confirmLabel="Remove member"
          onConfirm={() => removeMember(project.id, removing.userId)}
          onClose={() => setRemoving(null)}
        />
      )}
    </Paper>
  )
}
