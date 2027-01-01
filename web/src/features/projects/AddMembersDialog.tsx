import { Button, Group, Modal, Stack, Text } from '@mantine/core'
import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '../../api/client'
import type { ProjectDetails } from '../../api/types'
import { ErrorMessage } from '../../components/ErrorMessage'
import { LoadingSpinner } from '../../components/LoadingSpinner'
import { SearchInput } from '../../components/SearchInput'
import { roleLabels } from '../../labels'
import { useProjectActions } from './projectApi'

const MAX_SHOWN = 100

interface Props {
  project: ProjectDetails
  onClose: () => void
}

/** Stays open, so that several people can be added in a row. Offers only active users (BR-P10) who are not members yet (BR-P11). */
export function AddMembersDialog({ project, onClose }: Props) {
  const [search, setSearch] = useState('')
  const { addMember } = useProjectActions()
  const add = useMutation({ mutationFn: (userId: string) => addMember(project.id, userId) })

  const query = { Search: search || undefined, IsActive: true, PageSize: MAX_SHOWN }
  const users = useQuery({
    queryKey: ['users', 'list', query],
    queryFn: async ({ signal }) => (await api.GET('/api/users', { params: { query }, signal })).data!,
    placeholderData: keepPreviousData,
  })

  const memberIds = new Set(project.members.map((member) => member.userId))
  const candidates = users.data?.items.filter((user) => !memberIds.has(user.id))

  return (
    <Modal opened onClose={onClose} title="Add members">
      <Stack>
        <SearchInput label="Search by name or email" value={search} onChange={setSearch} />
        {add.isError && <ErrorMessage message={add.error.message} />}
        {users.isError && <ErrorMessage message={users.error.message} onRetry={() => void users.refetch()} />}
        {users.isPending && <LoadingSpinner />}
        {candidates?.length === 0 && <Text c="dimmed">Nobody else to add.</Text>}
        {candidates?.map((user) => {
          const name = `${user.firstName} ${user.lastName}`
          return (
            <Group key={user.id} justify="space-between" wrap="nowrap">
              <div>
                <Text size="sm">{name}</Text>
                <Text size="xs" c="dimmed">
                  {user.email} · {roleLabels[user.role]}
                </Text>
              </div>
              <Button
                size="xs"
                variant="light"
                aria-label={`Add ${name}`}
                loading={add.isPending && add.variables === user.id}
                disabled={add.isPending}
                onClick={() => add.mutate(user.id)}
              >
                Add
              </Button>
            </Group>
          )
        })}
        {users.data && users.data.totalCount > MAX_SHOWN && (
          <Text size="sm" c="dimmed">
            Only the first {MAX_SHOWN} people are shown. Search to find others.
          </Text>
        )}
      </Stack>
    </Modal>
  )
}
